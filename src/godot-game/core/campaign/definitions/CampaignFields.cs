using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads and checks single fields of the campaign tables. A refused field throws an InvalidDataException with the text
/// <c>field, value raw JSON, reason</c>; a section or a row puts its own name in front of the field, and the run
/// definitions loader puts the document path in front of both.
/// </summary>
internal static class CampaignFields
{
    internal const int MaximumCount = 10000;

    internal static T Section<T>(JsonElement parent, string field, Func<JsonElement, T> read)
    {
        JsonElement? value = Find(parent: parent, field: field);
        return value is { ValueKind: JsonValueKind.Object } section
                ? Within(prefix: field, read: () => read(arg: section))
                : throw Refuse(parent: parent, field: field, reason: "must be an object");
    }

    internal static T Within<T>(string prefix, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException(message: prefix + "." + error.Message, innerException: error);
        }
    }

    internal static ImmutableArray<JsonElement> Rows(JsonElement parent, string field)
    {
        return Find(parent: parent, field: field) is { ValueKind: JsonValueKind.Array } rows
                && rows.GetArrayLength() > 0 ? [.. rows.EnumerateArray()]
                : throw Refuse(parent: parent, field: field, reason: "must be a list with at least one entry");
    }

    internal static int Whole(JsonElement parent, string field, int minimum, int maximum)
    {
        return Find(parent: parent, field: field) is { ValueKind: JsonValueKind.Number } value
                && value.TryGetInt32(value: out int number) && number >= minimum && number <= maximum ? number
                : throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                        formattable: $"must be a whole number from {minimum} to {maximum}"));
    }

    internal static int Percent(JsonElement parent, string field, int minimum = 0)
    {
        return Whole(parent: parent, field: field, minimum: minimum, maximum: 100);
    }

    internal static decimal Exact(JsonElement parent, string field, decimal minimum, decimal maximum)
    {
        return Find(parent: parent, field: field) is { ValueKind: JsonValueKind.Number } value
                && value.TryGetDecimal(value: out decimal number) && number >= minimum && number <= maximum ? number
                : throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                        formattable: $"must be a number from {minimum} to {maximum}"));
    }

    /// <summary>Reads authored seconds as milliseconds.</summary>
    internal static decimal Time(JsonElement parent, string field, decimal minimum = 0.001m)
    {
        return Exact(parent: parent, field: field, minimum: minimum, maximum: RunDefinitions.MaximumDurationSeconds)
                * 1000;
    }

    /// <summary>Reads an authored distance above zero as whole subunits.</summary>
    internal static long Distance(JsonElement parent, string field, decimal minimum = 0.001m)
    {
        decimal subunits = Exact(parent: parent, field: field, minimum: minimum, maximum: 1000)
                * RunWorld.SubunitsPerUnit;
        return subunits == decimal.Truncate(d: subunits) ? (long)subunits
                : throw Refuse(parent: parent, field: field, reason: "must be a multiple of 0.001 units");
    }

    /// <summary>Reads a list of the lowest and the highest amount.</summary>
    internal static (int lowest, int highest) Range(JsonElement parent, string field, int minimum)
    {
        ImmutableArray<JsonElement> ends = Rows(parent: parent, field: field);
        return ends.Length == 2 && ends[0].ValueKind is JsonValueKind.Number
                && ends[1].ValueKind is JsonValueKind.Number && ends[0].TryGetInt32(value: out int lowest)
                && ends[1].TryGetInt32(value: out int highest) && lowest >= minimum && highest >= lowest
                && highest <= MaximumCount ? (lowest, highest)
                : throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                        formattable: $"must be the lowest and the highest amount, from {minimum} to {MaximumCount}"));
    }

    /// <summary>
    /// Reads a text that a run can carry as an identity. The check of a restored run decides, so a save never holds a
    /// text of a table that its own load refuses.
    /// </summary>
    internal static string Word(JsonElement parent, string field)
    {
        return Find(parent: parent, field: field) is { } value && Text(value: value) is { } text
                && RunCamp.ValidId(id: text) ? text : throw Refuse(parent: parent, field: field,
                        reason: "must be a text of 1 to 128 characters and not only spaces");
    }

    /// <summary>Reads a list of different texts.</summary>
    internal static ImmutableArray<string> List(JsonElement parent, string field)
    {
        ImmutableArray<JsonElement> rows = Rows(parent: parent, field: field);
        ImmutableArray<string> texts = [.. rows.Select(selector: Text).OfType<string>()
                .Where(predicate: RunCamp.ValidId).Distinct(comparer: StringComparer.Ordinal)];
        return texts.Length == rows.Length ? texts
                : throw Refuse(parent: parent, field: field, reason: "must hold different texts");
    }

    internal static InvalidDataException Refuse(JsonElement parent, string field, string reason)
    {
        return Refuse(field: field, value: Find(parent: parent, field: field) is { } value
                ? Raw(value: value) : "missing", reason: reason);
    }

    internal static InvalidDataException Refuse(string field, string value, string reason)
    {
        return new InvalidDataException(message: field + ", value "
                + (value.Length > MaximumShown ? value[..MaximumShown] : value) + ", " + reason);
    }

    internal static JsonElement? Find(JsonElement parent, string field)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: field,
                value: out JsonElement value) ? value : null;
    }

    /// <summary>Gets the text of a value, or null for another kind and for a text with half a character.</summary>
    internal static string? Text(JsonElement value)
    {
        try
        {
            return value.ValueKind is JsonValueKind.String ? value.GetString() : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private const int MaximumShown = 64;

    /// <summary>The JSON text of a value; a list or an object that spans lines is put on one line.</summary>
    private static string Raw(JsonElement value)
    {
        IEnumerable<string> lines = value.GetRawText().Split(separator: '\n').Select(selector: line => line.Trim());
        return string.Join(separator: ' ', values: lines);
    }
}
