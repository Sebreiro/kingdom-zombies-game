using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Finds the rally in reach. It says nothing about the key: <see cref="TargetChoice"/> decides what an interaction does
/// when more than the rally is in reach.
/// </summary>
internal static class RallyReach
{
    /// <summary>The kind of the command that sends a squad.</summary>
    internal const string SendKind = "camp-assault";

    /// <summary>The kind of the command that calls a squad back.</summary>
    internal const string RecallKind = "camp-recall";

    /// <summary>
    /// Gets the rally in reach, or null. The host decides the reach: a rally counts when the camp scope of this control
    /// has a row for it. Of two the nearer one counts, and at the same distance the ordinally smaller ID. A malformed
    /// scope or world gives null, as it does for the building sites.
    /// </summary>
    internal static string? InReach(FoundationRunReadback? readback, long epoch, string? survivor)
    {
        if (readback is null || Offered(readback: readback, epoch: epoch) is not { IsEmpty: false } offered)
        {
            return null;
        }

        try
        {
            return Reader.Actor(world: readback.World, survivor: survivor) is not { } actor ? null
                    : Reader.Collection(world: readback.World, name: "Rallies")
                            .Select(selector: row => (id: Reader.Text(row: row, name: "Id"), away: Math.Abs(
                                    value: Reader.Field(row: row, name: "X").GetDecimal() - actor.X)))
                            .Where(predicate: rally => offered.Contains(item: rally.id,
                                    equalityComparer: StringComparer.Ordinal))
                            .OrderBy(keySelector: rally => rally.away)
                            .ThenBy(keySelector: rally => rally.id, comparer: StringComparer.Ordinal)
                            .Select(selector: rally => rally.id).FirstOrDefault();
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Gets the rallies with a row in the camp scope of the control. There is none while the scope does not say whether
    /// the player stands at the main building.
    /// </summary>
    private static ImmutableArray<string> Offered(FoundationRunReadback readback, long epoch)
    {
        if (FoundationCampInteraction.AtMain(readback: readback, epoch: epoch) is null)
        {
            return [];
        }

        return [.. readback.Views[key: FoundationCampInteraction.CampScope].Rows
                .Where(predicate: row => Named(row: row, name: "Kind") is SendKind or RecallKind)
                .Select(selector: row => Named(row: row, name: "TargetId")).OfType<string>()];
    }

    private static string? Named(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.String ? value.GetString() : null;
    }
}
