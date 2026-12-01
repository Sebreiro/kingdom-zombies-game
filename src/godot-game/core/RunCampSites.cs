using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Holds the single camp structure record, the shared order slot and the public site rows.</summary>
internal static class RunCampSites
{
    internal const int HighestTier = 3;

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
            }
        }
    }

    internal static void ValidOrder(FoundationSession.RunPublication root, Order order)
    {
        RunCamp.Require(valid: Enum.IsDefined(value: order.Kind) && order.TargetTier is >= 1 and <= HighestTier
                && order.Paid >= 0 && (order.WorkTotal is null || order.WorkTotal > 0) && order.WorkDone >= 0
                && (order.WorkTotal is not { } total || order.WorkDone <= total)
                && order.AcceptedAt >= 0 && order.AcceptedAt <= root.ElapsedMilliseconds
                && order.Contributors.Distinct(comparer: StringComparer.Ordinal).Count() == order.Contributors.Length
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
                    return OrderRow(id: structure.Id, kind: structure.Kind, side: structure.Side, x: structure.X,
                            tier: structure.CompletedTier, state: state, health: defense?.Health,
                            order: structure.Order);
                })];
    }

    internal static Row OrderRow(string id, SiteKind kind, Side side, long x, int tier, SiteState state,
            decimal? health, Order? order)
    {
        return new Row(id: id, kind: kind, side: side, x: x, tier: tier, state: state, health: health, maximum: null,
                order: order?.Kind, orderTier: order?.TargetTier, workDone: order?.WorkDone,
                workTotal: order?.WorkTotal, workers: order?.Contributors.Length ?? 0, waiting: null);
    }

    internal enum Side { Left, Right, Center }

    internal enum SiteKind { Main, Wall, Tower, Clearing }

    internal enum SiteState { Unbuilt, Frame, Completed, Destroyed }

    internal enum OrderKind { Construction, Upgrade, Repair, Rebuild, Clearing }

    internal enum Waiting { Worker, Danger, Night, Route }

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
