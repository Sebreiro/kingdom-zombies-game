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
/// <c>field, value raw JSON, reason</c>; a section or a row puts its own name in front of the field, and the
/// loader puts the document path in front of both. The place of the wrong value and the reason stand inside
/// (<see cref="FieldFault"/>).
/// </summary>
internal static class CampaignFields
{
    internal const int MaximumCount = 10000;

    internal static T Section<T>(JsonElement parent, string field, Func<JsonElement, T> read)
    {
        JsonElement? value = Find(parent: parent, field: field);
        return value is { ValueKind: JsonValueKind.Object } section
                ? Within(prefix: field, read: () => read(arg: section))
                : throw Refuse(parent: parent, field: field, reason: "must be an object",
                        cause: FaultCause.Entries);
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
        if (Find(parent: parent, field: field) is not { ValueKind: JsonValueKind.Array } list
                || list.GetArrayLength() == 0)
        {
            throw Refuse(parent: parent, field: field, reason: "must be a list with at least one entry",
                    cause: FaultCause.Entries);
        }

        ImmutableArray<JsonElement>.Builder rows = ImmutableArray.CreateBuilder<JsonElement>(
                initialCapacity: list.GetArrayLength());
        foreach (JsonElement row in list.EnumerateArray())
        {
            rows.Add(item: row);
        }

        return rows.MoveToImmutable();
    }

    internal static int Whole(JsonElement parent, string field, int minimum, int maximum,
            FaultCause? cause = null)
    {
        return Find(parent: parent, field: field) is { ValueKind: JsonValueKind.Number } value
                && value.TryGetInt32(value: out int number) && number >= minimum && number <= maximum ? number
                : throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                        formattable: $"must be a whole number from {minimum} to {maximum}"),
                        cause: Figure(value: Find(parent: parent, field: field), limits: FaultCause.Whole(
                                minimum: minimum, maximum: maximum), other: cause));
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
                        formattable: $"must be a number from {minimum} to {maximum}"),
                        cause: Figure(value: Find(parent: parent, field: field), limits: FaultCause.Between(
                                minimum: minimum, maximum: maximum)));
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
                : throw Refuse(parent: parent, field: field, reason: "must be a multiple of 0.001 units",
                        cause: FaultCause.Multiple(step: 0.001m));
    }

    /// <summary>
    /// Reads a list of the lowest and the highest amount. The cause is for a minimum that comes from another field.
    /// </summary>
    internal static (int lowest, int highest) Range(JsonElement parent, string field, int minimum,
            FaultCause? cause = null)
    {
        ImmutableArray<JsonElement> ends = Rows(parent: parent, field: field);
        string reason = FormattableString.Invariant(
                formattable: $"must be the lowest and the highest amount, from {minimum} to {MaximumCount}");
        if (ends.Length != 2)
        {
            throw Refuse(parent: parent, field: field, reason: reason, cause: FaultCause.Entries);
        }

        var limits = FaultCause.Whole(minimum: minimum, maximum: MaximumCount);
        int lowest = Amount(end: ends[0]);
        int highest = Amount(end: ends[1]);
        return highest >= lowest ? (lowest, highest) : throw Refuse(parent: parent, field: field, reason: reason,
                place: ends[1], cause: FaultCause.Relation(other: ends[0]));

        int Amount(JsonElement end)
        {
            return end.ValueKind is JsonValueKind.Number && end.TryGetInt32(value: out int amount)
                    && amount >= minimum && amount <= MaximumCount ? amount : throw Refuse(parent: parent,
                            field: field, reason: reason, place: end, cause: Figure(value: end, limits: limits,
                                    other: cause));
        }
    }

    /// <summary>
    /// Reads a text that a run can carry as an identity. The check of a restored run decides, so a save never holds a
    /// text of a table that its own load refuses. A field with one right text gives it as the cause.
    /// </summary>
    internal static string Word(JsonElement parent, string field, FaultCause? cause = null)
    {
        return Find(parent: parent, field: field) is { } value && Text(value: value) is { } text
                && RunCamp.ValidId(id: text) ? text : throw Refuse(parent: parent, field: field,
                        reason: "must be a text of 1 to 128 characters and not only spaces",
                        cause: cause ?? FaultCause.Text);
    }

    /// <summary>Reads a list of different texts.</summary>
    internal static ImmutableArray<string> List(JsonElement parent, string field)
    {
        var texts = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Rows(parent: parent, field: field))
        {
            bool word = Text(value: row) is { } text && RunCamp.ValidId(id: text);
            if (!word || !texts.Add(item: Text(value: row) ?? ""))
            {
                throw Refuse(parent: parent, field: field, reason: "must hold different texts", place: row,
                        cause: word ? FaultCause.Twice : FaultCause.Text);
            }
        }

        return [.. Rows(parent: parent, field: field).Select(selector: Text).OfType<string>()];
    }

    /// <summary>Refuses the whole value of a field, or says that the parent does not have it.</summary>
    internal static InvalidDataException Refuse(JsonElement parent, string field, string reason, FaultCause cause)
    {
        JsonElement? value = Find(parent: parent, field: field);
        return value is { } place ? Refuse(parent: parent, field: field, reason: reason, place: place, cause: cause)
                : parent.ValueKind is JsonValueKind.Object ? FieldFault.Missing(message: Message(field: field,
                        value: "missing", reason: reason), parent: parent, member: field, cause: FaultCause.Empty)
                        : Refuse(field: field, value: "missing", reason: reason, place: parent,
                                cause: FaultCause.Entries);
    }

    /// <summary>Refuses a part of the value of a field. The log gets the whole value, and the host the part.</summary>
    internal static InvalidDataException Refuse(JsonElement parent, string field, string reason, JsonElement place,
            FaultCause cause)
    {
        return Refuse(field: field, value: Find(parent: parent, field: field) is { } value ? Raw(value: value)
                : "missing", reason: reason, place: place, cause: cause);
    }

    /// <summary>Refuses the value at a place, with another text for it in the log.</summary>
    internal static InvalidDataException Refuse(string field, string value, string reason, JsonElement place,
            FaultCause cause)
    {
        return FieldFault.At(message: Message(field: field, value: value, reason: reason), value: place, cause: cause);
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

    private static string Message(string field, string value, string reason)
    {
        return field + ", value " + (value.Length > MaximumShown ? value[..MaximumShown] : value) + ", " + reason;
    }

    /// <summary>
    /// Tells a value that is no number at all from a number outside its limits. The other cause is for a limit that
    /// comes from another field: it explains each amount that would be right without this limit.
    /// </summary>
    private static FaultCause Figure(JsonElement? value, FaultCause limits, FaultCause? other = null)
    {
        return value is not { ValueKind: JsonValueKind.Number } number ? FaultCause.Number
                : other is not null && number.TryGetInt32(value: out int amount) && amount is >= 1 and <= MaximumCount
                        ? other : limits;
    }

    /// <summary>The JSON text of a value; a list or an object that spans lines is put on one line.</summary>
    private static string Raw(JsonElement value)
    {
        IEnumerable<string> lines = value.GetRawText().Split(separator: '\n').Select(selector: line => line.Trim());
        return string.Join(separator: ' ', values: lines);
    }
}
