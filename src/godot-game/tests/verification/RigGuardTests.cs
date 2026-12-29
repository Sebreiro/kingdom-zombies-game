using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the raised shield of a rigged actor: which hand shows it, how it comes up and sinks, and that the legs and
/// the other arm go on.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigGuardTests
{
    /// <summary>Only a hand that holds a usable shield raises it, whatever the character wants.</summary>
    [Theory]
    [InlineData(Shield, false, "Empty", false, 1, 0)]
    [InlineData("Empty", false, Shield, false, 0, 1)]
    [InlineData(Shield, false, Shield, false, 1, 1)]
    [InlineData(Shield, true, Shield, false, 0, 1)]
    [InlineData("IT-04", false, "IT-26", false, 0, 0)]
    public void Guard_NeedsAUsableShield(string left, bool leftBroken, string right, bool rightBroken,
            double leftUp, double rightUp)
    {
        RigFrame frame = Motion().Advance(subject: Actor(shields: (true, true), layers: [
            Layer(slot: "left", item: left, broken: leftBroken),
            Layer(slot: "right", item: right, broken: rightBroken)]), elapsed: 1000, cursor: null, work: null);
        (frame.GuardLeft, frame.GuardRight).ShouldBe(expected: (leftUp, rightUp));
    }

    /// <summary>
    /// A shield comes up and sinks without a jump, each hand on its own, and an actor that is first seen with a raised
    /// shield has it up at once.
    /// </summary>
    [Fact]
    public void Guard_BlendsInAndOut()
    {
        RigMotion motion = Motion();
        List<RigFrame> frames = Play(motion: motion, from: 1000, until: 1600, step: 10, actor: at => Holder(
                left: at is >= 1100 and < 1300, right: false));
        frames.ShouldAllBe(elementPredicate: frame => frame.GuardRight == 0);
        frames[9].GuardLeft.ShouldBe(expected: 0);
        frames[10].GuardLeft.ShouldBeInRange(from: 0.01, to: 0.2);
        frames[22].GuardLeft.ShouldBe(expected: 1);
        frames[30].GuardLeft.ShouldBeInRange(from: 0.8, to: 0.99);
        frames[^1].GuardLeft.ShouldBe(expected: 0);
        frames.Zip(second: frames.Skip(count: 1)).ShouldAllBe(elementPredicate: pair =>
                Math.Abs(value: pair.Second.GuardLeft - pair.First.GuardLeft) < 0.1);
        Motion().Advance(subject: Holder(left: true, right: false), elapsed: 1200, cursor: null, work: null)
                .GuardLeft.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The legs walk on under a raised shield, and the free hand strikes beside it. A standing actor does not fidget
    /// while its shield is up.
    /// </summary>
    [Fact]
    public void Guard_LeavesTheLegsAndTheOtherArm()
    {
        List<RigFrame> plain = Walk(up: false);
        List<RigFrame> guarded = Walk(up: true);
        guarded.Select(selector: frame => (frame.Loco, frame.LocoSeek, frame.GaitBlend)).ShouldBe(
                expected: plain.Select(selector: frame => (frame.Loco, frame.LocoSeek, frame.GaitBlend)));
        guarded[^1].GuardLeft.ShouldBe(expected: 1);
        EquipmentProjectionLayer club = Layer(slot: "right", item: "IT-04");
        RigFrame blow = Play(motion: Motion(), from: 1000, until: 1300, actor: _ => Actor(shields: (true, false),
                layers: [Layer(slot: "left", item: Shield), club], strike: (1000, 1700), hand: ("right", 1)))[^1];
        (blow.Act, blow.UpperMix, blow.GuardLeft, blow.GuardRight).ShouldBe(
                expected: ("strike_right_swing_a", 1, 1, 0));
        Play(motion: Motion(), from: 0, until: 60_000, step: 50, actor: _ => Holder(left: true, right: false))
                .ShouldAllBe(elementPredicate: frame => frame.Fidget == null);
        Play(motion: Motion(), from: 0, until: 60_000, step: 50, actor: _ => Holder(left: false, right: false))
                .ShouldContain(elementPredicate: frame => frame.Fidget != null);
    }

    /// <summary>
    /// An action that puts the shield away takes the guard down, and the shield comes up again after it.
    /// </summary>
    [Fact]
    public void Guard_MakesWayForAnActionThatPutsTheShieldAway()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 1000, until: 3000, step: 10, actor: at => Actor(
                layers: [Layer(slot: "right", item: Shield)], shields: (false, true),
                eatAt: at is >= 1500 and < 2500 ? 1500 : null));
        frames[40].GuardRight.ShouldBe(expected: 1);
        frames[100].HideRight.ShouldBeTrue();
        frames[100].GuardRight.ShouldBe(expected: 0);
        frames[^1].GuardRight.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The stance of a fight lifts both hands. An actor with a shield takes it only while that shield is up, so a
    /// shield that is down or broken never looks raised, and an actor without a shield stands on guard as before.
    /// </summary>
    [Theory]
    [InlineData(Shield, true, false, 1)]
    [InlineData(Shield, false, false, 0)]
    [InlineData(Shield, true, true, 0)]
    [InlineData("IT-04", false, false, 1)]
    public void Stance_OfAFight_NeedsTheShieldUp(string held, bool up, bool broken, double stance)
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 990, until: 1500, step: 1, actor: _ => Actor(
                flinchAt: 1000, layers: [Layer(slot: "left", item: held, broken: broken)], shields: (up, false)));
        frames[^1].IdleBlend.ShouldBe(expected: stance, tolerance: 0.1);
        frames[^1].GuardLeft.ShouldBe(expected: held is Shield && up && !broken ? 1 : 0);
    }

    /// <summary>A shield that sinks takes the stance of the fight with it, without a jump.</summary>
    [Fact]
    public void Stance_OfAFight_EndsWhenTheShieldSinks()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 990, until: 2500, step: 10, actor: at => Actor(
                flinchAt: 1000, layers: [Layer(slot: "left", item: Shield)], shields: (at < 1500, false)));
        frames[50].IdleBlend.ShouldBeGreaterThan(expected: 0.9);
        frames[^1].IdleBlend.ShouldBe(expected: 0);
        frames.Zip(second: frames.Skip(count: 1)).ShouldAllBe(elementPredicate: pair =>
                Math.Abs(value: pair.Second.IdleBlend - pair.First.IdleBlend) < 0.1);
    }

    /// <summary>A subject that is moved for the picture keeps its raised shields.</summary>
    [Fact]
    public void Moved_KeepsTheShields()
    {
        EquipmentProjectionSubject moved = Holder(left: true, right: false).Moved(at: (4, 0));
        (moved.LeftShieldUp, moved.RightShieldUp).ShouldBe(expected: (true, false));
    }

    private const string Shield = "IT-31";

    private static EquipmentProjectionSubject Holder(bool left, bool right)
    {
        return Actor(layers: [Layer(slot: "left", item: Shield), Layer(slot: "right", item: Shield)],
                shields: (left, right));
    }

    private static List<RigFrame> Walk(bool up)
    {
        return Play(motion: Motion(), from: 0, until: 1200, actor: at => Actor(movement: "walk", x: at * 0.0015,
                layers: [Layer(slot: "left", item: Shield)], shields: (up, false)));
    }
}
