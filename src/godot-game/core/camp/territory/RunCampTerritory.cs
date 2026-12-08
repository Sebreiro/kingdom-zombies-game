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
    internal static State Initial()
    {
        return new State(portals: [], clearings: []);
    }

    /// <summary>Seeds every DT-09 portal (active unless listed as destroyed) and every uncleared clearing.</summary>
    internal static State Authored(RunCampDefinitions.SiteMap map, IReadOnlyCollection<string> destroyedPortals)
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

        return new State(
                portals: [.. map.Portals.OrderBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: portal => new Portal(id: portal.Id,
                                side: RunCampSites.SideOf(side: portal.Side), x: portal.XSubunits,
                                active: !destroyed.Contains(item: portal.Id)))],
                clearings: [.. map.Clearings.OrderBy(keySelector: clearing => clearing.Id,
                        comparer: StringComparer.Ordinal)
                        .Select(selector: clearing => new Clearing(id: clearing.Id,
                                side: RunCampSites.SideOf(side: clearing.Side), x: clearing.XSubunits,
                                cleared: false, order: null))]);
    }

    /// <summary>Is true when the territory holds the authored portals; only then do NPCs act on their own.</summary>
    internal static bool Authored(State state)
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
    internal static RunCampDefinitions.SubunitRect BarrierShape(RunCampDefinitions.SiteMap map)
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
    internal static ImmutableArray<RunWorld.SurvivorBarrier> Barriers(State state, RunCampDefinitions.SiteMap map)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        Portal[] active = [.. state.Portals.Where(predicate: portal => portal.Active)
                .OrderBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal)];
        if (active.Length == 0)
        {
            return [];
        }

        RunCampDefinitions.SubunitRect shape = BarrierShape(map: map);
        return [.. active.Select(selector: portal => new RunWorld.SurvivorBarrier(id: portal.Id,
                minimum: new RunWorld.Point(x: checked(portal.X + shape.X), y: checked(-(shape.Y + shape.Height))),
                maximum: new RunWorld.Point(x: checked(portal.X + shape.X + shape.Width), y: checked(-shape.Y))))];
    }

    /// <summary>Returns the world itself when its barriers match the territory, else a validated copy.</summary>
    internal static RunWorld WithBarriers(RunWorld world, State state, RunCampDefinitions.SiteMap map)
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
    internal static RunCampDefinitions.Clearing? Definition(RunDefinitions definitions, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        return definitions.Camp.Sites.Clearings.FirstOrDefault(predicate: clearing =>
                StringComparer.Ordinal.Equals(x: clearing.Id, y: id));
    }

    /// <summary>Finds the territory clearing record with the ordinal ID, or null.</summary>
    internal static Clearing? Find(State state, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        return state.Clearings.FirstOrDefault(predicate: clearing =>
                StringComparer.Ordinal.Equals(x: clearing.Id, y: id));
    }

    /// <summary>Replaces the clearing with the same ID, keeping the records in ordinal ID order.</summary>
    internal static State WithClearing(State state, Clearing clearing)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: clearing);
        return new State(portals: state.Portals, clearings: [.. state.Clearings
                .Where(predicate: item => !StringComparer.Ordinal.Equals(x: item.Id, y: clearing.Id))
                .Append(element: clearing).OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)]);
    }

    /// <summary>Reads the DT-10 price and worker milliseconds of the clearing ordinal (exactly one row).</summary>
    internal static RunCampDefinitions.ClearingPrice Terms(RunDefinitions definitions, RunCampDefinitions.Clearing site)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: site);
        return definitions.Camp.Structures.ClearingPrices.Single(predicate: price => price.Ordinal == site.Ordinal);
    }

    /// <summary>
    /// Gets the reach of a clearing in subunits for the buyer and for workers: its DT-09 extent (the span of its
    /// trees), inclusive, because DT-09 gives a clearing no interaction radius.
    /// </summary>
    internal static long ReachSubunits(RunCampDefinitions.Clearing site)
    {
        ArgumentNullException.ThrowIfNull(argument: site);
        return site.ExtentSubunits;
    }

    /// <summary>
    /// Is true when the inclusive Euclidean distance from the survivor's contact to the clearing's ground point is at
    /// most the reach, in checked long arithmetic (the reach rule of <see cref="RunCampSites.InReach"/>).
    /// </summary>
    internal static bool InReach(RunWorld world, Clearing clearing, long reachSubunits, RunPopulation.Survivor survivor)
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
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        RunCamp.Bundle result = candidate;
        foreach (string id in candidate.Camp.Territory.Clearings.Select(selector: clearing => clearing.Id)
                .Order(comparer: StringComparer.Ordinal))
        {
            result = Accrue(candidate: result, interval: interval, id: id);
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
            Portals = [.. state.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new PortalData
                    {
                        Id = item.Id, Side = item.Side, X = item.X, Active = item.Active,
                    })],
            Clearings = [.. state.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new ClearingData
                    {
                        Id = item.Id, Side = item.Side, X = item.X, Cleared = item.Cleared,
                        Order = item.Order is { } order ? RunCampSites.CaptureOrder(order: order) : null,
                    })],
        };
    }

    internal static State Restore(Data data)
    {
        return new State(
                portals: [.. data.Portals.Select(selector: row => new Portal(id: row.Id, side: row.Side, x: row.X,
                        active: row.Active))],
                clearings: [.. data.Clearings.Select(selector: row => new Clearing(id: row.Id, side: row.Side,
                        x: row.X, cleared: row.Cleared,
                        order: row.Order is { } order ? RunCampSites.RestoreOrder(data: order) : null))]);
    }

    internal static void Validate(FoundationSession.RunPublication root, State state)
    {
        var portals = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (Portal portal in state.Portals)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: portal.Id) && portals.Add(item: portal.Id)
                    && Enum.IsDefined(value: portal.Side) && RunCamp.ValidX(x: portal.X), problem: "PORTAL");
        }

        var clearings = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (Clearing clearing in state.Clearings)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: clearing.Id) && clearings.Add(item: clearing.Id)
                    && Enum.IsDefined(value: clearing.Side) && RunCamp.ValidX(x: clearing.X)
                    && !(clearing.Cleared && clearing.Order is not null), problem: "CLEARING");
            if (clearing.Order is { } order)
            {
                RunCampSites.ValidOrder(root: root, order: order);
                RunCamp.Require(valid: order is { Kind: RunCampSites.OrderKind.Clearing, WorkTotal: not null },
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
    /// comes from the single site waiting rule <see cref="RunCampDuty.Build.Waiting"/> (D-18).
    /// </summary>
    internal static ImmutableArray<RunCampSites.Row> ClearingRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => ClearingRow(clearing: item, waiting: RunCampDuty.Build.Waiting(root: root,
                        row: ClearingRow(clearing: item, waiting: null))))];
    }

    /// <summary>
    /// Builds one public clearing row with the given waiting reason.
    /// </summary>
    private static RunCampSites.Row ClearingRow(Clearing clearing, RunCampSites.Waiting? waiting)
    {
        return new RunCampSites.Row(id: clearing.Id, kind: RunCampSites.SiteKind.Clearing, side: clearing.Side,
                x: clearing.X, tier: 0,
                state: clearing.Cleared ? RunCampSites.SiteState.Completed : RunCampSites.SiteState.Unbuilt,
                health: null, maximum: null, order: clearing.Order?.Kind, orderTier: clearing.Order?.TargetTier,
                workDone: clearing.Order?.WorkDone, workTotal: clearing.Order?.WorkTotal,
                workers: clearing.Order?.Contributors.Length ?? 0, waiting: waiting);
    }

    /// <summary>
    /// Accrues one uncleared clearing's Clearing order from its counted workers within the DT-09 extent, capped at
    /// the captured work total; reaching the total sets Cleared, clears the order and appends one OrderCompleted with
    /// the clearing ID. Returns the same bundle when nothing changes.
    /// </summary>
    private static RunCamp.Bundle Accrue(RunCamp.Bundle candidate, RunCamp.Interval interval, string id)
    {
        Clearing? clearing = Find(state: candidate.Camp.Territory, id: id);
        if (clearing is not { Cleared: false, Order: { Kind: RunCampSites.OrderKind.Clearing } order }
                || order.WorkTotal is not { } total
                || Definition(definitions: interval.Definitions, id: id) is not { } site)
        {
            return candidate;
        }

        ImmutableArray<string> workers = RunCampSites.Contributors(candidate: candidate,
                definitions: interval.Definitions, targetId: id, kind: RunCampPeople.ActivityKind.Clearing,
                x: clearing.X, reachSubunits: ReachSubunits(site: site));
        decimal done = Math.Min(val1: total, val2: order.WorkDone + (workers.Length
                * RunCampSites.WorkMilliseconds(candidate: candidate, interval: interval, x: clearing.X) / 1000));
        if (done != total && done == order.WorkDone && workers.SequenceEqual(second: order.Contributors,
                comparer: StringComparer.Ordinal))
        {
            return candidate;
        }

        RunCamp camp = candidate.Camp;
        Clearing next = clearing.WithOrder(order: new RunCampSites.Order(kind: order.Kind,
                targetTier: order.TargetTier, paid: order.Paid, workTotal: total, workDone: done,
                contributors: workers, acceptedAt: order.AcceptedAt));
        if (done == total)
        {
            next = new Clearing(id: clearing.Id, side: clearing.Side, x: clearing.X, cleared: true, order: null);
            camp = camp.WithEvent(kind: RunCamp.EventKind.OrderCompleted, at: interval.Now, subject: id);
        }

        return candidate.WithCamp(camp: camp.WithTerritory(territory: WithClearing(state: camp.Territory,
                clearing: next)));
    }

    internal sealed record Portal
    {
        internal Portal(string id, RunCampSites.Side side, long x, bool active)
        {
            Id = id;
            Side = side;
            X = x;
            Active = active;
        }

        internal string Id { get; }
        internal RunCampSites.Side Side { get; }
        internal long X { get; }
        internal bool Active { get; }
    }

    internal sealed record Clearing
    {
        internal Clearing(string id, RunCampSites.Side side, long x, bool cleared, RunCampSites.Order? order)
        {
            Id = id;
            Side = side;
            X = x;
            Cleared = cleared;
            Order = order;
        }

        internal string Id { get; }
        internal RunCampSites.Side Side { get; }
        internal long X { get; }
        internal bool Cleared { get; }
        internal RunCampSites.Order? Order { get; }

        /// <summary>Returns a copy with the order replaced and every other member kept.</summary>
        internal Clearing WithOrder(RunCampSites.Order? order)
        {
            return new Clearing(id: Id, side: Side, x: X, cleared: Cleared, order: order);
        }
    }

    internal sealed record State
    {
        internal State(ImmutableArray<Portal> portals, ImmutableArray<Clearing> clearings)
        {
            Portals = portals;
            Clearings = clearings;
        }

        internal ImmutableArray<Portal> Portals { get; }
        internal ImmutableArray<Clearing> Clearings { get; }
    }

    internal sealed record PortalRow
    {
        internal PortalRow(string id, long x, bool active)
        {
            Id = id;
            X = x;
            Active = active;
        }

        internal string Id { get; }
        internal long X { get; }
        internal bool Active { get; }
    }

    internal sealed class Data
    {
        public required PortalData[] Portals { get; init; }
        public required ClearingData[] Clearings { get; init; }
    }

    internal sealed class PortalData
    {
        public required string Id { get; init; }
        public required RunCampSites.Side Side { get; init; }
        public required long X { get; init; }
        public required bool Active { get; init; }
    }

    internal sealed class ClearingData
    {
        public required string Id { get; init; }
        public required RunCampSites.Side Side { get; init; }
        public required long X { get; init; }
        public required bool Cleared { get; init; }
        public required RunCampSites.OrderData? Order { get; init; }
    }
}
