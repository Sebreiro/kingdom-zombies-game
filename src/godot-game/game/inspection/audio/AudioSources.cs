using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Inspection.Audio;

/// <summary>Reads the PCM banks and checks the authority of the source files of the audio samples.</summary>
internal static class AudioSources
{
    internal static byte[] ExtractPcm(byte[] bytes, JsonElement bank, JsonElement sample)
    {
        AudioJson.Require(valid: bytes.Length is >= 44 and <= 16_777_216,
                file: AudioJson.Text(value: bank, key: "path"),
                field: "bytes", value: bytes.Length.ToString(provider: CultureInfo.InvariantCulture),
                reason: "PCM bank must fit16MiB");
        string file = AudioJson.Text(value: bank, key: "path");
        AudioJson.Require(valid: AudioJson.Same(left: AudioJson.Hash(bytes: bytes),
                right: AudioJson.Text(value: bank, key: "sha256")),
                file: file, field: "sha256",
                value: AudioJson.Text(value: bank, key: "sha256"), reason: "bank hash mismatch");
        ReadOnlySpan<byte> span = bytes;
        AudioJson.Require(valid: span[..4].SequenceEqual(other: "RIFF"u8) && span.Slice(start: 8, length: 8)
                .SequenceEqual(other: "WAVEfmt "u8) && span.Slice(start: 36, length: 4).SequenceEqual(other: "data"u8)
                && BinaryPrimitives.ReadInt32LittleEndian(source: span.Slice(start: 4, length: 4)) == bytes.Length - 8
                && BinaryPrimitives.ReadInt32LittleEndian(source: span.Slice(start: 16, length: 4)) == 16
                && BinaryPrimitives.ReadInt16LittleEndian(source: span.Slice(start: 20, length: 2)) == 1
                && BinaryPrimitives.ReadInt16LittleEndian(source: span.Slice(start: 22, length: 2)) == 2
                && BinaryPrimitives.ReadInt32LittleEndian(source: span.Slice(start: 24, length: 4)) == 44100
                && BinaryPrimitives.ReadInt32LittleEndian(source: span.Slice(start: 28, length: 4)) == 176400
                && BinaryPrimitives.ReadInt16LittleEndian(source: span.Slice(start: 32, length: 2)) == 4
                && BinaryPrimitives.ReadInt16LittleEndian(source: span.Slice(start: 34, length: 2)) == 16
                && BinaryPrimitives.ReadInt32LittleEndian(source: span.Slice(start: 40, length: 4))
                        == bytes.Length - 44,
                file: file, field: "format", value: "WAV", reason: "expected canonical44100Hz stereoPCM16");
        int first = sample.GetProperty(propertyName: "regionFrames")[0].GetInt32();
        int last = sample.GetProperty(propertyName: "regionFrames")[1].GetInt32();
        AudioJson.Require(valid: AudioJson.Number(value: bank, key: "frames") == (bytes.Length - 44) / 4
                && AudioJson.Number(value: bank, key: "channels") == 2
                && AudioJson.Number(value: bank, key: "rate") == 44100
                && AudioJson.Number(value: bank, key: "sampleWidth") == 2 && first >= 0 && last > first
                && last <= (bytes.Length - 44) / 4 && last - first == AudioJson.Number(value: sample, key: "frames")
                && AudioJson.Number(value: sample, key: "channels") == 2
                && AudioJson.Number(value: sample, key: "rate") == 44100
                && AudioJson.Number(value: sample, key: "sampleWidth") == 2, file: file, field: "regionFrames",
                value: first.ToString(provider: CultureInfo.InvariantCulture) + ":" + last.ToString(
                        provider: CultureInfo.InvariantCulture), reason: "invalid integer PCM region or format");
        byte[] pcm = span.Slice(start: 44 + (first * 4), length: (last - first) * 4).ToArray();
        AudioJson.Require(valid: AudioJson.Same(left: AudioJson.Hash(bytes: pcm),
                right: AudioJson.Text(value: sample, key: "pcmSha256")),
                file: file, field: "pcmSha256",
                value: AudioJson.Text(value: sample, key: "pcmSha256"), reason: "sample PCM hash mismatch");
        return pcm;
    }

