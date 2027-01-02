using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Writes and reads the header of a save as JSON. The names of the fields and their meaning stay for all later
/// releases; a new field may only be added. A field that is not known here is left alone.
/// </summary>
internal static class SaveHeaderText
{
    /// <summary>The largest size of a header that this release writes, in bytes.</summary>
    internal const int MaximumBytes = 65_536;

    /// <summary>Writes the fields in their fixed order. The header has no <see cref="Problem"/>.</summary>
    internal static byte[] Write(SaveHeader header)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(utf8Json: stream))
        {
            writer.WriteStartObject();
            writer.WriteNumber(propertyName: "format", value: header.Format);
            writer.WriteNumber(propertyName: "compatibility", value: header.Compatibility);
            writer.WriteString(propertyName: "release", value: header.Release);
            writer.WriteString(propertyName: "runId", value: header.RunId);
            writer.WriteString(propertyName: "runName", value: header.RunName);
            writer.WriteString(propertyName: "kind", value: _kinds[(int)header.Kind]);
            writer.WriteNumber(propertyName: "sequence", value: header.Sequence);
            writer.WriteNumber(propertyName: "day", value: header.Day);
            writer.WriteBoolean(propertyName: "night", value: header.Night);
            writer.WriteString(propertyName: "result", value: _results[header.Victory ? 1 : 0]);
            writer.WriteNumber(propertyName: "savedAt", value: header.SavedAt);
            writer.WriteNumber(propertyName: "elapsed", value: header.Elapsed);
            writer.WriteNumber(propertyName: "bodyLength", value: header.BodyLength);
            writer.WriteNumber(propertyName: "bodyLimit", value: header.BodyLimit);
            writer.WriteString(propertyName: "bodySha256", value: header.BodySha256);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Reads a header of any release. It gives the facts, or null when nobody can read the version, and what is wrong
    /// with them. A field that cannot be read, or that lies outside its limits, is 0, false or empty in the facts.
    /// Another release is named before a step of <paramref name="conversions"/> is looked for. A header or a content
    /// above the limits of this release is from another release too, because only a later one has higher limits.
    /// <paramref name="room"/> is the largest packed content behind this header.
    /// </summary>
    internal static (SaveHeader? header, SaveReason reason, string problem) Read(ReadOnlyMemory<byte> json,
            SaveConversions conversions, int room)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8Json: json,
                    options: new JsonDocumentOptions { AllowDuplicateProperties = false });
            JsonElement root = document.RootElement;
            if (root.ValueKind is not JsonValueKind.Object || Whole(root: root, name: "format", minimum: 0,
                    maximum: int.MaxValue) is not { } format || Whole(root: root, name: "compatibility", minimum: 1,
                            maximum: int.MaxValue) is not { } compatibility)
            {
                return (null, SaveReason.Changed, Form);
            }

            (SaveHeader facts, string? wrong) = Facts(root: root);
            SaveHeader header = facts with { Format = (int)format, Compatibility = (int)compatibility };
            if (compatibility != SaveContainer.Compatibility || format > SaveContainer.Format)
            {
                return (header, SaveReason.Release, FormattableString.Invariant(
                        formattable: $"SAVE_RELEASE {format} {compatibility}"));
            }

            if (!conversions.Covers(format: header.Format))
            {
                return (null, SaveReason.Changed, FormattableString.Invariant(
                        formattable: $"SAVE_HEADER_FORMAT {format}"));
            }

            if (json.Length > MaximumBytes || Whole(root: root, name: "bodyLength", minimum: room + 1L,
                    maximum: long.MaxValue) is not null || Whole(root: root, name: "bodyLimit",
                            minimum: SaveContainer.MaximumBodyBytes + 1L, maximum: long.MaxValue) is not null)
            {
                return (header, SaveReason.Release, SaveContainer.FileSize);
            }

            return wrong is null ? (header, SaveReason.None, "") : (header, SaveReason.Changed, Field + wrong);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            return (null, SaveReason.Changed, Form);
        }
    }

    /// <summary>
    /// Gets what is wrong with facts that are to be written, or null. The limits are those that a reader applies.
    /// </summary>
    internal static string? Problem(SaveHeader header)
    {
        (string name, bool fits)[] fields =
        [
            ("release", Fits(text: header.Release, maximum: MaximumRelease)),
            ("runId", IsHex(text: header.RunId, length: RunIdLength)),
            ("runName", Fits(text: header.RunName, maximum: MaximumName)),
            ("kind", Enum.IsDefined(value: header.Kind)),
            ("sequence", header.Sequence is >= 1 and <= MaximumSequence),
            ("day", header.Day is >= 1 and <= MaximumDay),
            ("savedAt", header.SavedAt is >= 0 and <= SaveHeader.LatestTime),
            ("elapsed", header.Elapsed >= 0),
            ("bodyLength", header.BodyLength is >= 1 and <= SaveContainer.MaximumFileBytes),
            ("bodyLimit", header.BodyLimit is >= 1 and <= SaveContainer.MaximumBodyBytes),
        ];
        string? wrong = fields.FirstOrDefault(predicate: field => !field.fits).name;
        return wrong is null ? null : Field + wrong;
    }

    private const string Form = "SAVE_HEADER_FORM";
    private const string Field = "SAVE_HEADER_FIELD ";
    private const int MaximumRelease = 32;
    private const int RunIdLength = 32;
    private const int MaximumName = 256;
    private const long MaximumSequence = 99_999_999;
    private const int MaximumDay = 1_000_000;

    private static readonly string[] _kinds = ["manual", "dawn", "exit"];
    private static readonly string[] _results = ["in-progress", "victory"];
    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    /// <summary>
    /// Reads the fields behind the version numbers and names the first one that is wrong. The time of the run came
    /// later than the others but before the release, so a save of the development time without it is good.
    /// </summary>
    private static (SaveHeader facts, string? wrong) Facts(JsonElement root)
    {
        string? release = Text(root: root, name: "release", fits: text => Fits(text: text, maximum: MaximumRelease));
        string? runId = Text(root: root, name: "runId", fits: text => IsHex(text: text, length: RunIdLength));
        string? runName = Text(root: root, name: "runName", fits: text => Fits(text: text, maximum: MaximumName));
        int kind = Choice(root: root, name: "kind", names: _kinds);
        long? sequence = Whole(root: root, name: "sequence", minimum: 1, maximum: MaximumSequence);
        long? day = Whole(root: root, name: "day", minimum: 1, maximum: MaximumDay);
        bool? night = Flag(root: root, name: "night");
        int result = Choice(root: root, name: "result", names: _results);
        long? savedAt = Whole(root: root, name: "savedAt", minimum: 0, maximum: SaveHeader.LatestTime);
        long? elapsed = root.TryGetProperty(propertyName: "elapsed", value: out _) ? Whole(root: root,
                name: "elapsed", minimum: 0, maximum: long.MaxValue) : 0;
        long? length = Whole(root: root, name: "bodyLength", minimum: 1, maximum: SaveContainer.MaximumFileBytes);
        long? limit = Whole(root: root, name: "bodyLimit", minimum: 1, maximum: SaveContainer.MaximumBodyBytes);
        string? digits = Text(root: root, name: "bodySha256", fits: text => IsHex(text: text, length: 64));
        (string name, bool known)[] fields =
        [
            ("release", release is not null), ("runId", runId is not null), ("runName", runName is not null),
            ("kind", kind >= 0), ("sequence", sequence is not null), ("day", day is not null),
            ("night", night is not null), ("result", result >= 0), ("savedAt", savedAt is not null),
            ("elapsed", elapsed is not null),
            ("bodyLength", length is not null), ("bodyLimit", limit is not null), ("bodySha256", digits is not null),
        ];
        var facts = new SaveHeader
        {
            Release = release ?? "",
            RunId = runId ?? "",
            RunName = runName ?? "",
            Kind = (SaveKind)Math.Max(val1: kind, val2: 0),
            Sequence = sequence.GetValueOrDefault(),
            Day = (int)day.GetValueOrDefault(),
            Night = night.GetValueOrDefault(),
            Victory = result == 1,
            SavedAt = savedAt.GetValueOrDefault(),
            Elapsed = elapsed.GetValueOrDefault(),
            BodyLength = (int)length.GetValueOrDefault(),
            BodyLimit = (int)limit.GetValueOrDefault(),
            BodySha256 = digits ?? "",
        };
        return (facts, fields.FirstOrDefault(predicate: field => !field.known).name);
    }

    private static long? Whole(JsonElement root, string name, long minimum, long maximum)
    {
        return root.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number)
                && number >= minimum && number <= maximum ? number : null;
    }

    private static bool? Flag(JsonElement root, string name)
    {
        return root.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? value.ValueKind is JsonValueKind.True : null;
    }

    /// <summary>Gets the place of the text in the list, or -1.</summary>
    private static int Choice(JsonElement root, string name, string[] names)
    {
        return Array.IndexOf(array: names, value: Text(root: root, name: name, fits: _ => true));
    }

    /// <summary>Gets a text that fits. A text with half of a character is valid JSON, but reading it fails.</summary>
    private static string? Text(JsonElement root, string name, Predicate<string> fits)
    {
        try
        {
            return root.TryGetProperty(propertyName: name, value: out JsonElement value)
                    && value.ValueKind is JsonValueKind.String && value.GetString() is { } text && fits(obj: text)
                    ? text : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static bool Fits(string text, int maximum)
    {
        if (text.Length == 0 || text.Length > maximum)
        {
            return false;
        }

        try
        {
            return _utf8.GetByteCount(chars: text) > 0;
        }
        catch (EncoderFallbackException)
        {
            return false;
        }
    }

    private static bool IsHex(string text, int length)
    {
        return text.Length == length && text.All(predicate: digit => digit is (>= '0' and <= '9')
                or (>= 'a' and <= 'f'));
    }
}
