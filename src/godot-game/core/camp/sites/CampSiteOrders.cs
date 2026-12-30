using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Camp.Sites.RunCampSites;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>
/// Starts paid structure frames and runs the order lifecycle of the sites slot: destruction, accrued construction,
/// upgrade and rebuild work, paid repairs and completion.
/// </summary>
internal static class CampSiteOrders
{
    /// <summary>Gets the exact frame health: the unfinished fraction of the tier's maximum health.</summary>
    internal static decimal FrameHealth(RunDefinitions definitions, SiteKind kind, int tier)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        return definitions.Camp.Structures.UnfinishedHealthFraction
                * TierOf(definitions: definitions, kind: kind, tier: tier).MaximumHealth;
    }

    /// <summary>
    /// Starts a Construction or Rebuild frame: the structure's Defense row (replacing any destroyed row) becomes a
    /// living, uncompleted frame at the unfinished fraction of the tier maximum, and the structure takes the paid
    /// order with the captured terms; work quantities are worker-seconds.
    /// </summary>
    internal static (RunWorld world, CampSitesState state) StartFrame(RunWorld world, CampSitesState state,
            CampStructure structure, RunDefinitions definitions, SiteOrderKind kind, int tier, int paid,
            decimal workTotal, long now)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: structure);
        if (kind is not (SiteOrderKind.Construction or SiteOrderKind.Rebuild))
        {
            throw new InvalidDataException(message: "RUN_CAMP_ORDER");
        }

        var frame = new WorldDefense(id: structure.Id,
                contact: new WorldPoint(x: structure.X, y: world.Origin.Y + world.GroundContactSubunits),
                completed: false, living: true, isWall: structure.Kind == SiteKind.Wall,
                health: FrameHealth(definitions: definitions, kind: structure.Kind, tier: tier),
                maximum: TierOf(definitions: definitions, kind: structure.Kind, tier: tier).MaximumHealth);
        RunWorld framed = world.WithDefenses(defenses: [.. world.Defenses.Where(predicate: defense =>
                !StringComparer.Ordinal.Equals(x: defense.Id, y: structure.Id)).Append(element: frame)]);
        var order = new SiteOrder(kind: kind, targetTier: tier, paid: paid, workTotal: workTotal, workDone: 0,
                contributors: [], acceptedAt: now);
        return (framed, WithStructure(state: state, structure: structure.WithOrder(order: order)));
    }

    /// <summary>
    /// Runs the order lifecycle of the sites slot over every structure in ordinal ID order: a dead Defense row ends
    /// the order first (destruction wins over completion in the same step), then working records accrue
    /// worker-seconds and an order that reaches its work total completes once at full destination health, and paid
    /// repairs restore health until they close at full health.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        CampBundle result = candidate;
        foreach (string id in candidate.Camp.Sites.Structures.Select(selector: structure => structure.Id)
                .Order(comparer: StringComparer.Ordinal))
        {
            result = Destroy(candidate: result, interval: interval, id: id);
            result = Accrue(candidate: result, interval: interval, id: id);
            result = AccrueRepair(candidate: result, interval: interval, id: id);
        }

        return result;
    }

    /// <summary>
    /// Ends the order of a structure whose Defense row died, once and without refund; the completed tier drops to
    /// 0 and the last completed tier stays. A dead frame that never completed loses its row, so the site is unbuilt
    /// again; any other dead row stays as Destroyed.
    /// </summary>
    internal static CampBundle Destroy(CampBundle candidate, CampInterval interval, string id)
    {
        if (Find(state: candidate.Camp.Sites, id: id) is not { } structure
                || DefenseOf(world: candidate.World, id: id) is not { Living: false } defense)
        {
            return candidate;
        }

        bool lost = !defense.Completed && structure.LastCompletedTier == 0;
        if (structure.Order is null && structure.CompletedTier == 0 && !lost)
        {
            return candidate;
        }

        var ended = new CampStructure(id: id, kind: structure.Kind, side: structure.Side, x: structure.X,
                completedTier: 0, lastCompletedTier: structure.LastCompletedTier, order: null);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites, structure: ended));
        if (structure.Order is not null)
        {
            camp = camp.WithEvent(kind: CampEventKind.OrderEnded, at: interval.Now, subject: id);
        }

        RunWorld world = !lost ? candidate.World : candidate.World.WithDefenses(defenses: [.. candidate.World.Defenses
                .Where(predicate: row => !StringComparer.Ordinal.Equals(x: row.Id, y: id))]);
        return new CampBundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    /// <summary>
    /// Accrues a living structure's Construction, Upgrade or Rebuild order from its counted workers, capped at the
    /// work total, and completes it when the total is reached (an upgrade only on a completed structure). Only the
    /// daylight of the step counts, inside the camp borders too, because nobody works at night (specification 17.9).
    /// </summary>
    private static CampBundle Accrue(CampBundle candidate, CampInterval interval, string id)
    {
        if (Find(state: candidate.Camp.Sites, id: id) is not { Order: { WorkTotal: { } total } order } structure
                || order.Kind is not (SiteOrderKind.Construction or SiteOrderKind.Upgrade or SiteOrderKind.Rebuild)
                || DefenseOf(world: candidate.World, id: id) is not { Living: true } defense)
        {
            return candidate;
        }

        RunDefinitions definitions = interval.Definitions;
        ImmutableArray<string> workers = Contributors(candidate: candidate, definitions: definitions, targetId: id,
                kind: CampActivityKind.Building, x: structure.X,
                reachSubunits: ReachSubunits(definitions: definitions, world: candidate.World, structure: structure),
                since: interval.Previous);
        decimal done = Math.Min(val1: total, val2: order.WorkDone
                + (workers.Length * RunCampClock.Daylight(state: candidate.Camp.Clock, interval: interval) / 1000));
        if (done == total && (order.Kind != SiteOrderKind.Upgrade || defense.Completed))
        {
            return Complete(candidate: candidate, interval: interval, structure: structure, defense: defense);
        }

        if (done == order.WorkDone && workers.SequenceEqual(second: order.Contributors,
                comparer: StringComparer.Ordinal))
        {
            return candidate;
        }

        var next = new SiteOrder(kind: order.Kind, targetTier: order.TargetTier, paid: order.Paid, workTotal: total,
                workDone: done, contributors: workers, acceptedAt: order.AcceptedAt);
        return candidate.WithCamp(camp: candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites,
                structure: structure.WithOrder(order: next))));
    }

    /// <summary>
    /// Repairs a living, completed structure under a paid Repair order: the counted Repairing workers restore the
    /// configured health per worker-second of daylight up to the Defense maximum, WorkDone counts those
    /// worker-seconds and Contributors the counted workers. Damage already applied in this step is covered by the
    /// same fee, and the order closes once at full health with one OrderCompleted. The tick has no money path.
    /// </summary>
    private static CampBundle AccrueRepair(CampBundle candidate, CampInterval interval, string id)
    {
        if (Find(state: candidate.Camp.Sites, id: id) is not { Order: { Kind: SiteOrderKind.Repair } order } structure
                || DefenseOf(world: candidate.World, id: id) is not { Living: true, Completed: true } defense
                || defense.Maximum is not { } maximum)
        {
            return candidate;
        }

        RunDefinitions definitions = interval.Definitions;
        ImmutableArray<string> workers = Contributors(candidate: candidate, definitions: definitions, targetId: id,
                kind: CampActivityKind.Repairing, x: structure.X,
                reachSubunits: ReachSubunits(definitions: definitions, world: candidate.World, structure: structure),
                since: interval.Previous);
        decimal seconds = workers.Length * RunCampClock.Daylight(state: candidate.Camp.Clock, interval: interval)
                / 1000;
        decimal health = Math.Min(val1: maximum, val2: defense.Health
                + (definitions.Camp.Structures.RepairHealthPerWorkerSecond * seconds));
        if (health == maximum)
        {
            return CloseRepair(candidate: candidate, interval: interval, structure: structure, defense: defense);
        }

        if (seconds == 0 && workers.SequenceEqual(second: order.Contributors, comparer: StringComparer.Ordinal))
        {
            return candidate;
        }

        var next = new SiteOrder(kind: order.Kind, targetTier: order.TargetTier, paid: order.Paid, workTotal: null,
                workDone: order.WorkDone + seconds, contributors: workers, acceptedAt: order.AcceptedAt);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites,
                structure: structure.WithOrder(order: next)));
        RunWorld world = health == defense.Health ? candidate.World : candidate.World.WithDefenses(defenses: [..
                candidate.World.Defenses.Select(selector: row => StringComparer.Ordinal.Equals(x: row.Id, y: id)
                        ? defense with { Health = health } : row)]);
        return new CampBundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    /// <summary>
    /// Closes a paid repair at full health: the Defense health becomes its maximum with every other member kept, the
    /// order clears with the completed tiers unchanged and one OrderCompleted is appended; later damage needs a new
    /// purchase.
    /// </summary>
    private static CampBundle CloseRepair(CampBundle candidate, CampInterval interval,
            CampStructure structure, WorldDefense defense)
    {
        decimal maximum = defense.Maximum ?? throw new InvalidDataException(message: "RUN_CAMP_REPAIR");
        RunWorld world = defense.Health == maximum ? candidate.World : candidate.World.WithDefenses(defenses: [..
                candidate.World.Defenses.Select(selector: row => StringComparer.Ordinal.Equals(x: row.Id,
                        y: defense.Id) ? defense with { Health = maximum } : row)]);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites,
                structure: structure.WithOrder(order: null)))
                .WithEvent(kind: CampEventKind.OrderCompleted, at: interval.Now, subject: structure.Id);
        return new CampBundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    /// <summary>
    /// Completes an order once: the Defense becomes completed at the destination tier's full health and maximum, the
    /// structure takes the target tier as its completed and last completed tier, and OrderCompleted is appended.
    /// </summary>
    private static CampBundle Complete(CampBundle candidate, CampInterval interval, CampStructure structure,
            WorldDefense defense)
    {
        SiteOrder order = structure.Order ?? throw new InvalidDataException(message: "RUN_CAMP_ORDER");
        decimal maximum = TierOf(definitions: interval.Definitions, kind: structure.Kind, tier: order.TargetTier)
                .MaximumHealth;
        var completed = new WorldDefense(id: defense.Id, contact: defense.Contact, completed: true, living: true,
                isWall: defense.IsWall, health: maximum, maximum: maximum);
        RunWorld world = candidate.World.WithDefenses(defenses: [.. candidate.World.Defenses.Select(selector: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: defense.Id) ? completed : row)]);
        var finished = new CampStructure(id: structure.Id, kind: structure.Kind, side: structure.Side, x: structure.X,
                completedTier: order.TargetTier, lastCompletedTier: order.TargetTier, order: null);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites, structure: finished))
                .WithEvent(kind: CampEventKind.OrderCompleted, at: interval.Now, subject: structure.Id);
        return new CampBundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }
}
