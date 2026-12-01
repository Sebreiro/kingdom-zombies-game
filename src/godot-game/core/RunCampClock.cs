using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Holds the camp day, the day or night phase and the processed one-shot clock events.</summary>
internal static class RunCampClock
{
    internal static State Initial()
    {
        return new State(day: 1, night: false, phaseStartedAt: 0, phaseEndsAt: null, processed: []);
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
            Day = state.Day,
            Night = state.Night,
            PhaseStartedAt = state.PhaseStartedAt,
            PhaseEndsAt = state.PhaseEndsAt,
            Processed = [.. state.Processed.Order(comparer: StringComparer.Ordinal)],
        };
    }

    internal static State Restore(Data data)
    {
        return new State(day: data.Day, night: data.Night, phaseStartedAt: data.PhaseStartedAt,
                phaseEndsAt: data.PhaseEndsAt, processed: [.. data.Processed]);
    }

    internal static void Validate(FoundationSession.RunPublication root, State state)
    {
        RunCamp.Require(valid: state.Day >= 1 && state.PhaseStartedAt >= 0
                && state.PhaseStartedAt <= root.ElapsedMilliseconds
                && (state.PhaseEndsAt is null || state.PhaseEndsAt >= state.PhaseStartedAt), problem: "CLOCK");
        string? previous = null;
        foreach (string id in state.Processed)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: id)
                    && (previous is null || StringComparer.Ordinal.Compare(x: previous, y: id) < 0),
                    problem: "CLOCK_PROCESSED");
            previous = id;
        }
    }

    internal static HeaderRow Header(RunCamp camp)
    {
        State clock = camp.Clock;
        return new HeaderRow(day: clock.Day, night: clock.Night, phaseStartedAt: clock.PhaseStartedAt,
                phaseEndsAt: clock.PhaseEndsAt);
    }

    internal sealed record State
    {
        internal State(int day, bool night, long phaseStartedAt, long? phaseEndsAt, ImmutableArray<string> processed)
        {
            Day = day;
            Night = night;
            PhaseStartedAt = phaseStartedAt;
            PhaseEndsAt = phaseEndsAt;
            Processed = processed;
        }

        internal int Day { get; }
        internal bool Night { get; }
        internal long PhaseStartedAt { get; }
        internal long? PhaseEndsAt { get; }
        internal ImmutableArray<string> Processed { get; }

        internal State WithPhase(int day, bool night, long phaseStartedAt, long? phaseEndsAt)
        {
            return new State(day: day, night: night, phaseStartedAt: phaseStartedAt, phaseEndsAt: phaseEndsAt,
                    processed: Processed);
        }

        internal State WithProcessed(ImmutableArray<string> processed)
        {
            return new State(day: Day, night: Night, phaseStartedAt: PhaseStartedAt, phaseEndsAt: PhaseEndsAt,
                    processed: processed);
        }
    }

    internal sealed record HeaderRow
    {
        internal HeaderRow(int day, bool night, long phaseStartedAt, long? phaseEndsAt)
        {
            Day = day;
            Night = night;
            PhaseStartedAt = phaseStartedAt;
            PhaseEndsAt = phaseEndsAt;
        }

        internal int Day { get; }
        internal bool Night { get; }
        internal long PhaseStartedAt { get; }
        internal long? PhaseEndsAt { get; }
    }

    internal sealed class Data
    {
        public required int Day { get; init; }
        public required bool Night { get; init; }
        public required long PhaseStartedAt { get; init; }
        public required long? PhaseEndsAt { get; init; }
        public required string[] Processed { get; init; }
    }
}
