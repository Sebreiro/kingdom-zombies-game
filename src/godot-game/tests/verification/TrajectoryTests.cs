using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Combat;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the exact contacts of a falling arrow and the launch directions that meet a target.</summary>
[Trait("Tier", "1")]
public sealed class TrajectoryTests
{
    /// <summary>A level shot from the release height reaches the ground after the free fall time.</summary>
    [Fact]
    public void Enters_LevelShot_MeetsTheGroundAfterTheFreeFall()
    {
        Trajectory level = Arrow(y: 1600, across: 25, up: 0);
        decimal ground = level.Enters(bounds: (-Far, -Far, Far, 0), from: 0, to: 4000).ShouldNotBeNull();
        ground.ShouldBe(expected: (decimal)Math.Sqrt(d: 1600 / 0.0056), tolerance: Tolerance);
        level.At(now: ground).y.ShouldBe(expected: 0, tolerance: 0.0001m);
        level.VelocityAt(now: ground).ShouldBe(expected: (25m, -Gravity * ground));
        level.Enters(bounds: (-Far, -Far, Far, 0), from: 0, to: 534).ShouldBeNull();
    }

    /// <summary>An arrow that falls onto a wide box meets its top, not its side.</summary>
    [Fact]
    public void Enters_BoxBelow_MeetsTheTop()
    {
        Trajectory falling = Arrow(y: 5000, across: 10, up: 0);
        falling.Enters(bounds: (0, 0, 20000, 2000), from: 0, to: 4000).ShouldNotBeNull()
                .ShouldBe(expected: (decimal)Math.Sqrt(d: 3000 / 0.0056), tolerance: Tolerance);
    }

    /// <summary>The top of the arc is a contact inside a box, and a box just above it is missed.</summary>
    [Fact]
    public void Enters_BoxAtTheApex_IsMetOnlyWhenTheArcReachesIt()
    {
        Trajectory arc = Arrow(y: 0, across: 10, up: 10);
        decimal apex = 100 / (2 * Gravity);
        arc.Enters(bounds: (-Far, 4000, Far, 9000), from: 0, to: 4000).ShouldNotBeNull().ShouldBe(
                expected: (decimal)((10 - Math.Sqrt(d: 100 - 2 * 0.0112 * 4000)) / 0.0112), tolerance: Tolerance);
        arc.Enters(bounds: (8900, apex - 1, 8950, 9000), from: 0, to: 4000).ShouldBe(expected: 890);
        arc.Enters(bounds: (-Far, apex + 0.001m, Far, 9000), from: 0, to: 4000).ShouldBeNull();
        arc.Enters(bounds: (8900, 0, 8950, 4000), from: 0, to: 4000).ShouldBeNull();
    }

    /// <summary>A straight motion meets a box side at the exact decimal time and keeps closed ends.</summary>
    [Fact]
    public void Enters_WithoutGravity_IsExactAndClosed()
    {
        var level = new Trajectory(start: 100, position: (-8000, 1600), velocity: (25, 0), acceleration: 0);
        level.Enters(bounds: (-5250, 0, -4750, 2000), from: 100, to: 300).ShouldBe(expected: 210);
        level.Enters(bounds: (-5250, 0, -4750, 2000), from: 100, to: 210).ShouldBe(expected: 210);
        level.Enters(bounds: (-5250, 0, -4750, 2000), from: 100, to: 209).ShouldBeNull();
        level.Enters(bounds: (-5250, 0, -4750, 2000), from: 230, to: 300).ShouldBe(expected: 230);
        level.Enters(bounds: (-5250, 1600, -4750, 2000), from: 100, to: 300).ShouldBe(expected: 210);
        level.Enters(bounds: (-5250, 1601, -4750, 2000), from: 100, to: 300).ShouldBeNull();
    }

    /// <summary>
    /// A box is met at the first of many small samples that lies inside it, wherever the box stands, and a split of
    /// the interval at any moment finds the same time.
    /// </summary>
    [Fact]
    public void Enters_ManyBoxes_AgreesWithSamplesAndSplits()
    {
        int met = 0;
        foreach (Trajectory arrow in Arrows())
        {
            foreach ((decimal left, decimal bottom, decimal right, decimal top) box in Boxes())
            {
                decimal? whole = arrow.Enters(bounds: box, from: 0, to: 1500);
                decimal? sampled = Sample(arrow: arrow, box: box);
                if (sampled is { } inside)
                {
                    whole.ShouldNotBeNull().ShouldBeInRange(from: Math.Max(val1: 0, val2: inside - 1), to: inside);
                    met++;
                }

                foreach (decimal split in new[] { 0, 333, 750, 1499.5m })
                {
                    (arrow.Enters(bounds: box, from: 0, to: split) ?? arrow.Enters(bounds: box, from: split, to: 1500))
                            .ShouldBe(expected: whole);
                }
            }
        }

        met.ShouldBeGreaterThan(expected: 20);
    }

