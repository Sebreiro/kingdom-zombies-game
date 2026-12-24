using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using KingdomZombies.Foundation.Sound.Library;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Sound.Players;

/// <summary>
/// The generated sounds in memory. Every packaged file is read and checked against the document once, when the game
/// starts; a defect stops the start like one of the camp cues does. The files are read as plain bytes, not through
/// the engine's resource loader. The stream of an effect is made when it first plays.
/// </summary>
internal sealed class SoundBank : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        foreach (AudioStreamWav stream in _effects.Values)
        {
            stream.Dispose();
        }

        foreach (AudioStreamWav stream in _loops.Values)
        {
            stream.Dispose();
        }

        _effects.Clear();
        _loops.Clear();
    }

    internal SoundCatalog Catalog { get; }

    /// <summary>Gets the milliseconds it took to read and check the files.</summary>
    internal double LoadMilliseconds { get; private init; }

    internal static SoundBank Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        ulong start = Time.GetTicksUsec();
        SoundCatalog catalog = SoundCatalogReader.Read(document: Read(gateway: gateway,
                path: SoundCatalogReader.DocumentPath, maximum: SoundCatalogReader.MaximumDocumentBytes));
        byte[] effects = Read(gateway: gateway, file: catalog.Bank);
        var loops = new Dictionary<string, AudioStreamWav>(comparer: StringComparer.Ordinal);
        try
        {
            foreach (SoundLoop loop in (SoundLoop[])[.. catalog.Music.Values, .. catalog.Ambience.Values])
            {
                AudioStreamWav stream = Stream(gateway: gateway, file: loop.File, bytes: Read(gateway: gateway,
                        file: loop.File), offset: loop.Offset, length: loop.Length);
                stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                stream.LoopBegin = loop.Begin;
                stream.LoopEnd = loop.End;
                loops.Add(key: loop.Id, value: stream);
            }
        }
        catch (InvalidDataException)
        {
            foreach (AudioStreamWav stream in loops.Values)
            {
                stream.Dispose();
            }

            throw;
        }

        return new SoundBank(gateway: gateway, catalog: catalog, bytes: effects, loops: loops)
        {
            LoadMilliseconds = (Time.GetTicksUsec() - start) / 1_000.0,
        };
    }

    /// <summary>Gets the endless stream of a piece of music or an outdoor bed.</summary>
    internal AudioStreamWav Loop(string id)
    {
        return _loops[id];
    }

    /// <summary>Gets the stream of one variant of an effect.</summary>
    internal AudioStreamWav Effect(SoundSample sample)
    {
        _gateway.RequireThread();
        if (!_effects.TryGetValue(key: sample.Id, value: out AudioStreamWav? stream))
        {
            stream = Stream(gateway: _gateway, file: Catalog.Bank, bytes: _bytes, offset: sample.Offset,
                    length: sample.Length);
            _effects.Add(key: sample.Id, value: stream);
        }

        return stream;
    }

    /// <summary>Reads a packaged file as plain bytes, up to a number of bytes.</summary>
    internal static byte[] Read(MainThreadGateway gateway, string path, int maximum)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + path, flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 || length > (ulong)maximum)
        {
            throw new InvalidDataException(message: "SOUND_FILE " + path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        return (ulong)bytes.Length == length && file.GetError() is Error.Ok or Error.FileEof ? bytes
                : throw new InvalidDataException(message: "SOUND_FILE " + path);
    }

    private readonly MainThreadGateway _gateway;
    private readonly byte[] _bytes;
    private readonly Dictionary<string, AudioStreamWav> _loops;
    private readonly Dictionary<string, AudioStreamWav> _effects = new(comparer: StringComparer.Ordinal);

    private SoundBank(MainThreadGateway gateway, SoundCatalog catalog, byte[] bytes,
            Dictionary<string, AudioStreamWav> loops)
    {
        _gateway = gateway;
        Catalog = catalog;
        _bytes = bytes;
        _loops = loops;
    }

    private static byte[] Read(MainThreadGateway gateway, SoundFile file)
    {
        byte[] bytes = Read(gateway: gateway, path: file.Path, maximum: file.Bytes);
        SoundCatalogReader.Verify(file: file, bytes: bytes);
        return bytes;
    }

    private static AudioStreamWav Stream(MainThreadGateway gateway, SoundFile file, byte[] bytes, int offset,
            int length)
    {
        gateway.RequireThread();
        return new AudioStreamWav
        {
            Data = bytes[offset..(offset + length)],
            Format = AudioStreamWav.FormatEnum.Qoa,
            MixRate = file.Rate,
            Stereo = file.Stereo,
            LoopMode = AudioStreamWav.LoopModeEnum.Disabled,
        };
    }
}
