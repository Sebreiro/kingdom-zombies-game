using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>
/// Loads the bound camp cues once at composition through guarded reads and plays the ledger's one-shots on the main
/// thread. Only the verified bank regions are read; any defect fails closed before an instance exists.
/// </summary>
internal sealed partial class FoundationCampAudio : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Reset();
        foreach (AudioStreamWav stream in _streams.Values)
        {
            stream.Dispose();
        }

        _streams.Clear();
        _container?.QueueFree();
        _container = null;
    }

    /// <summary>The newest plays as <c>{EventId}:{Kind}:{RouteId}</c>, the AI-executable cue evidence.</summary>
    internal IReadOnlyList<string> Played => _played.AsReadOnly();

    /// <summary>Reads the catalog, both packs and every bound sample region, then composes the player.</summary>
    internal static FoundationCampAudio Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Catalog catalog = ParseCatalog(catalog: ReadDocument(gateway: gateway, path: CatalogPath));
        List<Pack> packs = [];
        foreach (string path in PackPaths)
        {
            packs.Add(item: ParsePack(pack: ReadDocument(gateway: gateway, path: path)));
        }

        var streams = new Dictionary<string, AudioStreamWav>(comparer: StringComparer.Ordinal);
        try
        {
            foreach (KeyValuePair<string, Sample> bound in BoundSamples(catalog: catalog, packs: packs))
            {
                Bank? bank = null;
                foreach (Pack pack in packs)
                {
                    bank = StringComparer.Ordinal.Equals(x: pack.Bank.Path, y: bound.Value.BankPath) ? pack.Bank : bank;
                }

                streams.Add(key: bound.Key, value: ReadSample(gateway: gateway, sample: bound.Value,
                        bank: bank ?? throw Fail(code: "CAMP_AUDIO_BANK", detail: bound.Value.BankPath)));
            }
        }
        catch (InvalidDataException)
        {
            foreach (AudioStreamWav stream in streams.Values)
            {
                stream.Dispose();
            }

            throw;
        }

        return new FoundationCampAudio(gateway: gateway, catalog: catalog, streams: streams);
    }

    /// <summary>Plays each newly committed camp event once; finished players are freed every frame.</summary>
    internal void Observe(FoundationRunReadback? readback, Node parent)
    {
        _gateway.RequireThread();
        Reap();
        if (readback?.World is not { } world)
        {
            return;
        }

        foreach (Play play in _ledger.Take(world: world, sessionId: readback.Roster.SessionId))
        {
            Start(play: play, parent: parent);
        }
    }

    /// <summary>Stops every cue and forgets every handled event and recorded play.</summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        while (_active.Count > 0)
        {
            Stop(serial: _active[0].Serial);
        }

        _ledger.Reset();
        _played.Clear();
    }

    private readonly MainThreadGateway _gateway;
    private readonly Catalog _catalog;
    private readonly Dictionary<string, AudioStreamWav> _streams;
    private readonly Ledger _ledger;
    private readonly List<Active> _active = [];
    private readonly List<string> _played = [];
    private Node? _container;
    private long _serial;

    private FoundationCampAudio(MainThreadGateway gateway, Catalog catalog, Dictionary<string, AudioStreamWav> streams)
    {
        _gateway = gateway;
        _catalog = catalog;
        _streams = streams;
        _ledger = new Ledger(routes: catalog.Routes);
    }

    private static byte[] ReadDocument(MainThreadGateway gateway, string path)
    {
        gateway.RequireThread();
        using Godot.FileAccess? file = Godot.FileAccess.Open(path: "res://" + path,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > MaximumDocumentBytes)
        {
            throw Fail(code: "CAMP_AUDIO_SIZE", detail: path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw Fail(code: "CAMP_AUDIO_SIZE", detail: path);
        }

        return bytes;
    }

    private static AudioStreamWav ReadSample(MainThreadGateway gateway, Sample sample, Bank bank)
    {
        gateway.RequireThread();
        using Godot.FileAccess? file = Godot.FileAccess.Open(path: "res://" + sample.BankPath,
                flags: Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            throw Fail(code: "CAMP_AUDIO_BANK", detail: sample.BankPath);
        }

        long length = checked((long)file.GetLength());
        byte[] header = file.GetBuffer(length: HeaderBytes);
        if (header.Length != HeaderBytes || file.GetError() != Error.Ok)
        {
            throw Fail(code: "CAMP_AUDIO_HEADER", detail: sample.BankPath);
        }

        ValidHeader(header: header, fileLength: length, bank: bank);
        file.Seek(position: checked((ulong)sample.Offset));
        byte[] pcm = file.GetBuffer(length: sample.Length);
        if (pcm.Length != sample.Length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw Fail(code: "CAMP_AUDIO_PCM", detail: sample.Id);
        }

        VerifyPcm(pcm: pcm, sample: sample);
        return new AudioStreamWav
        {
            Data = pcm, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = 44100, Stereo = true,
            LoopMode = AudioStreamWav.LoopModeEnum.Disabled,
        };
    }

    private void Start(Play play, Node parent)
    {
        _gateway.RequireThread();
        Route route = _catalog.Routes[play.RouteId];
        List<(long Serial, string RouteId, int Priority)> active = [];
        foreach (Active item in _active)
        {
            active.Add(item: (item.Serial, item.RouteId, item.Priority));
        }

        if (Victim(active: active, incoming: route, limit: _catalog.Mix.ConcurrentLimit) is long victim)
        {
            Stop(serial: victim);
        }

        if (_container is null)
        {
            _container = new Node { Name = "CampAudio" };
            parent.AddChild(node: _container);
        }

        _serial++;
        var player = new AudioStreamPlayer
        {
            Name = "Cue" + _serial.ToString(provider: CultureInfo.InvariantCulture), Stream = _streams[play.SampleId],
            VolumeDb = (float)VolumeDb(route: route, mix: _catalog.Mix), MaxPolyphony = 1,
        };
        _container.AddChild(node: player);
        _active.Add(item: new Active(serial: _serial, routeId: route.Id, priority: route.Priority, player: player));
        player.Play(fromPosition: 0);
        _played.Add(item: play.EventId.ToString(provider: CultureInfo.InvariantCulture) + ":" + play.Kind + ":"
                + play.RouteId);
        if (_played.Count > MaximumPlayed)
        {
            _played.RemoveRange(index: 0, count: _played.Count - MaximumPlayed);
        }
    }

    private void Reap()
    {
        _gateway.RequireThread();
        for (int index = _active.Count - 1; index >= 0; index--)
        {
            if (!_active[index].Player.Playing)
            {
                Stop(serial: _active[index].Serial);
            }
        }
    }

    private void Stop(long serial)
    {
        _gateway.RequireThread();
        for (int index = 0; index < _active.Count; index++)
        {
            if (_active[index].Serial != serial)
            {
                continue;
            }

            AudioStreamPlayer player = _active[index].Player;
            _active.RemoveAt(index: index);
            player.Stop();
            player.Stream = null;
            player.QueueFree();
            return;
        }
    }

    /// <summary>One playing cue: its serial, route, priority and player.</summary>
    private sealed record Active
    {
        internal Active(long serial, string routeId, int priority, AudioStreamPlayer player)
        {
            Serial = serial;
            RouteId = routeId;
            Priority = priority;
            Player = player;
        }

        internal long Serial { get; }
        internal string RouteId { get; }
        internal int Priority { get; }
        internal AudioStreamPlayer Player { get; }
    }
}
