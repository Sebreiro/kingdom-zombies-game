using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>
/// Holds the single camp structure record, the shared order slot and the site rules the other camp code shares. The
/// order lifecycle lives in <see cref="CampSiteOrders"/>, the restore checks in <see cref="CampSiteValidation"/>, and
/// the capture, restore and public site rows in <see cref="CampSiteRecords"/>.
/// </summary>
internal static class RunCampSites
{
    internal const int HighestTier = 3;

    /// <summary>The structure and Defense ID of the main building.</summary>
    internal const string MainId = "main";

    internal static CampSitesState Initial()
    {
        return new CampSitesState(structures: []);
    }

    /// <summary>
    /// Seeds every DT-09 wall and tower and every building site of buildings.json as an unbuilt structure record with
    /// no Defense row.
    /// </summary>
    internal static CampSitesState Authored(SiteMap map, BuildingSettings buildings)
    {
        ArgumentNullException.ThrowIfNull(argument: map);
        ArgumentNullException.ThrowIfNull(argument: buildings);
        return new CampSitesState(structures: [.. map.Walls.Select(selector: site => (site, kind: SiteKind.Wall))
                .Concat(second: map.Towers.Select(selector: site => (site, kind: SiteKind.Tower)))
                .Concat(second: CampBuildingSites.Seeds(buildings: buildings))
                .OrderBy(keySelector: row => row.site.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new CampStructure(id: row.site.Id, kind: row.kind,
                        side: SideOf(side: row.site.Side), x: row.site.XSubunits, completedTier: 0,
                        lastCompletedTier: 0, order: null))]);
    }

