using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks rules of the configuration files that a single field of <see cref="JsonFields"/> does not know. Each refusal
/// has the message for the log, the place of the wrong value and the reason.
/// </summary>
internal static class FieldRules
{
    /// <summary>Refuses the value at the place when the condition does not hold.</summary>
    internal static void Require(bool condition, string field, JsonElement place, FaultCause cause)
    {
        if (!condition)
        {
            throw FieldFault.At(message: field, value: place, cause: cause);
        }
    }

    /// <summary>
    /// Checks a group of members that have only one right value each, in their order. The expected value is a text, a
    /// flag, a whole number or null. A member of the wrong kind gives its own name to the log, and a wrong value gives
    /// the name of the group. The place is the exact member in both cases.
    /// </summary>
    internal static void Expect(JsonElement parent, string field,
            params ReadOnlySpan<(string member, object? expected)> values)
    {
        foreach ((string member, object? expected) in values)
        {
            if (expected is int number)
            {
                _ = Integer(parent: parent, field: member, minimum: number, maximum: number);
                continue;
            }

            JsonElement value = Field(parent: parent, field: member);
            var cause = FaultCause.Fixed(expected: expected switch
            {
                null => "null",
                bool flag => flag ? "true" : "false",
                _ => (string)expected,
            });
            object? actual = value.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.String when expected is not bool => value.GetString(),
                _ => null,
            };
            bool kind = expected is bool ? actual is bool : actual is string { Length: > 0 and <= 128 }
                    || expected is null && value.ValueKind is JsonValueKind.Null;
            Require(condition: kind, field: member, place: value, cause: cause);
            Require(condition: Equals(objA: actual, objB: expected), field: field, place: value, cause: cause);
        }
    }

    /// <summary>
    /// Refuses a number below a limit that another value gives. The check of the number itself follows in the reader.
    /// </summary>
    internal static void NotBelow(JsonElement value, string field, decimal limit, FaultCause cause)
    {
        Require(condition: value.ValueKind is not JsonValueKind.Number
                || !value.TryGetDecimal(value: out decimal number) || number >= limit, field: field, place: value,
                cause: cause);
    }

    /// <summary>
    /// Refuses a number above a limit that another value gives. The check of the number itself follows in the reader.
    /// </summary>
    internal static void NotAbove(JsonElement value, string field, decimal limit, FaultCause cause)
    {
        Require(condition: value.ValueKind is not JsonValueKind.Number
                || !value.TryGetDecimal(value: out decimal number) || number <= limit, field: field, place: value,
                cause: cause);
    }

    /// <summary>
    /// Reads a part of a whole that is above 0, or from 0 on, and at most 1 or below 1. The host reads the limits with
    /// three decimals.
    /// </summary>
    internal static decimal Fraction(JsonElement parent, string field, bool zero = false, bool one = true)
    {
        JsonElement value = Field(parent: parent, field: field);
        Require(condition: value.ValueKind is JsonValueKind.Number, field: field, place: value,
                cause: FaultCause.Number);
        Require(condition: value.TryGetDecimal(value: out decimal part) && part >= 0 && (zero || part > 0)
                && part <= 1 && (one || part < 1), field: field, place: value,
                cause: FaultCause.Between(minimum: zero ? 0 : 0.001m, maximum: one ? 1 : 0.999m));
        return part;
    }

    /// <summary>Refuses a text of a list that nothing knows and one that stands there twice.</summary>
    internal static void Names(JsonElement list, string field, Func<string, bool> known)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement value in list.EnumerateArray())
        {
            string name = ReadText(value: value, field: field);
            Require(condition: known(arg: name), field: field, place: value, cause: FaultCause.Unknown);
            Require(condition: seen.Add(item: name), field: field, place: value, cause: FaultCause.Twice);
        }
    }

    /// <summary>Gets the first text that stands in the list a second time, or the first one when all differ.</summary>
    internal static JsonElement Repeated(ImmutableArray<JsonElement> values)
    {
        var seen = new HashSet<string?>(comparer: StringComparer.Ordinal);
        return values.Where(predicate: value => !seen.Add(item: value.GetString())).FirstOrDefault(
                defaultValue: values[0]);
    }

    /// <summary>
    /// Gets the member of the first row that does not have the expected text at its place, or the whole list when it
    /// has too few or too many rows.
    /// </summary>
    internal static JsonElement Mismatch(JsonElement rows, string field, ImmutableArray<string> expected)
    {
        return rows.EnumerateArray().Zip(second: expected).Where(predicate: pair => !StringComparer.Ordinal.Equals(
                x: Text(parent: pair.First, field: field), y: pair.Second)).Select(selector: pair => Field(
                        parent: pair.First, field: field)).FirstOrDefault(defaultValue: rows);
    }

    /// <summary>
    /// Makes the error for a row that a list does not have. When another row has an ID that nothing knows, this ID is
    /// the wrong value. Otherwise the list lacks a row.
    /// </summary>
    internal static InvalidDataException Absent(string id, JsonElement rows, string field,
            ImmutableArray<string> known)
    {
        foreach (JsonElement row in rows.EnumerateArray())
        {
            JsonElement value = Field(parent: row, field: field);
            if (!known.Contains(value: Text(parent: row, field: field), comparer: StringComparer.Ordinal))
            {
                return FieldFault.At(message: id, value: value, cause: FaultCause.Unknown);
            }
        }

        return FieldFault.At(message: id, value: rows, cause: FaultCause.Entries);
    }
}
