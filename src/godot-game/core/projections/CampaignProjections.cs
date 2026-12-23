using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds the public rows of the campaign and decides what the explored ground lets everybody know. A zombie, its
/// corpse, a shot of a zombie, the end of a shot and a portal are public only on ground that a survivor has seen.
/// </summary>
internal static class CampaignProjections
{
    /// <summary>
    /// Is true when a place in world subunits is on explored ground. A run without a campaign explores nothing, so all
    /// of its places are public.
    /// </summary>
    internal static bool Visible(RunPublication root, decimal x)
    {
        return root.Campaign.IsEmpty || ExploredGround.Contains(campaign: root.Campaign, x: x);
    }

    /// <summary>Is true for a pile or a corpse of this run that lies on unexplored ground.</summary>
    internal static bool HiddenLoot(RunPublication root, string id)
    {
        return root.Loot.Targets.TryGetValue(key: id, value: out LootTarget? target) && target.Generated
                && !Visible(root: root, x: target.Anchor.Contact.X);
    }

    /// <summary>
    /// Gets the public ID of a target: null when it names a zombie, a corpse or a pile on unexplored ground, or a
    /// zombie that has left the run.
    /// </summary>
    internal static string? Target(RunPublication root, string? id)
    {
        if (id is null || HiddenLoot(root: root, id: id))
        {
            return null;
        }

        RunSurvivor? named = root.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: id));
        bool hidden = named is null ? SnapshotPopulationValidation.IssuedZombie(root: root, id: id)
                : HostileProjections.IsZombie(definitions: root.Definitions, survivor: named)
                        && !Visible(root: root, x: RunCombat.Contact(world: root.World, survivor: named).x);
        return hidden ? null : id;
    }

    /// <summary>Gets one row with the borders of all explored spans, or no row while nothing is explored.</summary>
    internal static ImmutableArray<JsonElement> Explored(RunPublication root)
    {
        ImmutableArray<ExploredSpan> spans = root.Campaign.Explored;
        return spans.IsEmpty ? [] : [JsonSerializer.SerializeToElement(value: new
        {
            Id = "explored",
            Spans = spans.SelectMany(selector: span => new[] { span.From, span.To }),
        })];
    }

    /// <summary>Gets a row for each portal on explored ground, also when it is destroyed.</summary>
    internal static ImmutableArray<JsonElement> Portals(RunPublication root)
    {
        ImmutableArray<TerritoryPortal> places = root.Camp.Territory.Portals;
        return [.. root.Campaign.Portals.Join(inner: places, outerKeySelector: portal => portal.Id,
                innerKeySelector: place => place.Id, resultSelector: (portal, place) => (portal, place.X),
                comparer: StringComparer.Ordinal)
                .Where(predicate: row => Visible(root: root, x: row.X))
                .OrderBy(keySelector: row => row.portal.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => Portal(root: root, portal: row.portal, x: row.X))];
    }

    private static JsonElement Portal(RunPublication root, CampaignPortal portal, long x)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            portal.Id,
            X = x,
            portal.Health,
            Maximum = root.Definitions.Campaign.Portals.Profiles[key: portal.Id].Health,
            portal.DestroyedAt,
        });
    }
}