    /// <summary>
    /// Seeds the starting main building once: the Main structure at the main-building point with the initial
    /// completed tier and no order, and its completed, living, non-wall Defense row at that tier's full health. The
    /// main building is never a wall, so the refuge borders stay unchanged.
    /// </summary>
    internal static (CampSitesState state, RunWorld world) SeedMain(CampSitesState state, RunWorld world,
            RunDefinitions definitions)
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
        var main = new CampStructure(id: MainId, kind: SiteKind.Main, side: SiteSide.Center, x: world.MainBuilding.X,
                completedTier: tier, lastCompletedTier: tier, order: null);
        var body = new WorldDefense(id: MainId, contact: world.MainBuilding, completed: true, living: true,
                isWall: false, health: health, maximum: health);
        return (WithStructure(state: state, structure: main), world.WithDefenses(defenses: world.Defenses.Add(
                item: body)));
    }

    /// <summary>Maps an authored DT-09 side onto the camp site side of the same name.</summary>
    internal static SiteSide SideOf(MapSide side)
    {
        return side switch
        {
            MapSide.Left => SiteSide.Left,
            MapSide.Right => SiteSide.Right,
            _ => throw new InvalidDataException(message: "RUN_CAMP_SIDE"),
        };
    }

    /// <summary>
    /// Maps a camp site kind onto its structure kind: main, wall and tower of DT-10 and the three building kinds of
    /// buildings.json. A clearing has none.
    /// </summary>
    internal static StructureKind? KindOf(SiteKind kind)
    {
        return kind switch
        {
            SiteKind.Main => StructureKind.Main,
            SiteKind.Wall => StructureKind.Wall,
            SiteKind.Tower => StructureKind.Tower,
            SiteKind.Barracks => StructureKind.Barracks,
            SiteKind.Sawmill => StructureKind.Sawmill,
            SiteKind.Workshop => StructureKind.Workshop,
            _ => null,
        };
    }

    /// <summary>
    /// Reads the configured tier of a structure kind: a level of buildings.json for a building kind, else the DT-10
    /// tier. A clearing, or a tier outside 1 to the last level of the kind, is invalid.
    /// </summary>
    internal static StructureTier TierOf(RunDefinitions definitions, SiteKind kind, int tier)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        if (KindOf(kind: kind) is not { } structure || tier < 1
                || tier > CampBuildingSites.HighestTier(definitions: definitions, kind: kind))
        {
            throw new InvalidDataException(message: "RUN_CAMP_TIER");
        }

        return CampBuildingSites.Tier(buildings: definitions.Camp.Buildings, kind: structure, tier: tier)
                ?? definitions.Camp.Structures.Tier(kind: structure, tier: tier);
    }

    /// <summary>
    /// Finds the site with the ordinal ID, or null: a building site of buildings.json first, then a DT-09 wall or
    /// tower site.
    /// </summary>
    internal static StructureSite? SiteOf(RunDefinitions definitions, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        if (CampBuildingSites.Site(buildings: definitions.Camp.Buildings, id: id) is { } building)
        {
            return building;
        }

        SiteMap map = definitions.Camp.Sites;
        return map.Walls.Concat(second: map.Towers).FirstOrDefault(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: id));
    }

    /// <summary>Finds the structure record with the ordinal ID, or null.</summary>
    internal static CampStructure? Find(CampSitesState state, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        return state.Structures.FirstOrDefault(predicate: structure =>
                StringComparer.Ordinal.Equals(x: structure.Id, y: id));
    }

    /// <summary>Finds the world Defense row that carries the structure's health, or null.</summary>
    internal static WorldDefense? DefenseOf(RunWorld world, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        foreach (WorldDefense defense in world.Defenses)
        {
            if (StringComparer.Ordinal.Equals(x: defense.Id, y: id))
            {
                return defense;
            }
        }

        return null;
    }

    /// <summary>Replaces the structure with the same ID, keeping the records in ordinal ID order.</summary>
    internal static CampSitesState WithStructure(CampSitesState state, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: structure);
        return new CampSitesState(structures: [.. state.Structures
                .Where(predicate: item => !StringComparer.Ordinal.Equals(x: item.Id, y: structure.Id))
                .Append(element: structure).OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Gets the interaction radius in subunits: the DT-09 site radius for walls and towers, the site radius of
    /// buildings.json for a building, and the shared 4 u stash range for the main building (DT-10 work anchor); an
    /// unauthored site uses the local range.
    /// </summary>
    internal static long ReachSubunits(RunDefinitions definitions, RunWorld world, CampStructure structure)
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
    internal static bool InReach(RunWorld world, RunDefinitions definitions, RunSurvivor survivor,
            CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: structure);
        return Within(world: world, contact: world.ActorContact(survivor: survivor), x: structure.X,
                reach: ReachSubunits(definitions: definitions, world: world, structure: structure));
    }

    /// <summary>
    /// Checks the completed-main prerequisite of a structure tier (DT-10 unlockTier completed-main-only): only the
    /// completed Main record counts, never a pending order, so payment alone unlocks nothing. A tier above the last
    /// level of the kind answers HighestTier, so a workshop stops at level 1.
    /// </summary>
    internal static CampActionStatus TierRequirement(RunPublication root, SiteKind kind, int tier)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        if (tier > CampBuildingSites.HighestTier(definitions: root.Definitions, kind: kind))
        {
            return CampActionStatus.HighestTier;
        }

        if (tier < 1 || kind == SiteKind.Clearing)
        {
            return CampActionStatus.NotEligible;
        }

        int required = TierOf(definitions: root.Definitions, kind: kind, tier: tier).RequiredCompletedMainTier;
        return RunCampPeople.CompletedMainTier(root: root) < required ? CampActionStatus.TierRequired
                : CampActionStatus.Accepted;
    }

    /// <summary>
    /// Checks the DT-09 unlock pair of a wall or tower site: its clearing must be cleared, then every required portal
    /// destroyed. The main building and unauthored sites are always accessible. A building site has no clearing and
    /// no portal, so it is always accessible too.
    /// </summary>
    internal static CampActionStatus Access(RunPublication root, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: structure);
        if (structure.Kind == SiteKind.Main || SiteOf(definitions: root.Definitions, id: structure.Id) is not { } site)
        {
            return CampActionStatus.Accepted;
        }

        CampTerritoryState territory = root.Camp.Territory;
        if (site.ClearingId is { } clearing && !territory.Clearings.Any(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: clearing) && item.Cleared))
        {
            return CampActionStatus.TreesBlock;
        }

        return site.RequiredDestroyedPortals.All(predicate: portal => territory.Portals.Any(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: portal) && !item.Active))
                ? CampActionStatus.Accepted : CampActionStatus.PortalBlocks;
    }

    /// <summary>
    /// Lists the workers counted for one target: activity records of the kind on the target with no interruption,
    /// from living, non-hostile, unleased survivors with the worker job (DT-07 <c>work.workerRole</c>) and a usable
    /// hammer (<see cref="RoleEssentials.Equipped"/>), whose contact lies within reach of the ground point at x and
    /// who are not threatened, in ordinal ID order and at most the configured maximum workers.
    /// </summary>
    internal static ImmutableArray<string> Contributors(CampBundle candidate, RunDefinitions definitions,
            string targetId, CampActivityKind kind, long x, long reachSubunits)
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
                .OfType<RunSurvivor>()
                .Where(predicate: survivor => survivor.Health > 0 && !survivor.Hostile
                        && StringComparer.Ordinal.Equals(x: survivor.Role, y: definitions.Camp.Jobs.Work.WorkerRole)
                        && !population.Leased(survivorId: survivor.Id)
                        && RoleEssentials.Equipped(inventory: candidate.Inventory, definitions: definitions,
                                survivor: survivor)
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
    internal static decimal WorkMilliseconds(CampBundle candidate, CampInterval interval, long x)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        bool interior = RunCampSafety.Interior(world: candidate.World, x: x);
        return RunCampClock.Segments(state: candidate.Camp.Clock, interval: interval)
                .Where(predicate: segment => interior || !segment.Night)
                .Sum(selector: segment => (decimal)(segment.To - segment.From));
    }

    internal static CampSitesState Reconcile(CampSitesState state, RunPopulation population, RunInventory inventory,
            RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state;
    }

    /// <summary>Applies the inclusive Euclidean reach rule of <c>RunWorld.Reachable</c> in checked math.</summary>
    private static bool Within(RunWorld world, WorldPoint contact, long x, long reach)
    {
        long dx = checked(contact.X - x);
        long dy = checked(contact.Y - (world.Origin.Y + world.GroundContactSubunits));
        return checked((dx * dx) + (dy * dy)) <= checked(reach * reach);
    }
}
