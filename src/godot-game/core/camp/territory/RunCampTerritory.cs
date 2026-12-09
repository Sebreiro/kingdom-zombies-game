using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Territory;

/// <summary>Holds the camp portals and tree clearings that bound safe territory.</summary>
internal static class RunCampTerritory
{
    internal static CampTerritoryState Initial()
    {
        return new CampTerritoryState(portals: [], clearings: []);
    }

    /// <summary>Seeds every DT-09 portal (active unless listed as destroyed) and every uncleared clearing.</summary>
    internal static CampTerritoryState Authored(SiteMap map, IReadOnlyCollection<string> destroyedPortals)
    {
        ArgumentNullException.ThrowIfNull(argument: map);
        ArgumentNullException.ThrowIfNull(argument: destroyedPortals);
        var destroyed = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (string id in destroyedPortals)
        {
            if (!destroyed.Add(item: id) || !map.Portals.Any(predicate: portal =>
                    StringComparer.Ordinal.Equals(x: portal.Id, y: id)))
            {
                throw new InvalidDataException(message: "RUN_CAMP_PORTAL");
            }
        }

        return new CampTerritoryState(
                portals: [.. map.Portals.OrderBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: portal => new TerritoryPortal(id: portal.Id,
                                side: RunCampSites.SideOf(side: portal.Side), x: portal.XSubunits,
                                active: !destroyed.Contains(item: portal.Id)))],
                clearings: [.. map.Clearings.OrderBy(keySelector: clearing => clearing.Id,
                        comparer: StringComparer.Ordinal)
                        .Select(selector: clearing => new TerritoryClearing(id: clearing.Id,
                                side: RunCampSites.SideOf(side: clearing.Side), x: clearing.XSubunits,
                                cleared: false, order: null))]);
    }

    /// <summary>Is true when the territory holds the authored portals; only then do NPCs act on their own.</summary>
    internal static bool Authored(CampTerritoryState state)
    {
        return !state.Portals.IsEmpty;
    }

    /// <summary>
    /// Is true when a survivor route from fromX to toX stays within the travel limit and does not pass the near face
    /// of the first active barrier in its direction (the movement face rule); a zero-length route is passable.
    /// </summary>
    internal static bool Passable(RunWorld world, decimal fromX, decimal toX)
    {
        decimal low = world.Origin.X - RunWorld.TravelLimitSubunits;
        decimal high = world.Origin.X + RunWorld.TravelLimitSubunits;
        if (fromX < low || fromX > high || toX < low || toX > high)
        {
            return false;
        }

        int direction = Math.Sign(value: toX - fromX);
        decimal? face = RunLocomotion.BarrierFace(barriers: world.SurvivorBarriers, contactX: fromX,
                direction: direction);
        return face is not { } stop || (direction > 0 ? toX <= stop : toX >= stop);
    }

    /// <summary>Returns the survivor blocker rect every authored portal shares, in authored orientation.</summary>
    internal static SubunitRect BarrierShape(SiteMap map)
    {
        ArgumentNullException.ThrowIfNull(argument: map);
        if (map.Portals.IsEmpty || map.Portals.Any(predicate: portal => portal.Blocker != map.Portals[0].Blocker))
        {
            throw new InvalidDataException(message: "RUN_CAMP_PORTAL_BLOCKER");
        }

        return map.Portals[0].Blocker;
    }

    /// <summary>
    /// Derives one survivor barrier per active portal, in ordinal ID order, flipping DT-09's downward y onto Core's
    /// upward height axis.
    /// </summary>
    internal static ImmutableArray<RunWorld.SurvivorBarrier> Barriers(CampTerritoryState state, SiteMap map)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        TerritoryPortal[] active = [.. state.Portals.Where(predicate: portal => portal.Active)
                .OrderBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal)];
        if (active.Length == 0)
        {
            return [];
        }

        SubunitRect shape = BarrierShape(map: map);
        return [.. active.Select(selector: portal => new RunWorld.SurvivorBarrier(id: portal.Id,
                minimum: new RunWorld.Point(x: checked(portal.X + shape.X), y: checked(-(shape.Y + shape.Height))),
                maximum: new RunWorld.Point(x: checked(portal.X + shape.X + shape.Width), y: checked(-shape.Y))))];
    }

    /// <summary>Returns the world itself when its barriers match the territory, else a validated copy.</summary>
    internal static RunWorld WithBarriers(RunWorld world, CampTerritoryState state, SiteMap map)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ImmutableArray<RunWorld.SurvivorBarrier> barriers = Barriers(state: state, map: map);
        if (world.SurvivorBarriers.SequenceEqual(second: barriers))
        {
            return world;
        }

        RunWorld derived = world.WithSurvivorBarriers(barriers: barriers);
        derived.Validate();
        return derived;
    }

    /// <summary>Finds the DT-09 clearing with the ordinal ID, or null.</summary>
    internal static MapClearing? Definition(RunDefinitions definitions, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        return definitions.Camp.Sites.Clearings.FirstOrDefault(predicate: clearing =>
                StringComparer.Ordinal.Equals(x: clearing.Id, y: id));
    }

    /// <summary>Finds the territory clearing record with the ordinal ID, or null.</summary>
    internal static TerritoryClearing? Find(CampTerritoryState state, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        return state.Clearings.FirstOrDefault(predicate: clearing =>
                StringComparer.Ordinal.Equals(x: clearing.Id, y: id));
    }

    /// <summary>Replaces the clearing with the same ID, keeping the records in ordinal ID order.</summary>
    internal static CampTerritoryState WithClearing(CampTerritoryState state, TerritoryClearing clearing)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: clearing);
        return new CampTerritoryState(portals: state.Portals, clearings: [.. state.Clearings
                .Where(predicate: item => !StringComparer.Ordinal.Equals(x: item.Id, y: clearing.Id))
                .Append(element: clearing).OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)]);
    }

    /// <summary>Reads the DT-10 price and worker milliseconds of the clearing ordinal (exactly one row).</summary>
    internal static ClearingPrice Terms(RunDefinitions definitions, MapClearing site)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: site);
        return definitions.Camp.Structures.ClearingPrices.Single(predicate: price => price.Ordinal == site.Ordinal);
    }

    /// <summary>
    /// Gets the reach of a clearing in subunits for the buyer and for workers: its DT-09 extent (the span of its
    /// trees), inclusive, because DT-09 gives a clearing no interaction radius.
    /// </summary>
    internal static long ReachSubunits(MapClearing site)
    {
        ArgumentNullException.ThrowIfNull(argument: site);
        return site.ExtentSubunits;
    }

    /// <summary>
    /// Is true when the inclusive Euclidean distance from the survivor's contact to the clearing's ground point is at
    /// most the reach, in checked long arithmetic (the reach rule of <see cref="RunCampSites.InReach"/>).
    /// </summary>
    internal static bool InReach(RunWorld world, TerritoryClearing clearing, long reachSubunits,
            RunPopulation.Survivor survivor)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: clearing);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        RunWorld.Point contact = world.ActorContact(survivor: survivor);
        long dx = checked(contact.X - clearing.X);
        long dy = checked(contact.Y - (world.Origin.Y + world.GroundContactSubunits));
        return checked((dx * dx) + (dy * dy)) <= checked(reachSubunits * reachSubunits);
    }

    /// <summary>
    /// Runs the clearing order lifecycle of the territory slot over every clearing in ordinal ID order: counted
    /// Clearing workers accrue exact worker-seconds against the captured work total, the order's contributors become
    /// the workers counted in this tick, and an order that reaches its total clears the trees once. The slot never
    /// touches population, inventory, world, combat or resources, so clearing mints nothing and plants stay.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        CampBundle result = candidate;
        foreach (string id in candidate.Camp.Territory.Clearings.Select(selector: clearing => clearing.Id)
                .Order(comparer: StringComparer.Ordinal))
        {
            result = Accrue(candidate: result, interval: interval, id: id);
        }

        return result;
    }

    internal static CampTerritoryState Reconcile(CampTerritoryState state, RunPopulation population,
            RunInventory inventory, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state;
    }

    internal static CampTerritoryData Capture(CampTerritoryState state)
    {
        return new CampTerritoryData
        {
            Portals = [.. state.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new TerritoryPortalData
                    {
                        Id = item.Id, Side = item.Side, X = item.X, Active = item.Active,
                    })],
            Clearings = [.. state.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new TerritoryClearingData
                    {
                        Id = item.Id, Side = item.Side, X = item.X, Cleared = item.Cleared,
                        Order = item.Order is { } order ? CampSiteRecords.CaptureOrder(order: order) : null,
                    })],
        };
    }

    internal static CampTerritoryState Restore(CampTerritoryData data)
    {
        return new CampTerritoryState(
                portals: [.. data.Portals.Select(selector: row => new TerritoryPortal(id: row.Id, side: row.Side,
                        x: row.X, active: row.Active))],
                clearings: [.. data.Clearings.Select(selector: row => new TerritoryClearing(id: row.Id, side: row.Side,
                        x: row.X, cleared: row.Cleared,
                        order: row.Order is { } order ? CampSiteRecords.RestoreOrder(data: order) : null))]);
    }

    internal static void Validate(FoundationSession.RunPublication root, CampTerritoryState state)
    {
        var portals = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (TerritoryPortal portal in state.Portals)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: portal.Id) && portals.Add(item: portal.Id)
                    && Enum.IsDefined(value: portal.Side) && RunCamp.ValidX(x: portal.X), problem: "PORTAL");
        }

        var clearings = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (TerritoryClearing clearing in state.Clearings)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: clearing.Id) && clearings.Add(item: clearing.Id)
                    && Enum.IsDefined(value: clearing.Side) && RunCamp.ValidX(x: clearing.X)
                    && !(clearing.Cleared && clearing.Order is not null), problem: "CLEARING");
            if (clearing.Order is { } order)
            {
                CampSiteValidation.ValidOrder(root: root, order: order);
                RunCamp.Require(valid: order is { Kind: SiteOrderKind.Clearing, WorkTotal: not null },
                        problem: "ORDER_KIND");
                RunCamp.Require(valid: Definition(definitions: root.Definitions, id: clearing.Id) is not null,
                        problem: "CLEARING_UNKNOWN");
            }
        }

        RunCamp.Require(valid: root.World.SurvivorBarriers.SequenceEqual(second: Barriers(state: state,
                map: root.Definitions.Camp.Sites)), problem: "PORTAL_BARRIER");
        root.World.Validate();
    }

    internal static ImmutableArray<PortalRow> PortalRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => new PortalRow(id: item.Id, x: item.X, active: item.Active))];
    }

    /// <summary>
    /// Builds the public clearing rows in ordinal ID order: Kind Clearing, State Completed or Unbuilt, the order
    /// fields and counted workers while ordered, and the waiting reason of an ordered clearing nobody works, which
    /// comes from the single site waiting rule <see cref="BuildDuty.Waiting"/> (D-18).
    /// </summary>
    internal static ImmutableArray<CampSiteRow> ClearingRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => ClearingRow(clearing: item, waiting: BuildDuty.Waiting(root: root,
                        row: ClearingRow(clearing: item, waiting: null))))];
    }

    /// <summary>
    /// Builds one public clearing row with the given waiting reason.
    /// </summary>
    private static CampSiteRow ClearingRow(TerritoryClearing clearing, SiteWaiting? waiting)
    {
        return new CampSiteRow(id: clearing.Id, kind: SiteKind.Clearing, side: clearing.Side,
                x: clearing.X, tier: 0,
                state: clearing.Cleared ? SiteState.Completed : SiteState.Unbuilt,
                health: null, maximum: null, order: clearing.Order?.Kind, orderTier: clearing.Order?.TargetTier,
                workDone: clearing.Order?.WorkDone, workTotal: clearing.Order?.WorkTotal,
                workers: clearing.Order?.Contributors.Length ?? 0, waiting: waiting);
    }

    /// <summary>
    /// Accrues one uncleared clearing's Clearing order from its counted workers within the DT-09 extent, capped at
    /// the captured work total; reaching the total sets Cleared, clears the order and appends one OrderCompleted with
    /// the clearing ID. Returns the same bundle when nothing changes.
    /// </summary>
    private static CampBundle Accrue(CampBundle candidate, CampInterval interval, string id)
    {
        TerritoryClearing? clearing = Find(state: candidate.Camp.Territory, id: id);
        if (clearing is not { Cleared: false, Order: { Kind: SiteOrderKind.Clearing } order }
                || order.WorkTotal is not { } total
                || Definition(definitions: interval.Definitions, id: id) is not { } site)
        {
            return candidate;
        }

        ImmutableArray<string> workers = RunCampSites.Contributors(candidate: candidate,
                definitions: interval.Definitions, targetId: id, kind: CampActivityKind.Clearing,
                x: clearing.X, reachSubunits: ReachSubunits(site: site));
        decimal done = Math.Min(val1: total, val2: order.WorkDone + (workers.Length
                * RunCampSites.WorkMilliseconds(candidate: candidate, interval: interval, x: clearing.X) / 1000));
        if (done != total && done == order.WorkDone && workers.SequenceEqual(second: order.Contributors,
                comparer: StringComparer.Ordinal))
        {
            return candidate;
        }

        RunCamp camp = candidate.Camp;
        TerritoryClearing next = clearing.WithOrder(order: new SiteOrder(kind: order.Kind,
                targetTier: order.TargetTier, paid: order.Paid, workTotal: total, workDone: done,
                contributors: workers, acceptedAt: order.AcceptedAt));
        if (done == total)
        {
            next = new TerritoryClearing(id: clearing.Id, side: clearing.Side, x: clearing.X, cleared: true,
                    order: null);
            camp = camp.WithEvent(kind: CampEventKind.OrderCompleted, at: interval.Now, subject: id);
        }

        return candidate.WithCamp(camp: camp.WithTerritory(territory: WithClearing(state: camp.Territory,
                clearing: next)));
    }
}
