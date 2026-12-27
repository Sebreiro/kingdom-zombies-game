using System;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies with which push the body of a character begins to fall.</summary>
[Trait("Tier", "1")]
public sealed class DeathBlowTests
{
    /// <summary>
    /// A body falls away from the one who struck it, to whichever side it looks. The push is given in the direction in
    /// which it looks, so a blow from the front tips it back.
    /// </summary>
    [Theory]
    [InlineData(1, 1000, -1)]
    [InlineData(1, -1000, 1)]
    [InlineData(-1, 1000, 1)]
    [InlineData(-1, -1000, -1)]
    public void Push_AStriker_TipsTheBodyAway(int facing, double striker, int expected)
    {
        FallPush push = Push(facing: facing, actors: [Actor(id: "far", x: 3000, strikeAt: 4900),
            Actor(id: "near", x: striker, strikeAt: 4600)]);
        (push.Tip * expected).ShouldBeInRange(from: 1.5, to: 3);
        push.Forward.ShouldBe(expected: 0);
    }

    /// <summary>An arrow that hit the body at its death counts more than somebody who strikes beside it.</summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, -1)]
    public void Push_AnArrow_TipsTheBodyInItsDirection(int facing, int expected)
    {
        FallPush push = Push(facing: facing, actors: [Actor(id: "near", x: 1000, strikeAt: 4900)],
                impacts: [Impact(target: "survivor-02", time: 4950, velocity: 9)]);
        (push.Tip * expected).ShouldBeInRange(from: 1.2, to: 2.2);
        FallPush other = Push(facing: facing, actors: [Actor(id: "near", x: 1000, strikeAt: 4900)],
                impacts: [Impact(target: "survivor-03", time: 4950, velocity: 9),
                    Impact(target: "survivor-02", time: 1000, velocity: 9)]);
        (other.Tip * expected).ShouldBeLessThan(expected: 0);
    }

    /// <summary>
    /// Someone who runs flies on in the same direction, and a blow from behind tips it less than one from the front.
    /// </summary>
    [Fact]
    public void Push_ARunner_FliesOnAndIsTippedLess()
    {
        FallPush behind = Push(facing: 1, actors: [Actor(id: "near", x: -1000, strikeAt: 4900)], way: (2.5, 0));
        FallPush front = Push(facing: 1, actors: [Actor(id: "near", x: 1000, strikeAt: 4900)], way: (2.5, 0));
        behind.Forward.ShouldBeGreaterThan(expected: 0);
        front.Forward.ShouldBe(expected: behind.Forward);
        behind.Tip.ShouldBeInRange(from: 0.5, to: -front.Tip - 0.1);
        FallPush fast = Push(facing: -1, actors: [], way: (9, 9));
        (fast.Forward, fast.Down).ShouldBe(expected: (-340, -340));
    }

    /// <summary>Without a blow the body sinks down with little force, always in the same way.</summary>
    [Fact]
    public void Push_NobodyNear_IsWeak()
    {
        EquipmentProjectionSubject[] others = [Actor(id: "old", x: 1000, strikeAt: 1000),
            Actor(id: "far", x: 9000, strikeAt: 4900), Actor(id: "later", x: 1000, strikeAt: 5100),
            Actor(id: "friend", x: 1000, strikeAt: 4900, hostile: false)];
        FallPush push = Push(facing: 1, actors: others);
        Math.Abs(value: push.Tip).ShouldBeInRange(from: 1, to: 1.6);
        Push(facing: 1, actors: others).ShouldBe(expected: push);
    }

    private static FallPush Push(int facing, EquipmentProjectionSubject[] actors,
            EquipmentProjectionImpact[]? impacts = null, (double x, double y) way = default)
    {
        var body = new EquipmentProjectionSubject(id: "corpse-2", body: "CH-01", at: (0, 0), facing: facing,
                layers: [], crowned: false, hostile: false, movement: "idle", diedAt: 5000)
        { Survivor = "survivor-02" };
        var frame = new EquipmentProjectionFrame(revision: 1, elapsed: 5000, origin: 0, ground: 0,
                actors: [.. actors], corpses: [body], arrows: [], impacts: [.. impacts ?? []]);
        return DeathBlow.Push(body: body, frame: frame, way: way, offset: 0.3);
    }

    private static EquipmentProjectionSubject Actor(string id, double x, double strikeAt, bool hostile = true)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-02", at: (x, 0), facing: 1, layers: [],
                crowned: false, hostile: hostile, movement: "idle", strikeAt: strikeAt);
    }

    private static EquipmentProjectionImpact Impact(string target, double time, double velocity)
    {
        return new EquipmentProjectionImpact(id: 1, at: (0, 0), velocity: (velocity, 0), kind: "actor",
                target: target, time: time);
    }
}
