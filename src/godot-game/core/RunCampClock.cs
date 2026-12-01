using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Holds the camp day, the day or night phase and the processed one-shot clock events.</summary>
/// <remarks>
/// Only host elapsed time advances the clock. A phase ends at its exact boundary instant, even when one step crosses
/// several boundaries. A phase whose end is <see cref="long.MaxValue"/> never ends: the clock saturates there instead
/// of overflowing, and it also stops in the night before a day that an <see cref="int"/> cannot number.
/// </remarks>
internal static class RunCampClock
{
    internal static State Initial()
    {
        return new State(day: 1, night: false, phaseStartedAt: 0, phaseEndsAt: null, processed: []);
    }

    /// <summary>Returns a DT-02 phase length in whole milliseconds; a fractional millisecond rounds up.</summary>
    internal static long Duration(RunDefinitions definitions, bool night)
    {
        RunCampDefinitions.TimeSettings time = definitions.Camp.Time;
        return checked((long)decimal.Ceiling(d: night ? time.NightMilliseconds : time.DaylightMilliseconds));
    }

    /// <summary>Schedules an open phase, then turns the phase at every boundary inside (previous, now].</summary>
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        State clock = candidate.Camp.Clock;
        if (clock.PhaseEndsAt is null)
        {
            clock = clock.WithPhase(day: clock.Day, night: clock.Night, phaseStartedAt: clock.PhaseStartedAt,
                    phaseEndsAt: End(start: clock.PhaseStartedAt,
                            duration: Duration(definitions: interval.Definitions, night: clock.Night)));
        }

        return Turn(candidate: Store(candidate: candidate, clock: clock), interval: interval);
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

    /// <summary>The number of whole day-night cycles a single step replays one boundary at a time.</summary>
    private const long ReplayedCycles = RunCamp.MaximumEvents / 2;

    /// <summary>Crosses every boundary up to now in order and commits the newest transition events.</summary>
    private static RunCamp.Bundle Turn(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        State clock = Skip(state: candidate.Camp.Clock, interval: interval);
        RunCamp.Bundle result = Store(candidate: candidate, clock: clock);
        List<(RunCamp.EventKind kind, long at, string subject)> turns = [];
        while (clock.PhaseEndsAt is long at && at <= interval.Now && at != long.MaxValue)
        {
            if (clock.Night && clock.Day == int.MaxValue)
            {
                clock = clock.WithPhase(day: clock.Day, night: true, phaseStartedAt: clock.PhaseStartedAt,
                        phaseEndsAt: long.MaxValue);
                result = Store(candidate: result, clock: clock);
                break;
            }

            bool night = !clock.Night;
            int day = night ? clock.Day : checked(clock.Day + 1);
            clock = clock.WithPhase(day: day, night: night, phaseStartedAt: at,
                    phaseEndsAt: End(start: at, duration: Duration(definitions: interval.Definitions, night: night)));
            result = Store(candidate: result, clock: clock);
            turns.Add(item: night ? (RunCamp.EventKind.Nightfall, at, "night." + Digits(value: day))
                    : (RunCamp.EventKind.Dawn, at, "dawn." + Digits(value: day)));
        }

        RunCamp camp = result.Camp;
        foreach ((RunCamp.EventKind kind, long at, string subject) in turns.Skip(
                count: Math.Max(val1: 0, val2: turns.Count - RunCamp.MaximumEvents)))
        {
            camp = camp.WithEvent(kind: kind, at: at, subject: subject);
        }

        return ReferenceEquals(objA: camp, objB: result.Camp) ? result : result.WithCamp(camp: camp);
    }

    /// <summary>Jumps whole day-night cycles arithmetically, so a long step replays only its newest turns.</summary>
    private static State Skip(State state, RunCamp.Interval interval)
    {
        if (state.PhaseEndsAt is not long at || at > interval.Now || at == long.MaxValue)
        {
            return state;
        }

        long cycle = checked(Duration(definitions: interval.Definitions, night: false)
                + Duration(definitions: interval.Definitions, night: true));
        long skip = Math.Min(val1: (interval.Now - at) / cycle, val2: int.MaxValue - (long)state.Day)
                - ReplayedCycles;
        if (skip <= 0)
        {
            return state;
        }

        long end = checked(at + (skip * cycle));
        return new State(day: checked((int)(state.Day + skip)), night: state.Night,
                phaseStartedAt: checked(end - Duration(definitions: interval.Definitions, night: state.Night)),
                phaseEndsAt: end, processed: []);
    }

    private static RunCamp.Bundle Store(RunCamp.Bundle candidate, State clock)
    {
        return ReferenceEquals(objA: clock, objB: candidate.Camp.Clock) ? candidate
                : candidate.WithCamp(camp: candidate.Camp.WithClock(clock: clock));
    }

    private static long End(long start, long duration)
    {
        return start > long.MaxValue - duration ? long.MaxValue : start + duration;
    }

    private static string Digits(int value)
    {
        return value.ToString(provider: CultureInfo.InvariantCulture);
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