    internal static string SourceText(JsonElement owner, string field, string id)
    {
        JsonElement value = SourceNode(owner: owner, field: field, id: id);
        AudioJson.Require(valid: value.ValueKind is JsonValueKind.String
                && value.GetString()?.Length is > 0 and <= 4096,
                file: SourceFile, field: field, value: id, reason: "invalid source authority text");
        return value.GetString() ?? throw new InvalidDataException(message: field);
    }

    internal static void ValidateOriginal(JsonElement source, string id)
    {
        string owner = SourceText(owner: source, field: "owner", id: id);
        string digest = SourceText(owner: source, field: "rawObjectSha256", id: id);
        AudioJson.Require(valid: owner is "resources.assets" or "sharedassets0.assets" or "sharedassets2.assets"
                && AudioJson.Number(value: source, key: "objectId") > 0 && digest.Length == 64
                && digest.All(predicate: value => value is >= '0' and <= '9' or >= 'a' and <= 'f'),
                file: SourceFile, field: "source", value: id, reason: "invalid original source identity");
    }

    internal static string DonorSource(JsonElement pack, JsonElement sample, string id, string reference)
    {
        JsonElement record = SourceMatch(owner: pack, field: "sources", id: reference);
        AudioJson.Require(valid: AudioJson.Same(left: id, right: "interface." + reference + ".full")
                || AudioJson.Same(left: id, right: "interface." + reference + ".loop")
                || id is "interface.handling.v1" && reference is "r3755"
                || id is "interface.s0485.negative" && reference is "s0485", file: SourceFile,
                field: "sourceId", value: id, reason: "donor reference disagrees with variant identity");
        ValidateOriginal(source: SourceNode(owner: record, field: "source", id: id), id: id);
        JsonElement output = SourceNode(owner: record, field: "output", id: id);
        AudioJson.Require(valid: AudioJson.Number(value: output, key: "rate")
                == AudioJson.Number(value: sample, key: "rate")
                && AudioJson.Number(value: output, key: "sampleWidth")
                        == AudioJson.Number(value: sample, key: "sampleWidth")
                && AudioJson.Number(value: output, key: "frames") >= sample.GetProperty(propertyName: "trimFrames")[1]
                        .GetInt32(), file: SourceFile, field: "output", value: id,
                reason: "donor format or trim disagrees with current variant");
        return record.GetRawText();
    }

    internal static string GeneratedSource(JsonElement pack, JsonElement sample, string id)
    {
        DerivedSource(sample: sample, id: id, expected: "interface.food-crunch.v1", frames: 11025, gain: 1);
        JsonElement gap = SourceNode(owner: pack, field: "donorGap", id: id);
        AudioJson.Require(valid: SourceText(owner: gap, field: "category", id: id) is "AU-19"
                && SourceText(owner: gap, field: "authority", id: id)
                        is "specs/0.1/assets-and-resources.md section10 AU-19"
                && SourceText(owner: gap, field: "synthesis", id: id)
                        is "Deterministic non-tonal contact/crunch texture seed190021; needs real audition",
                file: SourceFile, field: "donorGap", value: id, reason: "generated source authority mismatch");
        JsonElement recipes = SourceNode(owner: pack, field: "recipes", id: id);
        AudioJson.Require(valid: SourceText(owner: recipes, field: "assemblerMember", id: id)
                        is "recipes/assemble-interface.py"
                && SourceText(owner: recipes, field: "assemblerSha256", id: id)
                        is "4d1b537ffe933e13c11955e9437422bddc5532a85ae5596684940ff4e2868b37"
                && SourceText(owner: recipes, field: "decoderMember", id: id) is "recipes/decode-interface.py"
                && SourceText(owner: recipes, field: "decoderSha256", id: id)
                        is "df674987d2c9e0d45b8da0e5b55a9342ac4b8dbcc45221763d2754907e5df88b",
                file: SourceFile, field: "recipes", value: id, reason: "generated retained recipe identity mismatch");
        return JsonSerializer.Serialize(value: new
        {
            kind = "generated",
            sourceId = "generated-food-crunch",
            authority = gap,
            recipes,
            derivedListening = sample.GetProperty(propertyName: "listening")
        });
    }

