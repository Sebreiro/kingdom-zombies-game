using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using CampAudio = KingdomZombies.Foundation.Camp.Audio.FoundationCampAudio;
using Json = KingdomZombies.Foundation.Camp.Audio.CampAudioJson;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Loads the bound camp cues once at composition through guarded reads and plays the ledger's one-shots on the main
/// thread. Only the verified bank regions are read; any defect fails closed before an instance exists.
/// </summary>
internal sealed class CampAudioPlayer : IDisposable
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

    /// <summary>Gets how many cues play now; the sounds of the characters leave them their places.</summary>
    internal int Playing => _active.Count;

    /// <summary>The newest plays as <c>{EventId}:{Kind}:{RouteId}</c>, the AI-executable cue evidence.</summary>
    internal IReadOnlyList<string> Played => _played.AsReadOnly();

    /// <summary>Reads the catalog, both packs and every bound sample region, then composes the player.</summary>
    internal static CampAudioPlayer Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        CampAudioCatalog catalog = CampAudio.ParseCatalog(catalog: ReadDocument(gateway: gateway,
                path: CampAudio.CatalogPath));
        List<CampAudioPack> packs = [];
        foreach (string path in CampAudio.PackPaths)
        {
            packs.Add(item: CampAudio.ParsePack(pack: ReadDocument(gateway: gateway, path: path)));
        }

        var streams = new Dictionary<string, AudioStreamWav>(comparer: StringComparer.Ordinal);
        var samples = new Dictionary<string, CampAudioSample>(
                dictionary: CampAudio.BoundSamples(catalog: catalog, packs: packs), comparer: StringComparer.Ordinal);
        IEnumerable<string> routes = CampAudio.TriggerKeys.Select(selector: key => CampAudio.CueOf(key: key).RouteId)
                .Concat(second: CampaignSounds.Cues.Select(selector: cue => cue.RouteId));
        foreach (KeyValuePair<string, CampAudioSample> trigger in RouteSamples(catalog: catalog, packs: packs,
                routes: routes))
        {
            _ = samples.TryAdd(key: trigger.Key, value: trigger.Value);
        }

        try
        {
            foreach (KeyValuePair<string, CampAudioSample> bound in samples)
            {
                CampAudioBank? bank = null;
                foreach (CampAudioPack pack in packs)
                {
                    bank = StringComparer.Ordinal.Equals(x: pack.Bank.Path, y: bound.Value.BankPath) ? pack.Bank : bank;
                }

                streams.Add(key: bound.Key, value: ReadSample(gateway: gateway, sample: bound.Value,
                        bank: bank ?? throw Json.Fail(code: "CAMP_AUDIO_BANK", detail: bound.Value.BankPath)));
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

        return new CampAudioPlayer(gateway: gateway, catalog: catalog, streams: streams,
                seed: (int)(Time.GetTicksUsec() % int.MaxValue));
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

        foreach (CampAudioPlay play in _ledger.Take(world: world, sessionId: readback.Roster.SessionId))
        {
            Start(play: Chosen(play: play), parent: parent);
        }
    }

    /// <summary>
    /// Plays the readback's committed work progress and the sounds of the campaign through the
    /// one player.
    /// </summary>
    internal void ObserveWork(FoundationRunReadback? readback, string? local, Node parent)
    {
        _gateway.RequireThread();
        if (readback?.World is not { } world)
        {
            return;
        }

        foreach (CampAudioPlay play in _progress.Take(world: world, sessionId: readback.Roster.SessionId, local: local,
                variant: Pick))
        {
            Start(play: play, parent: parent);
        }

        foreach (CampAudioPlay play in _campaign.Take(world: world, sessionId: readback.Roster.SessionId,
                local: local))
        {
            Start(play: play, parent: parent);
        }
    }

    /// <summary>
    /// Plays one interface request per key (AU-25, AU-26) within its route cooldown, with EventId 0 and Kind
    /// Interface. Multi-variant routes never repeat their last variant.
    /// </summary>
    internal void Interface(ImmutableArray<string> keys, Node parent)
    {
        _gateway.RequireThread();
        long now = (long)Time.GetTicksMsec();
        foreach (string key in keys)
        {
            CampAudioRoute route = _catalog.Routes[CampAudio.CueOf(key: key).RouteId];
            if (_interfaceAt.TryGetValue(key: route.Id, value: out long last)
                    && now - last < route.CooldownMilliseconds)
            {
                continue;
            }

            _interfaceAt[route.Id] = now;
            Start(play: new CampAudioPlay(eventId: 0, kind: "Interface", at: now, cueKey: key, routeId: route.Id,
                    sampleId: Pick(routeId: route.Id, units: 0), priority: route.Priority), parent: parent);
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
        _progress.Reset();
        _campaign.Reset();
        _lastVariant.Clear();
        _interfaceAt.Clear();
        _played.Clear();
    }

    private readonly MainThreadGateway _gateway;
    private readonly CampAudioCatalog _catalog;
    private readonly Dictionary<string, AudioStreamWav> _streams;
    private readonly CampAudioLedger _ledger;
    private readonly CampAudioProgress _progress;
    private readonly CampaignSounds _campaign;
    private readonly int _seed;
    private readonly Dictionary<string, string> _lastVariant = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, long> _interfaceAt = new(comparer: StringComparer.Ordinal);
    private readonly List<Active> _active = [];
    private readonly List<string> _played = [];
    private Node? _container;
    private long _serial;
    private long _draws;

    private CampAudioPlayer(MainThreadGateway gateway, CampAudioCatalog catalog,
            Dictionary<string, AudioStreamWav> streams, int seed)
    {
        _gateway = gateway;
        _catalog = catalog;
        _streams = streams;
        _ledger = new CampAudioLedger(routes: catalog.Routes);
        _progress = new CampAudioProgress(routes: catalog.Routes);
        _campaign = new CampaignSounds(routes: catalog.Routes);
        _seed = seed;
    }

    /// <summary>Finds the one pack sample of every variant of the routes.</summary>
    private static Dictionary<string, CampAudioSample> RouteSamples(CampAudioCatalog catalog,
            IEnumerable<CampAudioPack> packs, IEnumerable<string> routes)
    {
        CampAudioSample[] all = [.. packs.SelectMany(selector: pack => pack.Samples)];
        var samples = new Dictionary<string, CampAudioSample>(comparer: StringComparer.Ordinal);
        foreach (string variant in routes.SelectMany(selector: route => catalog.Routes[route].Variants))
        {
            CampAudioSample[] matches = [.. all.Where(predicate: sample => StringComparer.Ordinal.Equals(x: sample.Id,
                    y: variant))];
            samples[variant] = matches.Length == 1 ? matches[0] : throw Json.Fail(code: "CAMP_AUDIO_VARIANT",
                    detail: variant);
        }

        return samples;
    }

    /// <summary>Re-picks a multi-variant ledger play's sample (uniform-random-avoid-immediate-repeat).</summary>
    private CampAudioPlay Chosen(CampAudioPlay play)
    {
        return _catalog.Routes[play.RouteId].Variants.Length > 1 ? new CampAudioPlay(eventId: play.EventId,
                kind: play.Kind, at: play.At, cueKey: play.CueKey, routeId: play.RouteId,
                sampleId: Pick(routeId: play.RouteId, units: 0), priority: play.Priority) : play;
    }

    /// <summary>
    /// Picks a route's sample with the presentation-only <see cref="CampAudio.Draw"/>, never host state.
    /// </summary>
    private string Pick(string routeId, int units)
    {
        _ = units;
        string sample = CampAudio.Variant(route: _catalog.Routes[routeId],
                previous: _lastVariant.GetValueOrDefault(key: routeId),
                draw: CampAudio.Draw(seed: _seed, serial: _draws++));
        _lastVariant[routeId] = sample;
        return sample;
    }

    private static byte[] ReadDocument(MainThreadGateway gateway, string path)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + path,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > CampAudio.MaximumDocumentBytes)
        {
            throw Json.Fail(code: "CAMP_AUDIO_SIZE", detail: path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw Json.Fail(code: "CAMP_AUDIO_SIZE", detail: path);
        }

        return bytes;
    }

    private static AudioStreamWav ReadSample(MainThreadGateway gateway, CampAudioSample sample, CampAudioBank bank)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + sample.BankPath,
                flags: Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            throw Json.Fail(code: "CAMP_AUDIO_BANK", detail: sample.BankPath);
        }

        long length = checked((long)file.GetLength());
        byte[] header = file.GetBuffer(length: CampAudio.HeaderBytes);
        if (header.Length != CampAudio.HeaderBytes || file.GetError() != Error.Ok)
        {
            throw Json.Fail(code: "CAMP_AUDIO_HEADER", detail: sample.BankPath);
        }

        CampAudio.ValidHeader(header: header, fileLength: length, bank: bank);
        file.Seek(position: checked((ulong)sample.Offset));
        byte[] pcm = file.GetBuffer(length: sample.Length);
        if (pcm.Length != sample.Length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw Json.Fail(code: "CAMP_AUDIO_PCM", detail: sample.Id);
        }

        CampAudio.VerifyPcm(pcm: pcm, sample: sample);
        return new AudioStreamWav
        {
            Data = pcm,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = 44100,
            Stereo = true,
            LoopMode = AudioStreamWav.LoopModeEnum.Disabled,
        };
    }

    private void Start(CampAudioPlay play, Node parent)
    {
        _gateway.RequireThread();
        CampAudioRoute route = _catalog.Routes[play.RouteId];
        List<(long Serial, string RouteId, int Priority)> active = [];
        foreach (Active item in _active)
        {
            active.Add(item: (item.Serial, item.RouteId, item.Priority));
        }

        int limit = Math.Min(val1: _catalog.Mix.ConcurrentLimit, val2: PresentationSettings.Current.SoundLimit);
        if (CampAudio.Victim(active: active, incoming: route, limit: limit) is long victim)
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
            Name = "Cue" + _serial.ToString(provider: CultureInfo.InvariantCulture),
            Stream = _streams[play.SampleId],
            VolumeDb = (float)CampAudio.VolumeDb(route: route),
            Bus = route.Bus,
            MaxPolyphony = 1,
        };
        _container.AddChild(node: player);
        _active.Add(item: new Active(serial: _serial, routeId: route.Id, priority: route.Priority, player: player));
        player.Play(fromPosition: 0);
        _played.Add(item: play.EventId.ToString(provider: CultureInfo.InvariantCulture) + ":" + play.Kind + ":"
                + play.RouteId);
        if (_played.Count > CampAudio.MaximumPlayed)
        {
            _played.RemoveRange(index: 0, count: _played.Count - CampAudio.MaximumPlayed);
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
