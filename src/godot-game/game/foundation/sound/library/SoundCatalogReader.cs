using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>
/// Reads the list of the generated sounds and checks the packaged files against it. A missing cue, a wrong value or a
/// file with other bytes is a broken game file: it throws SOUND_CATALOG or SOUND_FILE, and nothing plays instead.
/// </summary>
internal static class SoundCatalogReader
{
    internal const string DocumentPath = "content/audio/generated.json";
    internal const int MaximumDocumentBytes = 1_048_576;
    internal const int MaximumFileBytes = 8_388_608;

    /// <summary>Parses the document; every cue, piece and bed the game asks for must be in it.</summary>
    internal static SoundCatalog Read(ReadOnlySpan<byte> document)
    {
        if (document.Length is 0 or > MaximumDocumentBytes)
        {
            throw Fail(detail: "size");
        }

        try
        {
            using var parsed = JsonDocument.Parse(utf8Json: document.ToArray(), options: new JsonDocumentOptions
            {
                MaxDepth = 8,
                AllowDuplicateProperties = false,
            });
            JsonElement root = parsed.RootElement;
            if (!StringComparer.Ordinal.Equals(x: Text(row: root, name: "id"), y: "generated-audio")
                    || Whole(row: root, name: "schemaVersion", maximum: int.MaxValue) != 1)
            {
                throw Fail(detail: "identity");
            }

            SoundFile bank = File(row: root.GetProperty(propertyName: "bank"));
            var catalog = new SoundCatalog
            {
                Bank = bank,
                Cues = Rows(root: root, name: "cues").Select(selector: row => Cue(row: row, bank: bank))
                        .ToDictionary(keySelector: cue => cue.Id, comparer: StringComparer.Ordinal),
                Music = Loops(root: root, name: "music"),
                Ambience = Loops(root: root, name: "ambience"),
            };
            Complete(catalog: catalog);
            return catalog;
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException
                or FormatException or ArgumentException)
        {
            throw new InvalidDataException(message: "SOUND_CATALOG " + error.Message, innerException: error);
        }
    }

    /// <summary>Requires the exact bytes the document names.</summary>
    internal static void Verify(SoundFile file, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != file.Bytes || !StringComparer.Ordinal.Equals(
                x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes)), y: file.Sha256))
        {
            throw new InvalidDataException(message: "SOUND_FILE " + file.Path);
        }
    }

    private static void Complete(SoundCatalog catalog)
    {
        Complete(ids: SoundCues.All, has: catalog.Cues.ContainsKey);
        Complete(ids: SoundCues.Music, has: catalog.Music.ContainsKey);
        Complete(ids: SoundCues.Ambience, has: catalog.Ambience.ContainsKey);
    }

    private static void Complete(ImmutableArray<string> ids, Func<string, bool> has)
    {
        if (ids.FirstOrDefault(predicate: id => !has(id)) is { } missing)
        {
            throw Fail(detail: missing);
        }
    }

    private static Dictionary<string, SoundLoop> Loops(JsonElement root, string name)
    {
        return Rows(root: root, name: name).Select(selector: Loop).ToDictionary(keySelector: loop => loop.Id,
                comparer: StringComparer.Ordinal);
    }

    private static JsonElement.ArrayEnumerator Rows(JsonElement root, string name)
    {
        return root.GetProperty(propertyName: name).EnumerateArray();
    }

    private static SoundCue Cue(JsonElement row, SoundFile bank)
    {
        string id = Text(row: row, name: "id");
        ImmutableArray<SoundSample> samples = [.. Rows(root: row, name: "samples").Select(selector: sample =>
                new SoundSample
                {
                    Id = Text(row: sample, name: "id"),
                    Offset = Whole(row: sample, name: "offset", maximum: bank.Bytes),
                    Length = Whole(row: sample, name: "length", maximum: bank.Bytes),
                    Seconds = (double)Whole(row: sample, name: "frames", maximum: int.MaxValue) / bank.Rate,
                })];
        return samples.Length > 0 && samples.All(predicate: sample => sample.Offset + sample.Length <= bank.Bytes)
                ? new SoundCue
                {
                    Id = id,
                    Gain = Share(row: row, name: "gain"),
                    Pitch = Share(row: row, name: "pitch"),
                    Spread = Share(row: row, name: "spread"),
                    Samples = samples,
                } : throw Fail(detail: id);
    }

    private static SoundLoop Loop(JsonElement row)
    {
        string id = Text(row: row, name: "id");
        SoundFile file = File(row: row);
        int frames = Whole(row: row, name: "frames", maximum: int.MaxValue);
        var loop = new SoundLoop
        {
            Id = id,
            File = file,
            Offset = Whole(row: row, name: "offset", maximum: file.Bytes),
            Length = Whole(row: row, name: "length", maximum: file.Bytes),
            Begin = Whole(row: row, name: "loopStart", maximum: frames),
            End = Whole(row: row, name: "loopEnd", maximum: frames),
            Gain = Share(row: row, name: "gain"),
        };
        return loop.Offset + loop.Length <= file.Bytes && loop.Begin < loop.End ? loop : throw Fail(detail: id);
    }

    private static SoundFile File(JsonElement row)
    {
        string path = Text(row: row, name: "path");
        string hash = Text(row: row, name: "sha256");
        int channels = Whole(row: row, name: "channels", maximum: 2);
        bool valid = path.StartsWith(value: "assets/audio/", comparisonType: StringComparison.Ordinal)
                && path.EndsWith(value: ".res", comparisonType: StringComparison.Ordinal) && hash.Length == 64
                && channels > 0 && StringComparer.Ordinal.Equals(x: Text(row: row, name: "format"), y: "qoa");
        return valid ? new SoundFile
        {
            Path = path,
            Bytes = Whole(row: row, name: "bytes", maximum: MaximumFileBytes),
            Sha256 = hash,
            Rate = Whole(row: row, name: "rate", maximum: 48000),
            Stereo = channels == 2,
        } : throw Fail(detail: path);
    }

    private static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString() ?? throw Fail(detail: name);
    }

    private static int Whole(JsonElement row, string name, int maximum)
    {
        int value = row.GetProperty(propertyName: name).GetInt32();
        return value >= 0 && value <= maximum ? value : throw Fail(detail: name);
    }

    private static double Share(JsonElement row, string name)
    {
        double value = row.GetProperty(propertyName: name).GetDouble();
        return value is >= 0 and <= 1 ? value : throw Fail(detail: name);
    }

    private static InvalidDataException Fail(string detail)
    {
        return new InvalidDataException(message: "SOUND_CATALOG " + detail);
    }
}
