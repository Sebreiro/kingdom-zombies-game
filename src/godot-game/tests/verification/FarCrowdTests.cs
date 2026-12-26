using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the rules which skip far hostiles and bodies before the exact calculation answer like the plain rules
/// without a skip, above all at the borders, and that a far crowd stays cheap. The class runs in
/// <see cref="CampSerialGroup"/>, and its cost check compares two crowds in one process, so neither other classes nor
/// the speed of the machine decide it.
/// </summary>
[Trait("Tier", "1")]
[Collection(name: nameof(CampSerialGroup))]
public sealed class FarCrowdTests
{
    /// <summary>
    /// A survivor walks 3 subunits per ms from X 0 and rests since long before the step; the danger range is 12 000.
    /// Its rest recovers up to the first contact with the range. Then it goes on (null), has ended (-1) or starts again
    /// at the given instant. Instants are thirds of a millisecond on the run clock. Each row also runs to the left.
    /// </summary>
    [Theory]
    [InlineData(16, 12_047, 0, 47, -1)]
    [InlineData(16, 12_048, 0, 48, -1)]
    [InlineData(16, 12_049, 0, 48, null)]
    [InlineData(16, -11_990, 0, 0, 10)]
    [InlineData(16, 24, 12_000, 24, 24)]
    [InlineData(16, 24, -12_000, 24, 24)]
    [InlineData(16, 24, 12_001, 48, null)]
    [InlineData(16, 9647, 7200, 47, -1)]
    [InlineData(16, 9649, 7200, 48, null)]
    [InlineData(1000, 14_999, 0, 2999, -1)]
    [InlineData(1000, 15_000, 0, 3000, -1)]
    [InlineData(1000, 15_001, 0, 3000, null)]
    public void FarCrowd_WalkRest_EndsAtTheBorder(int duration, int x, int height, int recovered, int? restarted)
    {
        RunDefinitions definitions = Definitions();
        foreach (int direction in new[] { 1, -1 })
        {
            RunWorld world = Crowded(world: RunWorld.Foundation, contacts: [(direction * x, height)]);
            RunSurvivor walked = Walked(definitions: definitions, world: world, from: 0, velocity: 3 * direction,
                    duration: duration);
            decimal passed = Previous + (recovered / 3m) - Previous;
            walked.Health.ShouldBe(expected: 50 + (passed * definitions.Vitals.HealthPerSecond / 1000));
            decimal? expected = restarted switch
            {
                null => Rested(definitions: definitions),
                < 0 => null,
                { } at => Previous + (at / 3m),
            };
            walked.RestStartedAt.ShouldBe(expected: expected, customMessage: $"direction {direction}");
        }
    }

    /// <summary>
    /// The rest after a walk equals the plain rule, which adds the stops of every hostile: both directions, slow, usual
    /// and fast steps of 1 to 5 000 ms, whole and long starts, all heights around the range, and one or two hostiles
    /// from two subunits below to two above each border of the way.
    /// </summary>
    [Fact]
    public void FarCrowd_WalkRest_EqualsThePlainRule()
    {
        RunDefinitions definitions = Definitions();
        RunWorld camp = RunWorld.Foundation.WithDefenses(defenses:
        [
            Wall(id: "left", x: -90_000), Wall(id: "right", x: 90_000),
        ]);
        decimal[] speeds = [3, 1m / 3, 6.75m];
        decimal[] durations = [1, 16, 16 + (1m / 3), 250, 1000, 5000];
        var outcomes = new Dictionary<string, int>(comparer: StringComparer.Ordinal);
        foreach ((decimal speed, decimal start, decimal duration, long height) in
                from speed in speeds
                from start in _starts
                from duration in durations
                from height in _heights
                select (speed, start, duration, height))
        {
            foreach (int direction in new[] { 1, -1 })
            {
                decimal velocity = direction * speed;
                long[] places = Around(start: start, end: start + (velocity * duration), height: height);
                for (int index = 0; index < places.Length; index++)
                {
                    foreach ((long, long)[] contacts in Pairs(places: places, index: index, height: height))
                    {
                        RunWorld world = Crowded(world: camp, contacts: contacts);
                        RunSurvivor walked = Walked(definitions: definitions, world: world, from: start,
                                velocity: velocity, duration: duration);
                        RunSurvivor plain = PlainRest(definitions: definitions, world: world, from: start,
                                velocity: velocity, duration: duration);
                        if (walked != plain)
                        {
                            walked.ShouldBe(expected: plain, customMessage: $"from {start} at {velocity} for {duration}"
                                    + $" ms, hostiles {string.Join(separator: ' ', values: contacts)}");
                        }

                        string outcome = plain.RestStartedAt is not { } at ? "ended"
                                : at == Rested(definitions: definitions) ? "goes on" : "started again";
                        outcomes[outcome] = outcomes.GetValueOrDefault(key: outcome) + 1;
                    }
                }
            }
        }

        outcomes.Count.ShouldBe(expected: 3);
        outcomes.Values.ShouldAllBe(elementPredicate: count => count > 1000);
    }

