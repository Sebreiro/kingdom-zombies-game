using System;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the dots of the path preview: they lie on the arrow's path and grow with the draw.</summary>
[Trait("Tier", "1")]
public sealed class ArrowTrailTests
{
    /// <summary>
    /// Every dot lies on the flight, evenly spaced, in front of the bow and before the mark on the ground.
    /// </summary>
    [Theory]
    [InlineData(9000, 1600, 1)]
    [InlineData(9000, 9000, 1)]
    [InlineData(-6000, 7000, 0.4)]
    [InlineData(4000, 9000, 0.7)]
    [InlineData(-4000, 0, 0.1)]
    public void Follow_Draw_PlacesEvenDotsOnThePath(int aimX, int aimY, double fraction)
    {
        var trail = new ArrowTrail();
        LocalDraw draw = Draw(aim: (aimX, aimY), fraction: fraction);
        trail.Follow(draw: draw, ground: 0);
        (double x, double y) velocity = ArrowPath.Launch(release: draw.Release, aim: draw.Aim, fraction: fraction)
                .ShouldNotBeNull();
        double end = ArrowPath.End(release: draw.Release, velocity: velocity, ground: 0);
        trail.Count.ShouldBeGreaterThan(expected: 1);
        for (int index = 0; index < trail.Count; index++)
        {
            (double x, double y, double share) = trail[index];
            (double x, double y) at = ArrowPath.At(release: draw.Release, velocity: velocity, age: share * end);
            x.ShouldBe(expected: at.x, tolerance: 0.001);
            y.ShouldBe(expected: at.y, tolerance: 0.001);
            (double x, double y) before = index == 0 ? draw.Release : (trail[index - 1].x, trail[index - 1].y);
            double wanted = index == 0 ? ArrowTrail.GapSubunits : ArrowTrail.SpacingSubunits;
            Distance(from: before, to: (x, y)).ShouldBe(expected: wanted, tolerance: wanted * 0.12);
        }

        (double x, double y) landing = trail.Landing.ShouldNotBeNull();
        landing.y.ShouldBe(expected: 0, tolerance: 0.001);
        Distance(from: (trail[trail.Count - 1].x, trail[trail.Count - 1].y), to: landing)
                .ShouldBeInRange(from: 200, to: 900);
    }

    /// <summary>The path grows with the draw.</summary>
    [Fact]
    public void Follow_StrongerDraw_ReachesFarther()
    {
        var trail = new ArrowTrail();
        double reach = 0;
        for (int step = 1; step <= 10; step++)
        {
            int count = trail.Count;
            trail.Follow(draw: Draw(aim: (9000, 4000), fraction: step / 10.0), ground: 0);
            trail.Count.ShouldBeGreaterThan(expected: count);
            double landing = trail.Landing.ShouldNotBeNull().x;
            landing.ShouldBeGreaterThan(expected: reach);
            reach = landing;
        }
    }

    /// <summary>No draw, a string that does not move yet and an aim at the bow show nothing.</summary>
    [Fact]
    public void Follow_NothingDrawn_IsEmpty()
    {
        var trail = new ArrowTrail();
        foreach (LocalDraw? draw in new[] { null, Draw(aim: (9000, 1600), fraction: 0),
            Draw(aim: (0, 1600), fraction: 1) })
        {
            trail.Follow(draw: Draw(aim: (9000, 1600), fraction: 1), ground: 0);
            trail.Count.ShouldBeGreaterThan(expected: 0);
            trail.Follow(draw: draw, ground: 0);
            (trail.Count, trail.Landing).ShouldBe(expected: (0, null));
        }
    }

    /// <summary>A shot straight up ends in the air: its dots go up and come back, without a landing.</summary>
    [Fact]
    public void Follow_StraightUp_HasNoLanding()
    {
        var trail = new ArrowTrail();
        trail.Follow(draw: Draw(aim: (0, 9000), fraction: 1), ground: 0);
        trail.Landing.ShouldBeNull();
        trail.Count.ShouldBeInRange(from: 40, to: ArrowTrail.Capacity);
        trail[trail.Count - 1].share.ShouldBeInRange(from: 0.95, to: 1);
    }

    /// <summary>The first part of the flight shows clearly, and the rest fades to a faint end.</summary>
    [Fact]
    public void Strength_Share_FadesTheEnd()
    {
        ArrowTrail.Strength(share: 0).ShouldBe(expected: 1);
        ArrowTrail.Strength(share: ArrowTrail.ClearShare).ShouldBe(expected: 1);
        ArrowTrail.Strength(share: 0.825).ShouldBe(expected: 0.6, tolerance: 0.0001);
        ArrowTrail.Strength(share: 1).ShouldBe(expected: ArrowTrail.FaintStrength, tolerance: 0.0001);
        ArrowTrail.ClearShare.ShouldBeInRange(from: 0.6, to: 0.75);
    }

    private static LocalDraw Draw((double x, double y) aim, double fraction)
    {
        return new LocalDraw { StartedAt = 0, Fraction = fraction, Release = (0, 1600), Aim = aim };
    }

    private static double Distance((double x, double y) from, (double x, double y) to)
    {
        return Math.Sqrt(d: (to.x - from.x) * (to.x - from.x) + (to.y - from.y) * (to.y - from.y));
    }
}