    /// <summary>An arrow seen from a jumping body meets it where the two real motions meet.</summary>
    [Fact]
    public void SeenFrom_JumpingBody_DescribesTheDistanceOfBoth()
    {
        Trajectory arrow = Arrow(y: 1600, across: 25, up: 2);
        var body = new Trajectory(start: -150, position: (9000, 0), velocity: (-3, 7.5m), acceleration: -0.01875m);
        Trajectory seen = arrow.SeenFrom(body: body);
        foreach (decimal now in new[] { 0, 100, 333.25m })
        {
            (decimal x, decimal y) = seen.At(now: now);
            x.ShouldBe(expected: arrow.At(now: now).x - body.At(now: now).x, tolerance: Tolerance);
            y.ShouldBe(expected: arrow.At(now: now).y - body.At(now: now).y, tolerance: Tolerance);
        }
    }

    /// <summary>
    /// A motion with almost no speed or almost no fall has no contact far away and no error, for boxes of every size.
    /// Before and after the smallest numbers it finds the same contacts as a motion without this speed or fall.
    /// </summary>
    [Fact]
    public void Enters_AlmostNoSpeedOrFall_StaysInRange()
    {
        decimal[] small = [0, 1e-28m, -1e-28m, 1e-19m, -1e-19m, 1e-15m, -1e-15m];
        decimal[] large = [25, -25, 1_000_100_000, -1_000_100_000];
        (decimal left, decimal bottom, decimal right, decimal top)[] boxes =
        [
            (-Endless, -Endless, Endless, 0), (-250, 0, 250, 2000), (400, 0, 900, 5000), (-900, -5000, -400, 0),
            (-Endless, 9000, Endless, Endless),
        ];
        foreach (decimal fall in new[] { 0, -1e-28m, -1e-15m, -Gravity, -1 })
        {
            foreach ((decimal across, decimal up) in small.Concat(second: large).SelectMany(collectionSelector: _ =>
                    small.Concat(second: large), resultSelector: (across, up) => (across, up)))
            {
                var path = new Trajectory(start: 1000, position: (0, 1600), velocity: (across, up),
                        acceleration: fall);
                var plain = new Trajectory(start: 1000, position: (0, 1600), velocity: (Plain(value: across),
                        Plain(value: up)), acceleration: Plain(value: fall));
                foreach ((decimal left, decimal bottom, decimal right, decimal top) box in boxes)
                {
                    path.Enters(bounds: box, from: 1000, to: 601_000).ShouldBe(expected: plain.Enters(bounds: box,
                            from: 1000, to: 601_000), customMessage: $"{across} {up} {fall} {box}");
                }
            }
        }
    }