    /// <summary>
    /// The question whether a route is free of danger equals the plain rule, which measures the distance to every
    /// hostile: all hostiles or only those ahead, both directions, routes from a single point to 40 u, and one or two
    /// hostiles from two subunits below to two above each end of the danger range.
    /// </summary>
    [Fact]
    public void FarCrowd_Route_EqualsThePlainRule()
    {
        decimal[] lengths = [0, 0.25m, 48, 2000, 40_000];
        var answers = new Dictionary<bool, int>();
        foreach ((decimal start, decimal length, long height, int direction, int ahead) in
                from start in _starts
                from length in lengths
                from height in _heights
                from direction in new[] { 1, -1 }
                from ahead in new[] { -1, 0, 1 }
                select (start, length, height, direction, ahead))
        {
            decimal end = start + (direction * length);
            long[] places = Around(start: start, end: end, height: height);
            for (int index = 0; index < places.Length; index++)
            {
                foreach ((long, long)[] contacts in Pairs(places: places, index: index, height: height))
                {
                    RunWorld world = Crowded(world: RunWorld.Foundation, contacts: contacts);
                    bool free = RunCampSafety.RouteClear(world: world, from: start, to: end, ahead: ahead);
                    bool plain = PlainRoute(world: world, from: start, to: end, ahead: ahead);
                    if (free != plain)
                    {
                        free.ShouldBe(expected: plain, customMessage: $"from {start} to {end} ahead {ahead}, hostiles "
                                + string.Join(separator: ' ', values: contacts));
                    }

                    answers[plain] = answers.GetValueOrDefault(key: plain) + 1;
                }
            }
        }

        answers.Count.ShouldBe(expected: 2);
        answers.Values.ShouldAllBe(elementPredicate: count => count > 1000);
    }

    /// <summary>
    /// The first contact of an arrow with a body equals the plain rule with the full calculation for every slice.
    /// A fixed seed gives 120 000 cases: standing, walking and jumping bodies, one and two slices, steps of 16 and
    /// 1 000 ms, arrows with and without gravity, arrows that start or expire inside the step or are as fast as the
    /// body, and arrows exactly 250, 251 or 252 subunits beside the body at the start or at the end of the step.
    /// </summary>
    [Fact]
    public void FarCrowd_Arrow_EqualsThePlainRule()
    {
        var random = new Random(Seed: 44);
        LocomotionSettings tuning = Definitions().Locomotion;
        var world = new RunWorld(origin: new WorldPoint(x: 700, y: 40), groundContactSubunits: 60,
                mainBuilding: default, ranges: RunWorld.DefaultRanges, defenses: [], blockers: [], hostiles: [],
                anchors: []);
        int hits = 0;
        int borderHits = 0;
        for (int index = 0; index < 120_000; index++)
        {
            (ProjectileArrow arrow, LocomotionMotion[] slices, long to, int? distance) = Shot(random: random,
                    world: world);
            decimal? first = RunTrajectoryContact.First(arrow: arrow, world: world, slices: slices, tuning: tuning,
                    from: Start, to: to);
            decimal? plain = PlainContact(arrow: arrow, world: world, slices: slices, tuning: tuning, to: to);
            if (first != plain)
            {
                first.ShouldBe(expected: plain, customMessage: $"case {index}, distance {distance}: {arrow.Path}, "
                        + string.Join(separator: ' ', values: slices));
            }

            hits += plain is null ? 0 : 1;
            borderHits += plain is not null && distance is 250 or -250 ? 1 : 0;
        }

        TestContext.Current.TestOutputHelper?.WriteLine(message: $"hits={hits} at_250={borderHits}");
        hits.ShouldBeGreaterThanOrEqualTo(expected: 10_000);
        borderHits.ShouldBeGreaterThanOrEqualTo(expected: 1000);
    }