    internal static string SharedSource(JsonElement pack, JsonElement sample, JsonElement actions, string id)
    {
        DerivedSource(sample: sample, id: id, expected: "interface.bloater-burst.v1", frames: 13230, gain: 0.65);
        JsonElement shared = SourceMatch(owner: pack, field: "sharedSources", id: "action.2790.full");
        AudioJson.Require(valid: SourceText(owner: shared, field: "pack", id: id) is "packs/audio-actions.json"
                && SourceText(owner: actions, field: "id", id: id) is "audio-actions"
                && AudioJson.Number(value: actions, key: "version") == 1, file: SourceFile, field: "sharedSources.pack",
                value: id, reason: "shared source must bind the current canonical action pack");
        JsonElement current = SourceMatch(owner: actions, field: "samples", id: "action.2790.full");
        string digest = SourceText(owner: shared, field: "wavSha256", id: id);
        AudioJson.Require(valid: AudioJson.Same(left: digest,
                right: SourceText(owner: current, field: "sha256", id: id))
                && digest is "9b29b74a94784a96307282820866e3be9731670dc32e9baa2ddd3bdbcb53f4cb"
                && AudioJson.Number(value: current, key: "frames") >= 13230, file: SourceFile,
                field: "sharedSources.wavSha256", value: id, reason: "shared current sample WAV hash mismatch");
        ValidateOriginal(source: SourceNode(owner: current, field: "source", id: id), id: id);
        return JsonSerializer.Serialize(value: new
        {
            kind = "shared",
            sourceId = "action.2790.full",
            shared,
            currentSourceSample = current,
            approvalScope = "Source only; derived trim remains Not auditioned",
            derivedListening = sample.GetProperty(propertyName: "listening")
        });
    }

    private const string SourceFile = "content/packs/audio-interface-ambience.json";

    private static JsonElement SourceNode(JsonElement owner, string field, string id)
    {
        AudioJson.Require(valid: owner.ValueKind is JsonValueKind.Object && owner.TryGetProperty(
                propertyName: field, value: out _), file: SourceFile, field: field, value: id,
                reason: "required source authority field missing");
        return owner.GetProperty(propertyName: field);
    }

    private static JsonElement SourceMatch(JsonElement owner, string field, string id)
    {
        JsonElement array = SourceNode(owner: owner, field: field, id: id);
        AudioJson.Require(valid: array.ValueKind is JsonValueKind.Array && array.GetArrayLength() <= 512,
                file: SourceFile, field: field, value: id, reason: "invalid bounded source authority array");
        JsonElement[] matches = [.. array.EnumerateArray().Where(predicate: value => AudioJson.Same(
                left: SourceText(owner: value, field: "id", id: id), right: id))];
        AudioJson.Require(valid: matches.Length == 1, file: SourceFile, field: field, value: id,
                reason: "source reference must match exactly one authority");
        return matches[0];
    }

    private static void DerivedSource(JsonElement sample, string id, string expected, int frames, double gain)
    {
        AudioJson.Require(valid: AudioJson.Same(left: id, right: expected)
                && AudioJson.Number(value: sample, key: "version") == 1
                && AudioJson.Number(value: sample, key: "frames") == frames
                && AudioJson.Number(value: sample, key: "rate") == 44100
                && AudioJson.Number(value: sample, key: "channels") == 2
                && AudioJson.Number(value: sample, key: "sampleWidth") == 2
                && sample.GetProperty(propertyName: "trimFrames")[0].GetInt32() == 0
                && sample.GetProperty(propertyName: "trimFrames")[1].GetInt32() == frames
                && sample.GetProperty(propertyName: "gainLinear").GetDouble() == gain
                && AudioJson.Text(value: sample.GetProperty(propertyName: "listening"), key: "status")
                is "Not auditioned",
                file: SourceFile, field: "derivedSource", value: id,
                reason: "derived identity/trim/gain/format or listening scope mismatch");
    }
}