    /// <summary>
    /// A shot almost straight up or down flies straight, and a far aim still gives a velocity of the full speed. So no
    /// launch makes a speed along the ground that is smaller than anybody could see.
    /// </summary>
    [Fact]
    public void Launch_AlmostVertical_IsStraight()
    {
        foreach (decimal offset in new[] { 1e-28m, 1e-15m, 1e-10m })
        {
            foreach (decimal height in new[] { -1600, 9000, 1_000_000_000 })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    ArrowLaunch.Arc(origin: (0, 1600), target: (side * offset, 1600 + height), speed: 25,
                            gravity: Gravity).ShouldBe(expected: (0, 25 * Math.Sign(value: height)));
                }
            }
        }

        ArrowLaunch.Arc(origin: (0, 1600), target: (0.0009m, 1500), speed: 25, gravity: Gravity).ShouldBe(expected:
                ArrowLaunch.Straight(origin: (0, 1600), aim: (0.0009m, 1500), speed: 25));
        ArrowLaunch.Straight(origin: (0, 0), aim: (0.5m, 1_000_000_000), speed: 25).ShouldBe(expected: (0, 25));
        ArrowLaunch.Straight(origin: (0, 0), aim: (-1_000_000_000, -0.5m), speed: 25).ShouldBe(expected: (-25, 0));
        (decimal x, decimal y) = ArrowLaunch.Straight(origin: (0, 0), aim: (2, 1_000_000_000), speed: 25)
                .ShouldNotBeNull();
        x.ShouldBe(expected: 0.00000005m, tolerance: 0.0000000000001m);
        y.ShouldBe(expected: 25, tolerance: Tolerance);
        (decimal x, decimal y) near = ArrowLaunch.Arc(origin: (0, 1600), target: (0.001m, 1500), speed: 25,
                gravity: Gravity).ShouldNotBeNull();
        near.x.ShouldBe(expected: 0.00025m, tolerance: Tolerance);
        near.y.ShouldBe(expected: -25, tolerance: Tolerance);
    }

    /// <summary>
    /// The arc passes its target from any height. Of the two launch slopes that do, whose mean is v²/(g·d), it is the
    /// lower one.
    /// </summary>
    [Fact]
    public void Arc_ReachableTarget_PassesIt()
    {
        foreach (decimal distance in new[] { 300, 1500, 12000, 20000, 28000, 50000 })
        {
            foreach (decimal height in new[] { -7000, -1600, -600, 0, 1500 })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    (decimal x, decimal y) = ArrowLaunch.Arc(origin: (500, 7000), target: (500 + side * distance,
                            7000 + height), speed: 25, gravity: Gravity).ShouldNotBeNull();
                    var arrow = new Trajectory(start: 0, position: (500, 7000), velocity: (x, y),
                            acceleration: -Gravity);
                    arrow.At(now: side * distance / x).y.ShouldBe(expected: 7000 + height, tolerance: Tolerance);
                    (x * x + y * y).ShouldBe(expected: 625, tolerance: Tolerance);
                    Math.Sign(value: x).ShouldBe(expected: side);
                    (y / Math.Abs(value: x)).ShouldBeLessThanOrEqualTo(expected: 625 / (Gravity * distance));
                }
            }
        }
    }

    /// <summary>A target out of reach gets the 45 degree shot, and a target straight above a straight shot.</summary>
    [Fact]
    public void Arc_UnreachableOrVerticalTarget_FallsBack()
    {
        (decimal x, decimal y) = ArrowLaunch.Arc(origin: (0, 1600), target: (-90000, 1600), speed: 25,
                gravity: Gravity).ShouldNotBeNull();
        y.ShouldBe(expected: -x);
        (x * x + y * y).ShouldBe(expected: 625, tolerance: Tolerance);
        ArrowLaunch.Arc(origin: (0, 1600), target: (0, 9000), speed: 25, gravity: Gravity).ShouldBe(expected: (0, 25));
        ArrowLaunch.Arc(origin: (0, 1600), target: (0, 100), speed: 25, gravity: Gravity).ShouldBe(expected: (0, -25));
        ArrowLaunch.Arc(origin: (0, 1600), target: (0, 1600), speed: 25, gravity: Gravity).ShouldBeNull();
        ArrowLaunch.Straight(origin: (0, 1600), aim: (0, 1600), speed: 25).ShouldBeNull();
        ArrowLaunch.Straight(origin: (0, 1600), aim: (900, 1600), speed: 7.5m).ShouldBe(expected: (7.5m, 0));
    }

    /// <summary>The speed grows evenly from 30 % at the start to 100 % after 0.8 seconds.</summary>
    [Theory]
    [InlineData(-200, 0.3)]
    [InlineData(0, 0.3)]
    [InlineData(200, 0.475)]
    [InlineData(400, 0.65)]
    [InlineData(800, 1)]
    [InlineData(5000, 1)]
    public void SpeedShare_ElapsedDraw_GrowsFromMinimumToFull(double elapsed, double share)
    {
        var rule = new BowDrawDefinition(duration: 800, minimumSpeed: 0.3m, recovery: 0.5m);
        rule.SpeedShare(elapsed: (decimal)elapsed).ShouldBe(expected: (decimal)share);
    }

    private const decimal Gravity = 0.0112m;
    private const decimal Far = 1_000_000_000;
    private const decimal Tolerance = 0.000001m;

    /// <summary>The half width of the open ground in the flight rules.</summary>
    private const decimal Endless = 1_000_000_000_000;

    /// <summary>Gives 0 for a value that changes nothing within the longest flight.</summary>
    private static decimal Plain(decimal value)
    {
        return Math.Abs(value: value) < 1e-14m ? 0 : value;
    }

    private static Trajectory Arrow(decimal y, decimal across, decimal up)
    {
        return new Trajectory(start: 0, position: (0, y), velocity: (across, up), acceleration: -Gravity);
    }

    private static IEnumerable<Trajectory> Arrows()
    {
        foreach (decimal across in new[] { -12.5m, 0, 7.5m, 25 })
        {
            foreach (decimal up in new[] { -10, 0, 3.3m, 12 })
            {
                yield return Arrow(y: 1600, across: across, up: up);
            }
        }
    }

    private static IEnumerable<(decimal left, decimal bottom, decimal right, decimal top)> Boxes()
    {
        foreach (decimal left in new[] { -9000, -200, 2750, 7777.7m })
        {
            foreach (decimal bottom in new[] { -3000, 0, 1700, 6000 })
            {
                yield return (left, bottom, left + 500, bottom + 2000);
                yield return (left, bottom, left + 6000, bottom + 300);
            }
        }
    }

    private static decimal? Sample(Trajectory arrow,
            (decimal left, decimal bottom, decimal right, decimal top) box)
    {
        for (decimal now = 0; now <= 1500; now++)
        {
            (decimal x, decimal y) = arrow.At(now: now);
            if (x >= box.left && x <= box.right && y >= box.bottom && y <= box.top)
            {
                return now;
            }
        }

        return null;
    }
}