    /// <summary>
    /// A crowd out of reach costs at most a quarter of the same crowd in reach. Both crowds have 1 000 members and
    /// change no result. The near one does not pass the skip, so it pays the exact calculation. For the arrow it is one
    /// body, far below the arrow or far beside it. The numbers are the best of seven rounds by turns.
    /// </summary>
    [Theory]
    [InlineData("rest", 200)]
    [InlineData("route", 200)]
    [InlineData("arrow", 20_000)]
    public void FarCrowd_Rules_CostFarLessThanANearCrowd(string rule, int calls)
    {
        RunDefinitions definitions = Definitions();
        (Func<bool> near, Func<bool> far) = rule switch
        {
            "rest" => (Resting(definitions: definitions, x: 8001), Resting(definitions: definitions, x: 100_001)),
            "route" => (Crossing(x: 8001), Crossing(x: 100_001)),
            "arrow" => (Overflown(tuning: definitions.Locomotion, x: 400),
                    Overflown(tuning: definitions.Locomotion, x: 90_000)),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(rule)),
        };
        double close = double.MaxValue;
        double distant = double.MaxValue;
        for (int round = 0; round < 7; round++)
        {
            close = Math.Min(val1: close, val2: Clocked(call: near, calls: calls));
            distant = Math.Min(val1: distant, val2: Clocked(call: far, calls: calls));
        }

        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(formattable:
                $"rule={rule} near_ms={close:F2} far_ms={distant:F2} ratio={distant / close:F3}"));
        (distant / close).ShouldBeLessThanOrEqualTo(expected: 0.25);
    }

    private const decimal Previous = 100_000;
    private const long Range = 12_000;

    /// <summary>The start of the step in which the arrows of the comparison fly.</summary>
    private const long Start = 10_000;

    private static readonly decimal[] _starts = [0, -7000, 1234 + (1m / 3), -0.123_456_789_123_456_789m];
    private static readonly long[] _heights = [0, 1, -1, 5000, 11_999, 12_000, 12_001, -12_000];

    private static RunDefinitions Definitions()
    {
        return new FoundationSession(sessionId: "crowd", playerId: "host", actorId: "actor", secret: "crowd",
                world: RunWorld.Foundation, authoredCamp: true).Definitions;
    }

    /// <summary>Gets a rest start that lets the health recover during the whole step.</summary>
    private static decimal Rested(RunDefinitions definitions)
    {
        return Previous - definitions.Vitals.RestDelay;
    }

    private static WorldDefense Wall(string id, long x)
    {
        return new WorldDefense(id: id, contact: new WorldPoint(x: x, y: 0), completed: true, living: true,
                isWall: true);
    }

    private static RunWorld Crowded(RunWorld world, params IEnumerable<(long x, long y)> contacts)
    {
        return world.WithHostiles(hostiles: [.. contacts.Select(selector: (contact, index) => new WorldHostile(
                id: $"zombie-{index + 1:D6}", contact: new WorldPoint(x: contact.x, y: contact.y)))]);
    }

    /// <summary>Lists the X from two below to two above the borders of the way for a hostile.</summary>
    private static long[] Around(decimal start, decimal end, long height)
    {
        long half = (long)Math.Sqrt(d: Math.Max(val1: 0, val2: (Range * Range) - (height * height)));
        decimal low = Math.Min(val1: start, val2: end);
        decimal high = Math.Max(val1: start, val2: end);
        long[] borders =
        [
            (long)Math.Floor(d: low) - Range, (long)Math.Ceiling(d: high) + Range, (long)Math.Floor(d: low) - half,
            (long)Math.Ceiling(d: high) + half, (long)Math.Floor(d: low) + half, (long)Math.Ceiling(d: high) - half,
        ];
        return [.. borders.SelectMany(selector: border => Enumerable.Range(start: -2, count: 5).Select(
                selector: offset => border + offset)).Distinct()];
    }

    /// <summary>Gives the hostile at one place alone, and with a second one at another place.</summary>
    private static (long x, long y)[][] Pairs(long[] places, int index, long height)
    {
        return
        [
            [(places[index], height)],
            [(places[index], height), (places[((index * 7) + 3) % places.Length], 5000)],
        ];
    }

    private static RunSurvivor Moved(RunDefinitions definitions, decimal from, decimal velocity, decimal duration)
    {
        return new RunSurvivor(id: "survivor-99", positionSubunits: 0, facing: 1, health: 50, stamina: 100,
                role: "unassigned") with
        {
            PositionSubunitsExact = from + (velocity * duration),
            RestStartedAt = Rested(definitions: definitions),
        };
    }

    private static RunSurvivor Walked(RunDefinitions definitions, RunWorld world, decimal from, decimal velocity,
            decimal duration)
    {
        return RunVitals.RestAfterWalk(survivor: Moved(definitions: definitions, from: from, velocity: velocity,
                duration: duration), definitions: definitions, world: world, from: from, velocity: velocity,
                previous: Previous, moving: duration, current: Previous + duration);
    }

    /// <summary>
    /// The rule of <see cref="RunVitals.RestAfterWalk"/> as it was before any skip: every hostile whose height lies in
    /// the range adds the two instants at which the way crosses its range.
    /// </summary>
    private static RunSurvivor PlainRest(RunDefinitions definitions, RunWorld world, decimal from, decimal velocity,
            decimal duration)
    {
        var stops = new SortedDictionary<decimal, bool>();
        void Stop(decimal at, bool dangerous)
        {
            if (at > 0 && at < duration)
            {
                stops[at] = dangerous || stops.GetValueOrDefault(key: at);
            }
        }

        (long left, long right) = world.CampBorders;
        Stop(at: (left - from) / velocity, dangerous: false);
        Stop(at: (right - from) / velocity, dangerous: false);
        foreach (WorldPoint contact in world.Hostiles.Select(selector: hostile => hostile.Contact).Where(
                predicate: contact => Math.Abs(value: contact.Y) <= Range))
        {
            decimal square = (Range * Range) - (contact.Y * contact.Y);
            decimal radius = (decimal)Math.Sqrt(d: (double)square);
            radius = radius == 0 ? 0 : (radius + (square / radius)) / 2;
            Stop(at: (contact.X - from - radius) / velocity, dangerous: true);
            Stop(at: (contact.X - from + radius) / velocity, dangerous: true);
        }

        stops[duration] = false;
        RunSurvivor rested = Moved(definitions: definitions, from: from, velocity: velocity, duration: duration);
        rested = PlainSafe(world: world, x: from) ? rested : rested with { RestStartedAt = null };
        decimal last = 0;
        foreach ((decimal at, bool dangerous) in stops)
        {
            rested = Recovered(definitions: definitions, survivor: rested, from: last, to: at, safe: PlainSafe(
                    world: world, x: from + (velocity * ((last + at) / 2))));
            rested = dangerous ? rested with { RestStartedAt = null } : rested;
            last = at;
        }

        return Recovered(definitions: definitions, survivor: rested, from: duration, to: duration, safe: PlainSafe(
                world: world, x: from + (velocity * duration)));
    }

    private static bool PlainSafe(RunWorld world, decimal x)
    {
        (long left, long right) = world.CampBorders;
        return x >= left && x <= right && world.Hostiles.All(predicate: hostile =>
                ((x - hostile.Contact.X) * (x - hostile.Contact.X)) + (hostile.Contact.Y * hostile.Contact.Y)
                        > Range * Range);
    }

    private static RunSurvivor Recovered(RunDefinitions definitions, RunSurvivor survivor, decimal from, decimal to,
            bool safe)
    {
        if (!safe)
        {
            return survivor with { RestStartedAt = null };
        }

        decimal started = survivor.RestStartedAt ?? (Previous + from);
        decimal recovery = Math.Max(val1: 0, val2: Previous + to - Math.Max(val1: Previous + from,
                val2: started + definitions.Vitals.RestDelay));
        return survivor with
        {
            RestStartedAt = started,
            Health = Math.Min(val1: definitions.MaximumHealth,
                    val2: survivor.Health + (recovery * definitions.Vitals.HealthPerSecond / 1000)),
        };
    }

    /// <summary>The rule of <see cref="RunCampSafety.RouteClear"/> as it was before any skip.</summary>
    private static bool PlainRoute(RunWorld world, decimal from, decimal to, int ahead)
    {
        decimal low = Math.Min(val1: from, val2: to);
        decimal high = Math.Max(val1: from, val2: to);
        return world.Hostiles.Select(selector: hostile => hostile.Contact).All(predicate: contact =>
        {
            decimal dx = Math.Max(val1: 0, val2: Math.Max(val1: low - contact.X, val2: contact.X - high));
            return (ahead != 0 && ahead * (contact.X - from) <= 0)
                    || (dx * dx) + (contact.Y * contact.Y) > Range * Range;
        });
    }

    /// <summary>
    /// Makes one arrow and one body. In half of the cases the arrow is 250, 251 or 252 subunits beside the body at the
    /// start or at the end of the time that both share; the distance is then given with its sign.
    /// </summary>
    private static (ProjectileArrow arrow, LocomotionMotion[] slices, long to, int? distance) Shot(Random random,
            RunWorld world)
    {
        T Pick<T>(params T[] values)
        {
            return values[random.Next(maxValue: values.Length)];
        }

        long to = Start + Pick(values: [16, 1000]);
        LocomotionMotion[] slices = Slices(x: random.Next(minValue: -5000, maxValue: 5000), to: to,
                turn: Pick<decimal?>(values: [null, Start + ((to - Start) / 3m)]),
                velocities: (Pick(values: [0, 3, -3, 5, -1.65m]), Pick(values: [0, 0, 3])),
                jump: Pick<long?>(values: [null, null, Start - random.Next(maxValue: 700)]));
        decimal launched = Pick<decimal>(values: [Start - 400, Start - 0.5m, Start, Start + 5.25m]);
        decimal expires = Pick<decimal>(values: [launched + 4000, to - 3.5m]);
        bool ending = Pick(values: [false, true]);
        LocomotionMotion slice = slices[ending ? ^1 : 0];
        decimal speed = Pick(values: [25, -25, 12.5m, -40, slice.Velocity]);
        decimal shared = ending ? Math.Min(val1: to, val2: expires) : Math.Max(val1: Start, val2: launched);
        int? distance = Pick<int?>(values: [250, 251, 252, -250, -251, -252, null, null, null, null, null, null]);
        decimal body = world.Origin.X + slice.X + ((shared - slice.From) * slice.Velocity);
        decimal rise = Pick(values: [0, 0.5m, -0.5m]);
        decimal height = 100 + random.Next(minValue: -300, maxValue: 2300) - (rise * (shared - launched));
        var arrow = new ProjectileArrow(id: 1, sourceId: "survivor-01", hostile: false, damage: 1,
                launchedAt: launched, expiresAt: expires, position: (body - (speed * (shared - launched))
                        + (distance ?? random.Next(minValue: -4000, maxValue: 4000)), height),
                velocity: (speed, rise), aim: new CombatAim(x: 9, y: 0), gravity: Pick(values: [0, 0.0112m]));
        return (arrow, slices, to, distance);
    }

    /// <summary>Makes the motion of a body over the step, which can change its speed at one instant.</summary>
    private static LocomotionMotion[] Slices(decimal x, long to, decimal? turn,
            (decimal first, decimal second) velocities, long? jump)
    {
        if (turn is not { } at)
        {
            return [new LocomotionMotion(from: Start, to: to, x: x, velocity: velocities.first, jump: jump)];
        }

        return
        [
            new LocomotionMotion(from: Start, to: at, x: x, velocity: velocities.first, jump: jump),
            new LocomotionMotion(from: at, to: to, x: x + ((at - Start) * velocities.first),
                    velocity: velocities.second, jump: jump),
        ];
    }

    /// <summary>The rule of <see cref="RunTrajectoryContact.First"/> as it was before any skip.</summary>
    private static decimal? PlainContact(ProjectileArrow arrow, RunWorld world, LocomotionMotion[] slices,
            LocomotionSettings tuning, long to)
    {
        decimal ground = world.Origin.Y + world.GroundContactSubunits;
        decimal rise = 4 * tuning.JumpHeight * RunWorld.SubunitsPerUnit / tuning.JumpDuration;
        foreach (LocomotionMotion slice in slices)
        {
            decimal began = slice.Jump ?? slice.From;
            var feet = new Trajectory(start: began, position: (world.Origin.X + slice.X
                    - ((slice.From - began) * slice.Velocity), ground), velocity: (slice.Velocity,
                            slice.Jump is null ? 0 : rise),
                    acceleration: slice.Jump is null ? 0 : -2 * rise / tuning.JumpDuration);
            decimal from = Math.Max(val1: slice.From, val2: Math.Max(val1: Start, val2: arrow.LaunchedAt));
            decimal until = Math.Min(val1: slice.To, val2: Math.Min(val1: to, val2: arrow.ExpiresAt));
            if (arrow.Path.SeenFrom(body: feet).Enters(bounds: (-250, 0, 250, 2000), from: from, to: until) is { } at)
            {
                return at;
            }
        }

        return null;
    }

    /// <summary>
    /// Gives a step of 16 ms beside a crowd at a height of 11 u. The half width of its range is less than 5 u there, so
    /// it never touches the way.
    /// </summary>
    private static Func<bool> Resting(RunDefinitions definitions, long x)
    {
        RunWorld world = Crowd(x: x);
        return () => Walked(definitions: definitions, world: world, from: 0, velocity: 3, duration: 16).RestStartedAt
                == Rested(definitions: definitions);
    }

    /// <summary>Gives a route of 2 u beside the same crowd.</summary>
    private static Func<bool> Crossing(long x)
    {
        RunWorld world = Crowd(x: x);
        return () => RunCampSafety.RouteClear(world: world, from: 0, to: 2000);
    }

    /// <summary>Gives an arrow 5 u above the ground that flies from X 0 to 400, and a body that stands at X.</summary>
    private static Func<bool> Overflown(LocomotionSettings tuning, long x)
    {
        var arrow = new ProjectileArrow(id: 1, sourceId: "survivor-01", hostile: false, damage: 1, launchedAt: 0,
                expiresAt: 4000, position: (0, 5000), velocity: (25, 0), aim: new CombatAim(x: 9, y: 0),
                gravity: 0.0112m);
        LocomotionMotion[] slices = [new LocomotionMotion(from: 0, to: 16, x: x, velocity: 0, jump: null)];
        return () => RunTrajectoryContact.First(arrow: arrow, world: RunWorld.Foundation, slices: slices,
                tuning: tuning, from: 0, to: 16) is null;
    }

    private static RunWorld Crowd(long x)
    {
        return Crowded(world: RunWorld.Foundation, contacts: Enumerable.Range(start: 0, count: 1000).Select(
                selector: index => (x + index, 11_000L)));
    }

    /// <summary>Times the calls and checks that the crowd changes nothing.</summary>
    private static double Clocked(Func<bool> call, int calls)
    {
        bool free = true;
        long started = Stopwatch.GetTimestamp();
        for (int index = 0; index < calls; index++)
        {
            free &= call();
        }

        double cost = Stopwatch.GetElapsedTime(startingTimestamp: started).TotalMilliseconds;
        free.ShouldBeTrue();
        return cost;
    }
}
