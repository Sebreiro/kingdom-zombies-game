using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Outcome;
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

    /// <summary>
    /// Is true when everybody may see a shot in its flight. A spit or an arrow of a zombie would show where the zombie
    /// stands, so it is public only on explored ground. Every other arrow is public everywhere.
    /// </summary>
    internal static bool Seen(RunPublication root, ProjectileArrow shot)
    {
        return !FromZombie(root: root, shot: shot)
                || Visible(root: root, x: shot.At(now: root.ElapsedMilliseconds).x);
    }

    /// <summary>
    /// Gets the row of the left and of the right rally, or no row for a run without a camp. The next portal is null
    /// while it is unexplored and also when none is left, so the row never tells of an unknown portal.
    /// </summary>
    internal static ImmutableArray<JsonElement> Rallies(RunPublication root)
    {
        return [.. new[] { SiteSide.Left, SiteSide.Right }.Select(selector: side => RallyOffer.For(root: root,
                side: side)).OfType<RallyOffer>().Select(selector: offer => JsonSerializer.SerializeToElement(value: new
                {
                    offer.Id,
                    Side = offer.Side.ToString(),
                    offer.X,
                    offer.Stationed,
                    offer.Ready,
                    offer.Needed,
                    offer.Melee,
                    offer.Archers,
                    offer.Unarmed,
                    offer.Next,
                    State = offer.State.ToString(),
                    Order = offer.Order?.Id,
                    offer.Target,
                    offer.Out,
                    offer.OnTheWay,
                }))];
    }

    /// <summary>Gets the victory and the defeat of the run, or null while there was neither.</summary>
    internal static JsonElement? Outcome(RunPublication root)
    {
        CampaignOutcome outcome = root.Campaign.Outcome;
        return outcome.VictoryAt is null && outcome.DefeatAt is null ? null
                : JsonSerializer.SerializeToElement(value: new
                {
                    outcome.VictoryAt,
                    outcome.VictoryDay,
                    outcome.Dismissed,
                    outcome.DefeatAt,
                    outcome.DefeatDay,
                    outcome.MainDestroyed,
                    outcome.NoSurvivors,
                });
    }

    /// <summary>
    /// Is true for a shot of a zombie, also when the zombie has died or left the run since. A test stand-in is no
    /// zombie.
    /// </summary>
    private static bool FromZombie(RunPublication root, ProjectileArrow shot)
    {
        return shot.Type == ProjectileType.Spit || shot.Hostile
                && (SnapshotPopulationValidation.IssuedZombie(root: root, id: shot.SourceId)
                        || root.Population.Survivors.Any(predicate: survivor => StringComparer.Ordinal.Equals(
                                x: survivor.Id, y: shot.SourceId) && HostileProjections.IsZombie(
                                        definitions: root.Definitions, survivor: survivor)));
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
