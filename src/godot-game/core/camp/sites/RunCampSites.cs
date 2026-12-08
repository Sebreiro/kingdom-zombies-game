using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>Holds the single camp structure record, the shared order slot and the public site rows.</summary>
internal static class RunCampSites
{
    internal const int HighestTier = 3;

    /// <summary>The structure and Defense ID of the main building.</summary>
    internal const string MainId = "main";

    internal static State Initial()
    {
        return new State(structures: []);
    }

    /// <summary>Seeds every DT-09 wall and tower as an unbuilt structure record with no Defense row.</summary>
    internal static State Authored(RunCampDefinitions.SiteMap map)
    {
        ArgumentNullException.ThrowIfNull(argument: map);
        return new State(structures: [.. map.Walls.Select(selector: site => (site, kind: SiteKind.Wall))
                .Concat(second: map.Towers.Select(selector: site => (site, kind: SiteKind.Tower)))
                .OrderBy(keySelector: row => row.site.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new Structure(id: row.site.Id, kind: row.kind,
                        side: SideOf(side: row.site.Side), x: row.site.XSubunits, completedTier: 0,
                        lastCompletedTier: 0, order: null))]);
    }

    /// <summary>
    /// Seeds the starting main building once: the Main structure at the main-building point with the initial
    /// completed tier and no order, and its completed, living, non-wall Defense row at that tier's full health. The
    /// main building is never a wall, so the refuge borders stay unchanged.
    /// </summary>
    internal static (State state, RunWorld world) SeedMain(State state, RunWorld world, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        if (state.Structures.Any(predicate: structure => structure.Kind == SiteKind.Main)
                || world.OccupiesId(id: MainId))
        {
            throw new InvalidDataException(message: "RUN_CAMP_MAIN");
        }

        int tier = definitions.Camp.Opening.InitialMainTier;
        decimal health = TierOf(definitions: definitions, kind: SiteKind.Main, tier: tier).MaximumHealth;
        var main = new Structure(id: MainId, kind: SiteKind.Main, side: Side.Center, x: world.MainBuilding.X,
                completedTier: tier, lastCompletedTier: tier, order: null);
        var body = new RunWorld.Defense(id: MainId, contact: world.MainBuilding, completed: true, living: true,
                isWall: false, health: health, maximum: health);
        return (WithStructure(state: state, structure: main), world.WithDefenses(defenses: world.Defenses.Add(
                item: body)));
    }

    /// <summary>Maps an authored DT-09 side onto the camp site side of the same name.</summary>
    internal static Side SideOf(RunCampDefinitions.Side side)
    {
        return side switch
        {
            RunCampDefinitions.Side.Left => Side.Left,
            RunCampDefinitions.Side.Right => Side.Right,
            _ => throw new InvalidDataException(message: "RUN_CAMP_SIDE"),
        };
    }

    /// <summary>Maps a camp site kind onto its DT-10 structure kind; a clearing has none.</summary>
    internal static RunCampDefinitions.StructureKind? KindOf(SiteKind kind)
    {
        return kind switch
        {
            SiteKind.Main => RunCampDefinitions.StructureKind.Main,
            SiteKind.Wall => RunCampDefinitions.StructureKind.Wall,
            SiteKind.Tower => RunCampDefinitions.StructureKind.Tower,
            _ => null,
        };
    }

    /// <summary>Reads the configured DT-10 tier of a structure kind; a clearing or unknown tier is invalid.</summary>
    internal static RunCampDefinitions.StructureTier TierOf(RunDefinitions definitions, SiteKind kind, int tier)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        if (KindOf(kind: kind) is not { } structure || tier is < 1 or > HighestTier)
        {
            throw new InvalidDataException(message: "RUN_CAMP_TIER");
        }

