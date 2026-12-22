using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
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
    internal static long Distance(JsonElement parent, string field)
    {
        decimal subunits = Exact(parent: parent, field: field, minimum: 0.001m, maximum: 1000)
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

    internal static string Word(JsonElement parent, string field)
    {
        return Find(parent: parent, field: field) is { ValueKind: JsonValueKind.String } value
                && value.GetString() is { Length: > 0 and <= 128 } text ? text
                : throw Refuse(parent: parent, field: field, reason: "must be a text of 1 to 128 characters");
    }

    /// <summary>Checks rules that the game always follows and that a table can only repeat.</summary>
    internal static void Words(JsonElement parent, params ReadOnlySpan<(string field, string expected)> rules)
    {
        foreach ((string field, string expected) in rules)
        {
            if (!StringComparer.Ordinal.Equals(x: Word(parent: parent, field: field), y: expected))
            {
                throw Refuse(parent: parent, field: field, reason: "must be \"" + expected + "\"");
            }
        }
    }

    /// <summary>Checks switches that the game never changes.</summary>
    internal static void Flags(JsonElement parent, bool expected, params ReadOnlySpan<string> fields)
    {
        JsonValueKind kind = expected ? JsonValueKind.True : JsonValueKind.False;
        foreach (string field in fields)
        {
            if (Find(parent: parent, field: field)?.ValueKind != kind)
            {
                throw Refuse(parent: parent, field: field, reason: expected ? "must be true" : "must be false");
            }
        }
    }

    /// <summary>Reads a list of different texts.</summary>
    internal static ImmutableArray<string> List(JsonElement parent, string field)
    {
        ImmutableArray<JsonElement> rows = Rows(parent: parent, field: field);
        ImmutableArray<string> texts = [.. rows.Where(predicate: row => row.ValueKind is JsonValueKind.String)
                .Select(selector: row => row.GetString() ?? "").Where(predicate: text => text.Length is > 0 and <= 128)
                .Distinct(comparer: StringComparer.Ordinal)];
        return texts.Length == rows.Length ? texts
                : throw Refuse(parent: parent, field: field, reason: "must hold different texts");
    }

    internal static void FixedList(JsonElement parent, string field, ImmutableArray<string> expected)
    {
        if (!List(parent: parent, field: field).SequenceEqual(second: expected, comparer: StringComparer.Ordinal))
        {
            throw Refuse(parent: parent, field: field, reason: "must be " + string.Join(separator: ", ",
                    values: expected) + " in this order");
        }
    }

    /// <summary>Compares a number with the one another table holds for the same rule.</summary>
    internal static void Same(JsonElement parent, string field, decimal? other, string authority)
    {
        if (other is null || Exact(parent: parent, field: field, minimum: 0, maximum: decimal.MaxValue) != other)
        {
            throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                    formattable: $"must equal {authority}, which is {(object?)other ?? "no number"}"));
        }
    }

    /// <summary>Refuses a field that an older table still holds.</summary>
    internal static void Retired(JsonElement parent, string field, string reason)
    {
        if (Find(parent: parent, field: field) is not null)
        {
            throw Refuse(parent: parent, field: field, reason: "the field is retired: " + reason);
        }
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

    private const int MaximumShown = 64;

    private static JsonElement? Find(JsonElement parent, string field)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: field,
                value: out JsonElement value) ? value : null;
    }

    /// <summary>The JSON text of a value; a list or an object that spans lines is put on one line.</summary>
    private static string Raw(JsonElement value)
    {
        IEnumerable<string> lines = value.GetRawText().Split(separator: '\n').Select(selector: line => line.Trim());
        return string.Join(separator: ' ', values: lines);
    }
}
