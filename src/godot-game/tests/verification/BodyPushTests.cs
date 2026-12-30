using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigFightSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies that a pushed body is drawn on its way instead of at its end.</summary>
[Trait("Tier", "1")]
public sealed class BodyPushTests
{
    /// <summary>
    /// The host moves the body at once. The drawn one leaves its old place with the drawn blow, only goes forward, and
    /// arrives after about a tenth of a second.
    /// </summary>
    [Theory]
    [InlineData(1, -800)]
    [InlineData(-1, 800)]
    public void Push_IsDrawnAsAWay(int side, int end)
    {
        var push = new BodyPush();
        double[] places = [.. Enumerable.Range(start: 0, count: 20).Select(selector: step => Draw(push: push,
                elapsed: Start + (step * 10), actor: Fighter(x: end, hit: Hit(side: side, push: 8))).At.x)];
        places[0].ShouldBe(expected: 0, tolerance: 0.001);
        places[2].ShouldBe(expected: 0, tolerance: 0.001);
        places[7].ShouldBeInRange(from: System.Math.Min(val1: 0, val2: end), to: System.Math.Max(val1: 0, val2: end));
        places.Select(selector: System.Math.Abs).ShouldBeInOrder();
        places[14].ShouldBe(expected: end, tolerance: 0.001);
        places[19].ShouldBe(expected: end);
    }

    /// <summary>The feet do not walk the way of a push: the drawn state tells the legs how far it went.</summary>
    [Fact]
    public void Push_TellsTheLegsItsWay()
    {
        var push = new BodyPush();
        double driven = Enumerable.Range(start: 0, count: 20).Sum(selector: step => Draw(push: push,
                elapsed: Start + (step * 10), actor: Fighter(x: -800, hit: Hit(push: 8))).Driven);
        driven.ShouldBe(expected: -800, tolerance: 0.001);
    }

    /// <summary>A second push on the way goes on from the place that shows.</summary>
    [Fact]
    public void Push_OnTheWay_DoesNotJump()
    {
        var push = new BodyPush();
        double before = Draw(push: push, elapsed: Start, actor: Fighter(x: -800, hit: Hit(push: 8))).At.x;
        before = Draw(push: push, elapsed: Start + 60, actor: Fighter(x: -800, hit: Hit(push: 8))).At.x;
        double after = Draw(push: push, elapsed: Start + 60, actor: Fighter(x: -1600, hit: Hit(push: 8, number: 2,
                at: Start + 60))).At.x;
        after.ShouldBe(expected: before, tolerance: 0.001);
    }

    /// <summary>
    /// A hit that pushes nobody does not end the way of the push before it: the body goes on to the same end, and the
    /// legs hear of all of it. After the way the state passes unchanged again.
    /// </summary>
    [Fact]
    public void Push_ThenAHitWithoutOne_GoesOn()
    {
        var push = new BodyPush();
        var calm = new BodyPush();
        double driven = 0;
        for (int step = 0; step < 20; step++)
        {
            long time = Start + (step * 10);
            EquipmentProjectionSubject drawn = Draw(push: push, elapsed: time, actor: Fighter(x: -800,
                    hit: step < 6 ? Hit(push: 8) : Hit(kind: "thrust", number: 2, at: Start + 60)));
            drawn.At.x.ShouldBe(expected: Draw(push: calm, elapsed: time, actor: Fighter(x: -800,
                    hit: Hit(push: 8))).At.x, tolerance: 0.001);
            driven += drawn.Driven;
        }

        driven.ShouldBe(expected: -800, tolerance: 0.001);
        EquipmentProjectionFrame over = Frame(elapsed: Start + 200, actor: Fighter(x: -800, hit: Hit(kind: "thrust",
                number: 2, at: Start + 60)));
        push.Follow(frame: over).ShouldBeSameAs(expected: over);
    }

    /// <summary>A state without a push is the very same object, so a crowd at peace costs nothing.</summary>
    [Fact]
    public void Peace_CostsNothing()
    {
        EquipmentProjectionFrame frame = Frame(elapsed: Start, actor: Fighter(hit: Hit()));
        new BodyPush().Follow(frame: frame).ShouldBeSameAs(expected: frame);
    }

    private static EquipmentProjectionSubject Draw(BodyPush push, long elapsed, EquipmentProjectionSubject actor)
    {
        return push.Follow(frame: Frame(elapsed: elapsed, actor: actor)).Actors[0];
    }

    private static EquipmentProjectionFrame Frame(long elapsed, EquipmentProjectionSubject actor)
    {
        return new EquipmentProjectionFrame(revision: 1, elapsed: elapsed, origin: 0, ground: 0, actors: [actor],
                corpses: [], arrows: []);
    }
}
