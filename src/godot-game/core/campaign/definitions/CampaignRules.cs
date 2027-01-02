using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Checks the fields of the campaign tables that can only repeat what the game always does or what another table says.
/// A refused field gives the same message as in <see cref="CampaignFields"/>.
/// </summary>
internal static class CampaignRules
{
    /// <summary>Checks rules that the game always follows and that a table can only repeat.</summary>
    internal static void Words(JsonElement parent, params ReadOnlySpan<(string field, string expected)> rules)
    {
        foreach ((string field, string expected) in rules)
        {
            var cause = FaultCause.Fixed(expected: expected);
            if (!StringComparer.Ordinal.Equals(x: Word(parent: parent, field: field, cause: cause), y: expected))
            {
                throw Refuse(parent: parent, field: field, reason: "must be \"" + expected + "\"", cause: cause);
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
                throw Refuse(parent: parent, field: field, reason: expected ? "must be true" : "must be false",
                        cause: FaultCause.Fixed(expected: expected ? "true" : "false"));
            }
        }
    }

    internal static void FixedList(JsonElement parent, string field, ImmutableArray<string> expected)
    {
        if (!List(parent: parent, field: field).SequenceEqual(second: expected, comparer: StringComparer.Ordinal))
        {
            throw Refuse(parent: parent, field: field, reason: "must be " + string.Join(separator: ", ",
                    values: expected) + " in this order", cause: FaultCause.Entries);
        }
    }

    /// <summary>Compares a number with the one another table holds for the same rule.</summary>
    internal static void Same(JsonElement parent, string field, decimal? other, string authority)
    {
        if (other is null || Find(parent: parent, field: field) is not { ValueKind: JsonValueKind.Number } value
                || !value.TryGetDecimal(value: out decimal number) || number != other)
        {
            throw Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                    formattable: $"must equal {authority}, which is {(object?)other ?? "no number"}"),
                    cause: Find(parent: parent, field: field) is { ValueKind: JsonValueKind.Number }
                            ? FaultCause.Same(authority: authority) : FaultCause.Number);
        }
    }

    /// <summary>Checks a field that must be there and hold nothing.</summary>
    internal static void Empty(JsonElement parent, string field)
    {
        if (Find(parent: parent, field: field) is not { ValueKind: JsonValueKind.Null })
        {
            throw Refuse(parent: parent, field: field, reason: "must be null",
                    cause: FaultCause.Fixed(expected: "null"));
        }
    }

    /// <summary>Refuses a field that an older table still holds.</summary>
    internal static void Retired(JsonElement parent, string field, string reason)
    {
        if (Find(parent: parent, field: field) is not null)
        {
            throw Refuse(parent: parent, field: field, reason: "the field is retired: " + reason,
                    cause: FaultCause.Retired);
        }
    }
}
