using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Physics;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies how single things fall: what leaves a dead hand and what somebody drops.</summary>
[Trait("Tier", "1")]
public sealed class FallingThingTests
{
    /// <summary>
    /// Every thing comes to rest on the ground after a short time and lies flat: its lowest corners touch the ground,
    /// and none is in it. Only one in a thousand would stop on a corner if nothing prevented it, so there are many.
    /// </summary>
    [Fact]
    public void Fall_AnyThing_LiesFlatOnTheGround()
    {
        var random = new Random(Seed: 11);
        var things = new (int count, ImmutableArray<(double x, double y)> box, FallingThing thing)[6000];
        for (int count = 0; count < things.Length; count++)
        {
            ImmutableArray<(double x, double y)> box = Box(width: 6 + (random.NextDouble() * 120),
                    height: 6 + (random.NextDouble() * 30));
            things[count] = (count, box, new FallingThing(outline: box, x: 0, y: -20 - (random.NextDouble() * 160),
                    angle: random.NextDouble() * 6, speed: ((random.NextDouble() - 0.5) * 500,
                            (random.NextDouble() - 0.7) * 300), spin: (random.NextDouble() - 0.5) * 16, ground: 0));
        }

        things.AsParallel().ForAll(action: row =>
        {
            row.thing.Settle();
            double[] heights = [.. row.box.Select(selector: corner => -At(thing: row.thing, corner: corner))];
            heights.Min().ShouldBe(expected: 0, tolerance: 0.01, customMessage: "thing " + row.count);
            heights.Order().ElementAt(index: 1).ShouldBeLessThan(expected: 3, customMessage: "thing " + row.count);
        });
    }

    /// <summary>After the end nothing moves any more.</summary>
    [Fact]
    public void Fall_Stopped_StaysAsItIs()
    {
        var thing = new FallingThing(outline: Box(width: 40, height: 12), x: 5, y: -90, angle: 1, speed: (30, 0),
                spin: 3, ground: 0);
        for (int frame = 0; frame < 60 * 5; frame++)
        {
            thing.Advance(seconds: 1 / 60.0);
        }

        thing.Stopped.ShouldBeTrue();
        ((double x, double y) place, double angle) = (thing.Place, thing.Angle);
        thing.Advance(seconds: 3);
        (thing.Place, thing.Angle).ShouldBe(expected: (place, angle));
    }

    /// <summary>The outline leaves out what is inside, and a coarse one keeps the far corners.</summary>
    [Fact]
    public void Outline_KeepsTheCorners()
    {
        ImmutableArray<(double x, double y)> around = Outline.Around(points:
        [
            (0, 0), (10, 0), (10, 10), (0, 10), (5, 5), (5, 0), (3, 7),
        ]);
        around.Order().ShouldBe(expected: [(0, 0), (0, 10), (10, 0), (10, 10)]);
        ImmutableArray<(double x, double y)> round = Outline.Around(points: Enumerable.Range(start: 0, count: 90)
                .Select(selector: step => step * Math.PI / 45)
                .Select(selector: turn => (50 * Math.Cos(d: turn), 20 * Math.Sin(a: turn))));
        ImmutableArray<(double x, double y)> coarse = Outline.Coarse(corners: round, most: 10);
        coarse.Length.ShouldBe(expected: 10);
        coarse.Max(selector: corner => corner.x).ShouldBeGreaterThan(expected: 45);
        coarse.Max(selector: corner => corner.y).ShouldBeGreaterThan(expected: 17);
        Outline.Coarse(corners: around, most: 10).ShouldBe(expected: around);
    }

    private static ImmutableArray<(double x, double y)> Box(double width, double height)
    {
        return [(0, 0), (width, 0), (width, height), (0, height)];
    }

    private static double At(FallingThing thing, (double x, double y) corner)
    {
        return thing.Place.y + (corner.x * Math.Sin(a: thing.Angle)) + (corner.y * Math.Cos(d: thing.Angle));
    }
}
