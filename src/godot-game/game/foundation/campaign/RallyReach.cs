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
/// Decides whether E belongs to a rally. The main building wins over everything, and of a rally and a building site the
/// nearer one wins. The prompt and the camp window ask the same rule, so only one of them speaks.
/// </summary>
internal static class RallyReach
{
    /// <summary>The kind of the command that sends a squad.</summary>
    internal const string SendKind = "camp-assault";

    /// <summary>The kind of the command that calls a squad back.</summary>
    internal const string RecallKind = "camp-recall";

    /// <summary>
    /// Gets the rally that E uses, or null when it uses something else. The host decides the reach: a rally counts
    /// when the camp scope of this control has a row for it. At equal distance the ordinally smaller ID wins. A
    /// malformed scope or world gives null, as it does for the building sites.
    /// </summary>
    internal static string? Winner(FoundationRunReadback? readback, long epoch, string? survivor)
    {
        if (readback is null || FoundationCampInteraction.AtMain(readback: readback, epoch: epoch) is not false
                || Offered(readback: readback, epoch: epoch) is not { IsEmpty: false } offered)
        {
            return null;
        }

        try
        {
            return Reader.Actor(world: readback.World, survivor: survivor) is { } actor ? Nearest(readback: readback,
                    epoch: epoch, survivor: survivor, at: actor.X, offered: offered) : null;
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            return null;
        }
    }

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

    private static string? Nearest(FoundationRunReadback readback, long epoch, string? survivor, decimal at,
            ImmutableArray<string> offered)
    {
        (string id, decimal away)[] rallies = [.. Reader.Collection(world: readback.World, name: "Rallies")
                .Select(selector: row => (id: Reader.Text(row: row, name: "Id"), away: Math.Abs(value: Reader.Field(
                        row: row, name: "X").GetDecimal() - at)))
                .Where(predicate: rally => offered.Contains(item: rally.id,
                        equalityComparer: StringComparer.Ordinal))];
        ImmutableArray<string> sites = rallies.Length == 0 ? [] : FoundationCampSites.InReach(readback: readback,
                epoch: epoch, survivor: survivor) ?? [];
        (string id, decimal away)[] nearest = sites.IsEmpty ? [] : [.. FoundationCampSites.Sites(world: readback.World)
                .Where(predicate: site => Reader.Same(left: site.Id, right: sites[index: 0]))
                .Select(selector: site => (site.Id, Math.Abs(value: site.X - at)))];
        string? winner = rallies.Concat(second: nearest).OrderBy(keySelector: target => target.away)
                .ThenBy(keySelector: target => target.id, comparer: StringComparer.Ordinal)
                .Select(selector: target => target.id).FirstOrDefault();
        return rallies.Any(predicate: rally => Reader.Same(left: rally.id, right: winner)) ? winner : null;
    }

    private static string? Named(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.String ? value.GetString() : null;
    }
}