        return definitions.Camp.Structures.Tier(kind: structure, tier: tier);
    }

    /// <summary>Finds the DT-09 wall or tower site with the ordinal ID, or null.</summary>
    internal static RunCampDefinitions.Site? SiteOf(RunDefinitions definitions, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        RunCampDefinitions.SiteMap map = definitions.Camp.Sites;
        return map.Walls.Concat(second: map.Towers).FirstOrDefault(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: id));
    }

    /// <summary>Finds the structure record with the ordinal ID, or null.</summary>
    internal static Structure? Find(State state, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        return state.Structures.FirstOrDefault(predicate: structure =>
                StringComparer.Ordinal.Equals(x: structure.Id, y: id));
    }

    /// <summary>Finds the world Defense row that carries the structure's health, or null.</summary>
    internal static RunWorld.Defense? DefenseOf(RunWorld world, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        foreach (RunWorld.Defense defense in world.Defenses)
        {
            if (StringComparer.Ordinal.Equals(x: defense.Id, y: id))
            {
                return defense;
            }
        }

        return null;
    }

    /// <summary>Replaces the structure with the same ID, keeping the records in ordinal ID order.</summary>
    internal static State WithStructure(State state, Structure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: structure);
        return new State(structures: [.. state.Structures
                .Where(predicate: item => !StringComparer.Ordinal.Equals(x: item.Id, y: structure.Id))
                .Append(element: structure).OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Gets the interaction radius in subunits: the DT-09 site radius for walls and towers, and the shared 4 u
    /// stash range for the main building (DT-10 work anchor); an unauthored wall or tower uses the local range.
    /// </summary>
    internal static long ReachSubunits(RunDefinitions definitions, RunWorld world, Structure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: structure);
        if (structure.Kind == SiteKind.Main)
        {
            return checked(world.Settings.StashUnits * RunWorld.SubunitsPerUnit);
        }

        return SiteOf(definitions: definitions, id: structure.Id)?.InteractionRadiusSubunits
                ?? checked(world.Settings.LocalUnits * RunWorld.SubunitsPerUnit);
    }

    /// <summary>Is true when the survivor's contact lies within the structure's reach of its ground point.</summary>
    internal static bool InReach(RunWorld world, RunDefinitions definitions, RunPopulation.Survivor survivor,
            Structure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: structure);
        return Within(world: world, contact: world.ActorContact(survivor: survivor), x: structure.X,
                reach: ReachSubunits(definitions: definitions, world: world, structure: structure));
    }

    /// <summary>
    /// Checks the completed-main prerequisite of a structure tier (DT-10 unlockTier completed-main-only): only the
    /// completed Main record counts, never a pending order, so payment alone unlocks nothing.
    /// </summary>
    internal static RunCamp.Status TierRequirement(FoundationSession.RunPublication root, SiteKind kind, int tier)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        if (tier > HighestTier)
        {
            return RunCamp.Status.HighestTier;
        }

        if (tier < 1 || kind == SiteKind.Clearing)
        {
            return RunCamp.Status.NotEligible;
        }

        int required = TierOf(definitions: root.Definitions, kind: kind, tier: tier).RequiredCompletedMainTier;
        return RunCampPeople.CompletedMainTier(root: root) < required ? RunCamp.Status.TierRequired
                : RunCamp.Status.Accepted;
    }

    /// <summary>
    /// Checks the DT-09 unlock pair of a wall or tower site: its clearing must be cleared, then every required portal
    /// destroyed. The main building and unauthored sites are always accessible.
    /// </summary>
    internal static RunCamp.Status Access(FoundationSession.RunPublication root, Structure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: structure);
        if (structure.Kind == SiteKind.Main || SiteOf(definitions: root.Definitions, id: structure.Id) is not { } site)
        {
            return RunCamp.Status.Accepted;
        }

        RunCampTerritory.State territory = root.Camp.Territory;
        if (site.ClearingId is { } clearing && !territory.Clearings.Any(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: clearing) && item.Cleared))
        {
            return RunCamp.Status.TreesBlock;
        }

        return site.RequiredDestroyedPortals.All(predicate: portal => territory.Portals.Any(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: portal) && !item.Active))
                ? RunCamp.Status.Accepted : RunCamp.Status.PortalBlocks;
    }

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
    internal static (RunWorld world, State state) StartFrame(RunWorld world, State state, Structure structure,
            RunDefinitions definitions, OrderKind kind, int tier, int paid, decimal workTotal, long now)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: structure);
        if (kind is not (OrderKind.Construction or OrderKind.Rebuild))
        {
            throw new InvalidDataException(message: "RUN_CAMP_ORDER");
        }

        var frame = new RunWorld.Defense(id: structure.Id,
                contact: new RunWorld.Point(x: structure.X, y: world.Origin.Y + world.GroundContactSubunits),
                completed: false, living: true, isWall: structure.Kind == SiteKind.Wall,
                health: FrameHealth(definitions: definitions, kind: structure.Kind, tier: tier),
                maximum: TierOf(definitions: definitions, kind: structure.Kind, tier: tier).MaximumHealth);
        RunWorld framed = world.WithDefenses(defenses: [.. world.Defenses.Where(predicate: defense =>
                !StringComparer.Ordinal.Equals(x: defense.Id, y: structure.Id)).Append(element: frame)]);
        var order = new Order(kind: kind, targetTier: tier, paid: paid, workTotal: workTotal, workDone: 0,
                contributors: [], acceptedAt: now);
        return (framed, WithStructure(state: state, structure: structure.WithOrder(order: order)));
    }

    /// <summary>
    /// Lists the workers counted for one target: activity records of the kind on the target with no interruption,
    /// from living, non-hostile, unleased survivors in the initial role whose contact lies within reach of the ground
    /// point at x and who are not threatened, in ordinal ID order and at most the configured maximum workers.
    /// </summary>
    internal static ImmutableArray<string> Contributors(RunCamp.Bundle candidate, RunDefinitions definitions,
            string targetId, RunCampPeople.ActivityKind kind, long x, long reachSubunits)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        RunWorld world = candidate.World;
        RunPopulation population = candidate.Population;
        return [.. candidate.Camp.People.Activities
                .Where(predicate: activity => activity.Kind == kind && activity.Reason is null
                        && StringComparer.Ordinal.Equals(x: activity.TargetId, y: targetId))
                .Select(selector: activity => population.Survivors.FirstOrDefault(predicate: survivor =>
                        StringComparer.Ordinal.Equals(x: survivor.Id, y: activity.SurvivorId)))
                .OfType<RunPopulation.Survivor>()
                .Where(predicate: survivor => survivor.Health > 0 && !survivor.Hostile
                        && StringComparer.Ordinal.Equals(x: survivor.Role, y: definitions.InitialRole)
                        && !population.Leased(survivorId: survivor.Id)
                        && Within(world: world, contact: world.ActorContact(survivor: survivor), x: x,
                                reach: reachSubunits)
                        && !RunCampSafety.Threatened(world: world, survivor: survivor))
                .Select(selector: survivor => survivor.Id).Order(comparer: StringComparer.Ordinal)
                .Take(count: definitions.Camp.Jobs.Work.MaximumWorkers)];
    }

    /// <summary>
    /// Gets the working milliseconds of the step at x: the summed clock segments, where night segments count only
    /// inside the live camp borders, so exterior work stops at the nightfall instant (AC-22).
    /// </summary>
    internal static decimal WorkMilliseconds(RunCamp.Bundle candidate, RunCamp.Interval interval, long x)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        bool interior = RunCampSafety.Interior(world: candidate.World, x: x);
        return RunCampClock.Segments(state: candidate.Camp.Clock, interval: interval)
                .Where(predicate: segment => interior || !segment.Night)
                .Sum(selector: segment => (decimal)(segment.To - segment.From));
    }

    /// <summary>
    /// Runs the order lifecycle of the sites slot over every structure in ordinal ID order: a dead Defense row ends
    /// the order first (destruction wins over completion in the same step), then working records accrue
    /// worker-seconds and an order that reaches its work total completes once at full destination health, and paid
    /// repairs restore health until they close at full health.
    /// </summary>
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        RunCamp.Bundle result = candidate;
        foreach (string id in candidate.Camp.Sites.Structures.Select(selector: structure => structure.Id)
                .Order(comparer: StringComparer.Ordinal))
        {
            result = Destroy(candidate: result, interval: interval, id: id);
            result = Accrue(candidate: result, interval: interval, id: id);
            result = AccrueRepair(candidate: result, interval: interval, id: id);
        }

        return result;
    }

    internal static State Reconcile(State state, RunPopulation population, RunInventory inventory, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state;
    }

    internal static Data Capture(State state)
    {
        return new Data
        {
            Structures = [.. state.Structures.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new StructureData
                    {
                        Id = item.Id, Kind = item.Kind, Side = item.Side, X = item.X,
                        CompletedTier = item.CompletedTier, LastCompletedTier = item.LastCompletedTier,
                        Order = item.Order is { } order ? CaptureOrder(order: order) : null,
                    })],
        };
    }

    internal static State Restore(Data data)
    {
        return new State(structures: [.. data.Structures.Select(selector: row => new Structure(id: row.Id,
                kind: row.Kind, side: row.Side, x: row.X, completedTier: row.CompletedTier,
                lastCompletedTier: row.LastCompletedTier,
                order: row.Order is { } order ? RestoreOrder(data: order) : null))]);
    }

    internal static void Validate(FoundationSession.RunPublication root, State state)
    {
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (Structure structure in state.Structures)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: structure.Id) && ids.Add(item: structure.Id)
                    && Enum.IsDefined(value: structure.Kind) && structure.Kind != SiteKind.Clearing
                    && Enum.IsDefined(value: structure.Side) && RunCamp.ValidX(x: structure.X)
                    && structure.CompletedTier >= 0 && structure.CompletedTier <= structure.LastCompletedTier
                    && structure.LastCompletedTier <= HighestTier, problem: "STRUCTURE");
            if (structure.Order is { } order)
            {
                ValidOrder(root: root, order: order);
                RunCamp.Require(valid: ValidKind(structure: structure, order: order), problem: "ORDER_KIND");
            }

            RunCamp.Require(valid: !RunCampResources.AuthoredMap(camp: root.Camp)
                    || Sited(definitions: root.Definitions, structure: structure), problem: "STRUCTURE_SITE");
            RunCamp.Require(valid: DefenseOf(world: root.World, id: structure.Id) is not { } defense
                    || defense.IsWall == (structure.Kind == SiteKind.Wall), problem: "STRUCTURE_DEFENSE");
            RunCamp.Require(valid: !RunCampResources.AuthoredMap(camp: root.Camp) || Bodied(structure: structure,
                    defense: DefenseOf(world: root.World, id: structure.Id)), problem: "STRUCTURE_STATE");
        }
    }

    internal static void ValidOrder(FoundationSession.RunPublication root, Order order)
    {
        RunCamp.Require(valid: order.Contributors.Length <= MaximumContributors, problem: "ORDER_CONTRIBUTORS");
        RunCamp.Require(valid: Enum.IsDefined(value: order.Kind) && order.TargetTier is >= 1 and <= HighestTier
                && order.Paid >= 0 && (order.WorkTotal is null || order.WorkTotal > 0) && order.WorkDone >= 0
                && (order.WorkTotal is not { } total || order.WorkDone <= total)
                && order.AcceptedAt >= 0 && order.AcceptedAt <= root.ElapsedMilliseconds
                && order.Contributors.Zip(second: order.Contributors.Skip(count: 1)).All(predicate: pair =>
                        StringComparer.Ordinal.Compare(x: pair.First, y: pair.Second) < 0)
                && order.Contributors.All(predicate: id => root.Population.Survivors.Any(predicate: survivor =>
                        !survivor.Hostile && StringComparer.Ordinal.Equals(x: survivor.Id, y: id))),
                problem: "ORDER");
    }

    internal static OrderData CaptureOrder(Order order)
    {
        return new OrderData
        {
            Kind = order.Kind,
            TargetTier = order.TargetTier,
            Paid = order.Paid,
            WorkTotal = order.WorkTotal,
            WorkDone = order.WorkDone,
            Contributors = [.. order.Contributors],
            AcceptedAt = order.AcceptedAt,
        };
    }

    internal static Order RestoreOrder(OrderData data)
    {
        return new Order(kind: data.Kind, targetTier: data.TargetTier, paid: data.Paid, workTotal: data.WorkTotal,
                workDone: data.WorkDone, contributors: [.. data.Contributors], acceptedAt: data.AcceptedAt);
    }

    /// <summary>
    /// Builds the public structure rows in ordinal ID order; a destroyed row reports its last completed tier (the tier
    /// a rebuild restores and the tier of the ruin art) and every other row its completed tier.
    /// </summary>
    internal static ImmutableArray<Row> Rows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Sites.Structures.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: structure =>
                {
                    RunWorld.Defense? defense = root.World.Defenses.Cast<RunWorld.Defense?>().FirstOrDefault(
                            predicate: item => StringComparer.Ordinal.Equals(x: item?.Id, y: structure.Id));
                    SiteState state = defense switch
                    {
                        null => SiteState.Unbuilt,
                        { Living: false } => SiteState.Destroyed,
                        { Completed: true } => SiteState.Completed,
                        _ => SiteState.Frame,
                    };
                    int tier = state == SiteState.Destroyed ? structure.LastCompletedTier : structure.CompletedTier;
                    return OrderRow(id: structure.Id, kind: structure.Kind, side: structure.Side, x: structure.X,
                            tier: tier, state: state, health: defense?.Health,
                            order: structure.Order, maximum: defense?.Maximum);
                })];
    }

    /// <summary>Builds one public site row; Workers counts the order's latest contributors.</summary>
    internal static Row OrderRow(string id, SiteKind kind, Side side, long x, int tier, SiteState state,
            decimal? health, Order? order, decimal? maximum = null)
    {
        return new Row(id: id, kind: kind, side: side, x: x, tier: tier, state: state, health: health, maximum: maximum,
                order: order?.Kind, orderTier: order?.TargetTier, workDone: order?.WorkDone,
                workTotal: order?.WorkTotal, workers: order?.Contributors.Length ?? 0, waiting: null);
    }

    /// <summary>
    /// The configuration-independent restore ceiling of an order's Contributors: the DT-07 <c>maximumWorkers</c>
    /// loader range maximum (jobs.json and structures.json, 1 to 100). Restore checks it before any distinctness work
    /// and never compares against the configured cap; the next Step's contributor rewrite and the claim rule trim to
    /// the current cap (AC-44, 07-32 planning decision 2).
    /// </summary>
    private const int MaximumContributors = 100;

    /// <summary>
    /// Is true when a structure on the authored map is the main building or names a DT-09 wall or tower site,
    /// compared ordinally, so a case, normalization, full-width or appended-character spelling of a site ID, or an
    /// unknown site ID, never matches (E160, E163).
    /// </summary>
    private static bool Sited(RunDefinitions definitions, Structure structure)
    {
        return StringComparer.Ordinal.Equals(x: structure.Id, y: MainId)
                || SiteOf(definitions: definitions, id: structure.Id) is not null;
    }

    /// <summary>
    /// Is true when a structure record agrees with its Defense row (07-29 1B-IN-01), so a restored paid order is
    /// always one the tick advances or ends: a Construction or Rebuild needs a frame row, an Upgrade or a Repair a
    /// completed row with a maximum health, and a completed tier is never drawn by a living frame. A dead row is
    /// always legal: the next Step ends its order once (<see cref="Destroy"/>). A record without a row and without
    /// an order stays legal for the seeded witnesses that replace the world's rows.
    /// </summary>
    private static bool Bodied(Structure structure, RunWorld.Defense? defense)
    {
        bool order = defense is { Living: false } || structure.Order switch
        {
            null => true,
            { Kind: OrderKind.Construction or OrderKind.Rebuild } => defense is { Completed: false },
            _ => defense is { Completed: true, Maximum: not null },
        };
        return order && !(structure.CompletedTier >= 1 && defense is { Living: true, Completed: false });
    }

    /// <summary>
    /// Applies the kind rules of the one order type (B-16): construction starts tier 1 from nothing, an upgrade
    /// targets the next tier of a completed structure, a rebuild restores the last completed tier, a repair has no
    /// fixed work, clearing orders never sit on a structure and the main building holds only upgrades or repairs. An
    /// upgrade may omit its work total, as the seeded fireside witnesses do; the tick never advances such an order.
    /// </summary>
    private static bool ValidKind(Structure structure, Order order)
    {
        if (structure.Kind == SiteKind.Main && order.Kind is not (OrderKind.Upgrade or OrderKind.Repair))
        {
            return false;
        }

        return order.Kind switch
        {
            OrderKind.Construction => order.TargetTier == 1 && structure.CompletedTier == 0
                    && structure.LastCompletedTier == 0 && order.WorkTotal is not null,
            OrderKind.Upgrade => structure.CompletedTier >= 1 && order.TargetTier == structure.CompletedTier + 1,
            OrderKind.Rebuild => structure.CompletedTier == 0 && structure.LastCompletedTier >= 1
                    && order.TargetTier == structure.LastCompletedTier && order.WorkTotal is not null,
            OrderKind.Repair => structure.CompletedTier >= 1 && order.WorkTotal is null,
            _ => false,
        };
    }

    /// <summary>Applies the inclusive Euclidean reach rule of <c>RunWorld.Reachable</c> in checked math.</summary>
    private static bool Within(RunWorld world, RunWorld.Point contact, long x, long reach)
    {
        long dx = checked(contact.X - x);
        long dy = checked(contact.Y - (world.Origin.Y + world.GroundContactSubunits));
        return checked((dx * dx) + (dy * dy)) <= checked(reach * reach);
    }

    /// <summary>
    /// Ends the order of a structure whose Defense row died, once and without refund; the completed tier drops to
    /// 0 and the last completed tier stays. A dead frame that never completed loses its row, so the site is unbuilt
    /// again; any other dead row stays as Destroyed.
    /// </summary>
    private static RunCamp.Bundle Destroy(RunCamp.Bundle candidate, RunCamp.Interval interval, string id)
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

        var ended = new Structure(id: id, kind: structure.Kind, side: structure.Side, x: structure.X,
                completedTier: 0, lastCompletedTier: structure.LastCompletedTier, order: null);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites, structure: ended));
        if (structure.Order is not null)
        {
            camp = camp.WithEvent(kind: RunCamp.EventKind.OrderEnded, at: interval.Now, subject: id);
        }

        RunWorld world = !lost ? candidate.World : candidate.World.WithDefenses(defenses: [.. candidate.World.Defenses
                .Where(predicate: row => !StringComparer.Ordinal.Equals(x: row.Id, y: id))]);
        return new RunCamp.Bundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    /// <summary>
    /// Accrues a living structure's Construction, Upgrade or Rebuild order from its counted workers, capped at the
    /// work total, and completes it when the total is reached (an upgrade only on a completed structure).
    /// </summary>
    private static RunCamp.Bundle Accrue(RunCamp.Bundle candidate, RunCamp.Interval interval, string id)
    {
        if (Find(state: candidate.Camp.Sites, id: id) is not { Order: { WorkTotal: { } total } order } structure
                || order.Kind is not (OrderKind.Construction or OrderKind.Upgrade or OrderKind.Rebuild)
                || DefenseOf(world: candidate.World, id: id) is not { Living: true } defense)
        {
            return candidate;
        }

        RunDefinitions definitions = interval.Definitions;
        ImmutableArray<string> workers = Contributors(candidate: candidate, definitions: definitions, targetId: id,
                kind: RunCampPeople.ActivityKind.Building, x: structure.X,
                reachSubunits: ReachSubunits(definitions: definitions, world: candidate.World, structure: structure));
        decimal done = Math.Min(val1: total, val2: order.WorkDone
                + (workers.Length * WorkMilliseconds(candidate: candidate, interval: interval, x: structure.X)
                        / 1000));
        if (done == total && (order.Kind != OrderKind.Upgrade || defense.Completed))
        {
            return Complete(candidate: candidate, interval: interval, structure: structure, defense: defense);
        }

        if (done == order.WorkDone && workers.SequenceEqual(second: order.Contributors,
                comparer: StringComparer.Ordinal))
        {
            return candidate;
        }

        var next = new Order(kind: order.Kind, targetTier: order.TargetTier, paid: order.Paid, workTotal: total,
                workDone: done, contributors: workers, acceptedAt: order.AcceptedAt);
        return candidate.WithCamp(camp: candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites,
                structure: structure.WithOrder(order: next))));
    }

    /// <summary>
    /// Repairs a living, completed structure under a paid Repair order: the counted Repairing workers restore the
    /// configured health per worker-second of working time up to the Defense maximum, WorkDone counts those
    /// worker-seconds and Contributors the counted workers. Damage already applied in this step is covered by the
    /// same fee, and the order closes once at full health with one OrderCompleted. The tick has no money path.
    /// </summary>
    private static RunCamp.Bundle AccrueRepair(RunCamp.Bundle candidate, RunCamp.Interval interval, string id)
    {
        if (Find(state: candidate.Camp.Sites, id: id) is not { Order: { Kind: OrderKind.Repair } order } structure
                || DefenseOf(world: candidate.World, id: id) is not { Living: true, Completed: true } defense
                || defense.Maximum is not { } maximum)
        {
            return candidate;
        }

        RunDefinitions definitions = interval.Definitions;
        ImmutableArray<string> workers = Contributors(candidate: candidate, definitions: definitions, targetId: id,
                kind: RunCampPeople.ActivityKind.Repairing, x: structure.X,
                reachSubunits: ReachSubunits(definitions: definitions, world: candidate.World, structure: structure));
        decimal seconds = workers.Length * WorkMilliseconds(candidate: candidate, interval: interval, x: structure.X)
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

        var next = new Order(kind: order.Kind, targetTier: order.TargetTier, paid: order.Paid, workTotal: null,
                workDone: order.WorkDone + seconds, contributors: workers, acceptedAt: order.AcceptedAt);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites,
                structure: structure.WithOrder(order: next)));
        RunWorld world = health == defense.Health ? candidate.World : candidate.World.WithDefenses(defenses: [..
                candidate.World.Defenses.Select(selector: row => StringComparer.Ordinal.Equals(x: row.Id, y: id)
                        ? defense with { Health = health } : row)]);
        return new RunCamp.Bundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    /// <summary>
    /// Closes a paid repair at full health: the Defense health becomes its maximum with every other member kept, the
    /// order clears with the completed tiers unchanged and one OrderCompleted is appended; later damage needs a new
    /// purchase.
    /// </summary>
    private static RunCamp.Bundle CloseRepair(RunCamp.Bundle candidate, RunCamp.Interval interval,
            Structure structure, RunWorld.Defense defense)
    {
        decimal maximum = defense.Maximum ?? throw new InvalidDataException(message: "RUN_CAMP_REPAIR");
        RunWorld world = defense.Health == maximum ? candidate.World : candidate.World.WithDefenses(defenses: [..
                candidate.World.Defenses.Select(selector: row => StringComparer.Ordinal.Equals(x: row.Id,
                        y: defense.Id) ? defense with { Health = maximum } : row)]);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites,
                structure: structure.WithOrder(order: null)))
                .WithEvent(kind: RunCamp.EventKind.OrderCompleted, at: interval.Now, subject: structure.Id);
        return new RunCamp.Bundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    /// <summary>
    /// Completes an order once: the Defense becomes completed at the destination tier's full health and maximum, the
    /// structure takes the target tier as its completed and last completed tier, and OrderCompleted is appended.
    /// </summary>
    private static RunCamp.Bundle Complete(RunCamp.Bundle candidate, RunCamp.Interval interval, Structure structure,
            RunWorld.Defense defense)
    {
        Order order = structure.Order ?? throw new InvalidDataException(message: "RUN_CAMP_ORDER");
        decimal maximum = TierOf(definitions: interval.Definitions, kind: structure.Kind, tier: order.TargetTier)
                .MaximumHealth;
        var completed = new RunWorld.Defense(id: defense.Id, contact: defense.Contact, completed: true, living: true,
                isWall: defense.IsWall, health: maximum, maximum: maximum);
        RunWorld world = candidate.World.WithDefenses(defenses: [.. candidate.World.Defenses.Select(selector: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: defense.Id) ? completed : row)]);
        var finished = new Structure(id: structure.Id, kind: structure.Kind, side: structure.Side, x: structure.X,
                completedTier: order.TargetTier, lastCompletedTier: order.TargetTier, order: null);
        RunCamp camp = candidate.Camp.WithSites(sites: WithStructure(state: candidate.Camp.Sites, structure: finished))
                .WithEvent(kind: RunCamp.EventKind.OrderCompleted, at: interval.Now, subject: structure.Id);
        return new RunCamp.Bundle(camp: camp, population: candidate.Population, inventory: candidate.Inventory,
                world: world, combat: candidate.Combat);
    }

    internal enum Side { Left, Right, Center }

    internal enum SiteKind { Main, Wall, Tower, Clearing }

    internal enum SiteState { Unbuilt, Frame, Completed, Destroyed }

    internal enum OrderKind { Construction, Upgrade, Repair, Rebuild, Clearing }

    internal enum Waiting { Worker, Danger, Night, Route }

    /// <summary>
    /// The single paid order of a structure or clearing, with its terms captured at acceptance. Work quantities are
    /// worker-seconds. For Repair, WorkTotal is null, the target is full health (the Defense maximum at each tick)
    /// and WorkDone counts the worker-seconds actually worked; Contributors are the workers counted in the latest tick.
    /// </summary>
    internal sealed record Order
    {
        internal Order(OrderKind kind, int targetTier, int paid, decimal? workTotal, decimal workDone,
                ImmutableArray<string> contributors, long acceptedAt)
        {
            Kind = kind;
            TargetTier = targetTier;
            Paid = paid;
            WorkTotal = workTotal;
            WorkDone = workDone;
            Contributors = contributors;
            AcceptedAt = acceptedAt;
        }

        internal OrderKind Kind { get; }
        internal int TargetTier { get; }
        internal int Paid { get; }
        internal decimal? WorkTotal { get; }
        internal decimal WorkDone { get; }
        internal ImmutableArray<string> Contributors { get; }
        internal long AcceptedAt { get; }
    }

    internal sealed record Structure
    {
        internal Structure(string id, SiteKind kind, Side side, long x, int completedTier, int lastCompletedTier,
                Order? order)
        {
            Id = id;
            Kind = kind;
            Side = side;
            X = x;
            CompletedTier = completedTier;
            LastCompletedTier = lastCompletedTier;
            Order = order;
        }

        internal string Id { get; }
        internal SiteKind Kind { get; }
        internal Side Side { get; }
        internal long X { get; }
        internal int CompletedTier { get; }
        internal int LastCompletedTier { get; }
        internal Order? Order { get; }

        internal Structure WithOrder(Order? order)
        {
            return new Structure(id: Id, kind: Kind, side: Side, x: X, completedTier: CompletedTier,
                    lastCompletedTier: LastCompletedTier, order: order);
        }
    }

    internal sealed record State
    {
        internal State(ImmutableArray<Structure> structures)
        {
            Structures = structures;
        }

        internal ImmutableArray<Structure> Structures { get; }
    }

    internal sealed record Row
    {
        internal Row(string id, SiteKind kind, Side side, long x, int tier, SiteState state, decimal? health,
                decimal? maximum, OrderKind? order, int? orderTier, decimal? workDone, decimal? workTotal, int workers,
                Waiting? waiting)
        {
            Id = id;
            Kind = kind;
            Side = side;
            X = x;
            Tier = tier;
            State = state;
            Health = health;
            Maximum = maximum;
            Order = order;
            OrderTier = orderTier;
            WorkDone = workDone;
            WorkTotal = workTotal;
            Workers = workers;
            Waiting = waiting;
        }

        internal string Id { get; }
        internal SiteKind Kind { get; }
        internal Side Side { get; }
        internal long X { get; }
        internal int Tier { get; }
        internal SiteState State { get; }
        internal decimal? Health { get; }
        internal decimal? Maximum { get; }
        internal OrderKind? Order { get; }
        internal int? OrderTier { get; }
        internal decimal? WorkDone { get; }
        internal decimal? WorkTotal { get; }
        internal int Workers { get; }
        internal Waiting? Waiting { get; }
    }

    internal sealed class Data
    {
        public required StructureData[] Structures { get; init; }
    }

    internal sealed class StructureData
    {
        public required string Id { get; init; }
        public required SiteKind Kind { get; init; }
        public required Side Side { get; init; }
        public required long X { get; init; }
        public required int CompletedTier { get; init; }
        public required int LastCompletedTier { get; init; }
        public required OrderData? Order { get; init; }
    }

    internal sealed class OrderData
    {
        public required OrderKind Kind { get; init; }
        public required int TargetTier { get; init; }
        public required int Paid { get; init; }
        public required decimal? WorkTotal { get; init; }
        public required decimal WorkDone { get; init; }
        public required string[] Contributors { get; init; }
        public required long AcceptedAt { get; init; }
    }
}
