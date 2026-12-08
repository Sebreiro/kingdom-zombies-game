using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Clock;

/// <summary>Holds the camp day, the day or night phase and the processed one-shot clock events.</summary>
/// <remarks>
/// Only host elapsed time advances the clock. A phase ends at its exact boundary instant, even when one step crosses
/// several boundaries. A phase whose end is <see cref="long.MaxValue"/> never ends: the clock saturates there instead
/// of overflowing, and it also stops in the night before a day that an <see cref="int"/> cannot number.
/// </remarks>
internal static class RunCampClock
{
    /// <summary>
    /// Starts the clock at the DT-01 opening day (pinned to 1: "a new run starts at dawn on day 1", 07-29 1A-IN-02),
    /// in daylight with no processed events.
    /// </summary>
    internal static State Initial(RunDefinitions definitions)
    {
        return new State(day: definitions.Camp.Opening.InitialDay, night: false, phaseStartedAt: 0, phaseEndsAt: null,
                processed: []);
    }

    /// <summary>Returns a DT-02 phase length in whole milliseconds; a fractional millisecond rounds up.</summary>
    internal static long Duration(RunDefinitions definitions, bool night)
    {
        RunCampDefinitions.TimeSettings time = definitions.Camp.Time;
        return checked((long)decimal.Ceiling(d: night ? time.NightMilliseconds : time.DaylightMilliseconds));
    }

    /// <summary>
    /// Schedules an open phase, completes the current day's outstanding dawn events (the opening dawn on a run's
    /// first step, or the remainder after a partial restore), then turns the phase at every boundary inside
    /// (previous, now]. Restoring runs none of this; only a step does, so loading is never a dawn.
    /// </summary>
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

        RunCamp.Bundle result = Dawn(candidate: Store(candidate: candidate, clock: clock),
                definitions: interval.Definitions);
        return Turn(candidate: result, interval: interval);
    }

    /// <summary>Returns the processed identity <c>dawn.{day}.{event}</c> of one DT-02 dawn event.</summary>
    internal static string DawnEventId(int day, string dawnEvent)
    {
        return "dawn." + Digits(value: day) + "." + dawnEvent;
    }

    /// <summary>Lists the current day's dawn identities that are not processed yet, in authored DT-02 order.</summary>
    internal static ImmutableArray<string> Outstanding(State state, RunDefinitions definitions)
    {
        return [.. definitions.Camp.Time.DawnEvents.Select(selector: item => DawnEventId(day: state.Day,
                dawnEvent: item)).Where(predicate: id => !state.Processed.Contains(value: id,
                        comparer: StringComparer.Ordinal))];
    }

    /// <summary>
    /// Splits (previous, now] at every phase boundary into ordered, non-empty segments with their day and phase,
    /// walking back from the post-tick state with this tick's durations. When a step crossed more boundaries than
    /// the segment limit, the oldest returned segment starts at previous.
    /// </summary>
    internal static ImmutableArray<Segment> Segments(State state, RunCamp.Interval interval)
    {
        List<Segment> segments = [];
        long to = interval.Now;
        long from = state.PhaseStartedAt;
        int day = state.Day;
        bool night = state.Night;
        while (true)
        {
            bool oldest = from <= interval.Previous || (!night && day == 1)
                    || segments.Count == MaximumSegments - 1;
            long start = oldest ? interval.Previous : from;
            if (start < to)
            {
                segments.Add(item: new Segment(from: start, to: to, day: day, night: night));
            }

            if (oldest)
            {
                break;
            }

            to = from;
            day = night ? day : day - 1;
            night = !night;
            from -= Duration(definitions: interval.Definitions, night: night);
        }

        segments.Reverse();
        return [.. segments];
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

    /// <summary>
    /// Checks a restored clock (AC-45, AC-46). A phase end is null only on the unstepped clock (elapsed 0, because the
    /// first step schedules it) and otherwise lies strictly after the elapsed time, except the saturated never-ending
    /// <see cref="long.MaxValue"/>. Processed IDs are ascending, unique and each the exact current-day
    /// <c>dawn.{Day}.{event}</c> identity of a statically known DT-02 dawn event, so a configuration change never
    /// invalidates one.
    /// </summary>
    internal static void Validate(FoundationSession.RunPublication root, State state)
    {
        RunCamp.Require(valid: state.Day >= 1 && state.PhaseStartedAt >= 0
                && state.PhaseStartedAt <= root.ElapsedMilliseconds
                && (state.PhaseEndsAt is null || state.PhaseEndsAt >= state.PhaseStartedAt), problem: "CLOCK");
        RunCamp.Require(valid: state.PhaseEndsAt is not long end ? root.ElapsedMilliseconds == 0
                : end > root.ElapsedMilliseconds || end == long.MaxValue, problem: "CLOCK_PHASE_END");
        HashSet<string> known = KnownIds(day: state.Day);
        string? previous = null;
        foreach (string id in state.Processed)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: id)
                    && (previous is null || StringComparer.Ordinal.Compare(x: previous, y: id) < 0),
                    problem: "CLOCK_PROCESSED");
            RunCamp.Require(valid: known.Contains(item: id), problem: "CLOCK_PROCESSED_ID");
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

    /// <summary>The most segments one interval splits into; it covers every boundary a step replays.</summary>
    private const int MaximumSegments = RunCamp.MaximumEvents + 4;

    /// <summary>
    /// Completes the current day's outstanding dawn events in authored DT-02 order. Each identity joins the
    /// processed list in the same candidate as its effect. Only refill-plants and introduce-wildlife act here.
    /// </summary>
    private static RunCamp.Bundle Dawn(RunCamp.Bundle candidate, RunDefinitions definitions)
    {
        RunCamp.Bundle result = candidate;
        int day = candidate.Camp.Clock.Day;
        foreach (string dawnEvent in definitions.Camp.Time.DawnEvents)
        {
            string id = DawnEventId(day: day, dawnEvent: dawnEvent);
            State clock = result.Camp.Clock;
            if (clock.Processed.Contains(value: id, comparer: StringComparer.Ordinal))
            {
                continue;
            }

            result = dawnEvent switch
            {
                "refill-plants" => RunCampResources.RefillPlants(candidate: result, day: day, definitions: definitions),
                "introduce-wildlife" => RunCampResources.IntroduceWildlife(candidate: result, day: day,
                        definitions: definitions),
                _ => result,
            };
            result = Store(candidate: result, clock: clock.WithProcessed(
                    processed: [.. clock.Processed.Add(item: id).Order(comparer: StringComparer.Ordinal)]));
        }

        return result;
    }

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
            if (!night)
            {
                clock = clock.WithProcessed(processed: []);
            }

            result = Store(candidate: result, clock: clock);
            if (!night)
            {
                result = Dawn(candidate: result, definitions: interval.Definitions);
                clock = result.Camp.Clock;
            }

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

    /// <summary>Builds the day's processed identities over the static known dawn events, compared ordinally.</summary>
    private static HashSet<string> KnownIds(int day)
    {
        return new HashSet<string>(collection: RunCampDefinitions.KnownDawnEvents.Select(selector: item =>
                DawnEventId(day: day, dawnEvent: item)), comparer: StringComparer.Ordinal);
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

    /// <summary>One part (From, To] of a tick's interval that lies inside a single phase of one day.</summary>
    internal sealed record Segment
    {
        internal Segment(long from, long to, int day, bool night)
        {
            From = from;
            To = to;
            Day = day;
            Night = night;
        }

        internal long From { get; }
        internal long To { get; }
        internal int Day { get; }
        internal bool Night { get; }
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
