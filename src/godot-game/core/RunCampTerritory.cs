using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Holds the camp portals and tree clearings that bound safe territory.</summary>
internal static class RunCampTerritory
{
    internal static State Initial()
    {
        return new State(portals: [], clearings: []);
    }

    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        return candidate;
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
            }
        }
    }

    internal static ImmutableArray<PortalRow> PortalRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => new PortalRow(id: item.Id, x: item.X, active: item.Active))];
    }

    internal static ImmutableArray<RunCampSites.Row> ClearingRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => RunCampSites.OrderRow(id: item.Id, kind: RunCampSites.SiteKind.Clearing,
                        side: item.Side, x: item.X, tier: 0,
                        state: item.Cleared ? RunCampSites.SiteState.Completed : RunCampSites.SiteState.Unbuilt,
                        health: null, order: item.Order))];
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
