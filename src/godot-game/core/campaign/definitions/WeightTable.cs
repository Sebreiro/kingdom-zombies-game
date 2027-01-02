using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>Whole weights in table order that add up to exactly 100, so a roll of 0 to 99 is an exact share.</summary>
internal sealed record WeightTable
{
    internal const int Total = 100;

    internal WeightTable(ImmutableArray<int> weights)
    {
        if (weights.IsDefault || weights.Any(predicate: weight => weight < 0) || weights.Sum() != Total)
        {
            throw new ArgumentException(message: "WEIGHT_TABLE_TOTAL", paramName: nameof(weights));
        }

        Weights = weights;
    }

    internal ImmutableArray<int> Weights { get; }

    internal static WeightTable Read(JsonElement parent, string field, int count)
    {
        ImmutableArray<JsonElement> rows = CampaignFields.Rows(parent: parent, field: field);
        if (rows.Length != count)
        {
            throw CampaignFields.Refuse(parent: parent, field: field, reason: FormattableString.Invariant(
                    formattable: $"must hold {count} weights"), cause: FaultCause.Entries);
        }

        ImmutableArray<int> weights = [.. rows.Select(selector: row => row.ValueKind is JsonValueKind.Number
                && row.TryGetInt32(value: out int weight) && weight is >= 0 and <= Total ? weight
                : throw CampaignFields.Refuse(parent: parent, field: field,
                        reason: "must hold whole weights from 0 to 100", place: row,
                        cause: row.ValueKind is JsonValueKind.Number ? FaultCause.Whole(minimum: 0, maximum: Total)
                                : FaultCause.Number))];
        int sum = weights.Sum();
        return sum == Total ? new WeightTable(weights: weights) : throw CampaignFields.Refuse(parent: parent,
                field: field, reason: FormattableString.Invariant(
                        formattable: $"adds up to {sum} and must add up to {Total}"), cause: FaultCause.Entries);
    }

    /// <summary>The index of the entry a roll from 0 to 99 falls on.</summary>
    internal int Pick(int roll)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value: roll);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value: roll, other: Total);
        int index = 0;
        for (int above = Weights[0]; roll >= above; above += Weights[index])
        {
            index++;
        }

        return index;
    }
}
