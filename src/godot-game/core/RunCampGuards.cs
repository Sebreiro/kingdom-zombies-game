using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Holds the structural archer slots that defend camp structures.</summary>
internal static class RunCampGuards
{
    internal static State Initial()
    {
        return new State(slots: []);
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
            Slots = [.. state.Slots.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new SlotData
                    {
                        Id = row.Id, StructureId = row.StructureId, ReadyAt = row.ReadyAt, TargetId = row.TargetId,
                    })],
        };
    }

    internal static State Restore(Data data)
    {
        return new State(slots: [.. data.Slots.Select(selector: row => new Slot(id: row.Id,
                structureId: row.StructureId, readyAt: row.ReadyAt, targetId: row.TargetId))]);
    }

    internal static void Validate(FoundationSession.RunPublication root, State state)
    {
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Slots.All(predicate: slot => RunCamp.ValidId(id: slot.Id) && ids.Add(item: slot.Id)
                && root.Camp.Sites.Structures.Any(predicate: structure =>
                        StringComparer.Ordinal.Equals(x: structure.Id, y: slot.StructureId))
                && slot.ReadyAt >= 0 && (slot.TargetId is null || RunCamp.ValidId(id: slot.TargetId))),
                problem: "GUARD");
    }

    internal static ImmutableArray<GuardRow> Rows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Guards.Slots.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new GuardRow(id: row.Id, structureId: row.StructureId,
                        targetId: row.TargetId))];
    }

    internal sealed record Slot
    {
        internal Slot(string id, string structureId, decimal readyAt, string? targetId)
        {
            Id = id;
            StructureId = structureId;
            ReadyAt = readyAt;
            TargetId = targetId;
        }

        internal string Id { get; }
        internal string StructureId { get; }
        internal decimal ReadyAt { get; }
        internal string? TargetId { get; }
    }

    internal sealed record State
    {
        internal State(ImmutableArray<Slot> slots)
        {
            Slots = slots;
        }

        internal ImmutableArray<Slot> Slots { get; }
    }

    internal sealed record GuardRow
    {
        internal GuardRow(string id, string structureId, string? targetId)
        {
            Id = id;
            StructureId = structureId;
            TargetId = targetId;
        }

        internal string Id { get; }
        internal string StructureId { get; }
        internal string? TargetId { get; }
    }

    internal sealed class Data
    {
        public required SlotData[] Slots { get; init; }
    }

    internal sealed class SlotData
    {
        public required string Id { get; init; }
        public required string StructureId { get; init; }
        public required decimal ReadyAt { get; init; }
        public required string? TargetId { get; init; }
    }
}
