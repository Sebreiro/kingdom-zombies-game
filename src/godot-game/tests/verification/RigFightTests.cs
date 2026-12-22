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
/// Verifies the blows of a rigged actor: which hand strikes, when the drawn blow lands, how a strike joins the legs,
/// and how a hit shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigFightTests
{
    /// <summary>
    /// Each hand strikes in the style of what it holds, weapons in both hands strike together, a free hand punches when
    /// no hand holds a usable weapon, and a hand that carries something else does not punch. The expected clips are
    /// separate arguments, because xUnit shortens a long one with a sign that a Windows console cannot list.
    /// </summary>
    [Theory]
    [InlineData("Empty", false, "Empty", false,
            "strike_right_punch_a", "strike_left_punch_a", "strike_right_punch_b", "strike_left_punch_b")]
    [InlineData("IT-03", false, "IT-05", false, "strike_both_thrust_swing", "strike_both_thrust_swing")]
    [InlineData("Empty", false, "IT-03", false, "strike_left_thrust_a", "strike_left_thrust_b", "strike_left_thrust_a")]
    [InlineData("IT-04", false, "Empty", false, "strike_right_swing_a", "strike_right_swing_b")]
    [InlineData("IT-06", false, "IT-08", false, "strike_right_swing_a", "strike_right_swing_b")]
    [InlineData("IT-06", true, "Empty", false, "strike_left_punch_a", "strike_left_punch_b")]
    [InlineData("IT-08", false, "Empty", false, "strike_left_punch_a", "strike_left_punch_b")]
    [InlineData("Empty", false, "IT-08", false, "strike_right_punch_a", "strike_right_punch_b")]
    [InlineData("IT-08", false, "IT-09", false, "strike_right_punch_a", "strike_right_punch_b")]
    public void Strike_ChoosesTheHand(string right, bool rightBroken, string left, bool leftBroken,
            params string[] expected)
    {
        string[] clips = [.. expected.Select(selector: (_, turn) => RigStrike.Choose(
                left: Layer(slot: "left", item: left, broken: leftBroken),
                right: Layer(slot: "right", item: right, broken: rightBroken), turn: turn).Clip)];
        clips.ShouldBe(expected: expected);
    }

    /// <summary>
    /// Fists take turns from one strike to the next. The hand follows from the public start of the strike alone, so an
    /// actor first seen in the middle of the fight shows the same hand.
    /// </summary>
    [Fact]
    public void Strike_AlternatesAndAgreesAfterALateJoin()
    {
        RigMotion early = Motion();
        var hands = new List<string?>();
        for (int strike = 0; strike < 6; strike++)
        {
            double at = 7000 + (strike * 705);
            List<RigFrame> frames = Play(motion: early, from: (long)at, until: (long)at + 690,
                    actor: _ => Actor(strike: (at, at + 700)));
            string? late = Motion().Advance(subject: Actor(strike: (at, at + 700)), elapsed: (long)at + 300,
                    cursor: null, work: null).Act;
            frames[^1].Act.ShouldBe(expected: late);
            hands.Add(item: late);
        }

        hands.Zip(second: hands.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.First != pair.Second);
        hands.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 4);
    }

    /// <summary>
    /// The host counts the hit at the start of the interval. The drawn blow starts with the arm drawn back, lands
    /// within 50 ms and uses the rest of the interval for the way back.
    /// </summary>
    [Theory]
    [InlineData(500)]
    [InlineData(1100)]
    public void Strike_LandsRightAfterTheHostHit(double span)
    {
        double contact = Facts().Swing;
        RigStrike.Seek(age: 0, span: span, contact: contact, second: null).ShouldBeInRange(from: 0.05, to: 0.1);
        RigStrike.Seek(age: 50, span: span, contact: contact, second: null).ShouldBe(expected: contact);
        RigStrike.Seek(age: span, span: span, contact: contact, second: null).ShouldBe(expected: 1);
        double[] seeks = [.. Enumerable.Range(start: 0, count: (int)span).Select(selector: age =>
                RigStrike.Seek(age: age, span: span, contact: contact, second: null))];
        seeks.Zip(second: seeks.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.Second >= pair.First);
    }

    /// <summary>Weapons in both hands land one after the other, both within the first fifth of a second.</summary>
    [Fact]
    public void Strike_BothHandsLandOneAfterTheOther()
    {
        RigStrike.Seek(age: 50, span: 1100, contact: 0.21, second: 0.49).ShouldBe(expected: 0.21);
        RigStrike.Seek(age: 190, span: 1100, contact: 0.21, second: 0.49).ShouldBe(expected: 0.49);
        RigStrike.Seek(age: 1100, span: 1100, contact: 0.21, second: 0.49).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A standing actor strikes with its whole body, and one that starts to walk keeps the same blow at the same point
    /// on the upper body while its legs come free.
    /// </summary>
    [Fact]
    public void Strike_KeepsItsBlowWhenTheActorStartsToWalk()
    {
        RigMotion motion = Motion();
        EquipmentProjectionLayer club = Layer(slot: "right", item: "IT-04");
        _ = Play(motion: motion, from: 0, until: 990, actor: _ => Actor(layers: [club]));
        List<RigFrame> standing = Play(motion: motion, from: 1000, until: 1200, step: 10,
                actor: _ => Actor(layers: [club], strike: (1000, 1900)));
        List<RigFrame> walking = Play(motion: motion, from: 1210, until: 1500, step: 10,
                actor: time => Actor(movement: "walk", x: 3 * (time - 1200), layers: [club], strike: (1000, 1900)));
        standing[4].UpperMix.ShouldBe(expected: 1);
        standing[4].FullMix.ShouldBe(expected: 1, customMessage: "the body is in the blow when it lands");
        walking.ShouldAllBe(elementPredicate: frame => frame.Act == standing[0].Act && frame.UpperMix == 1);
        walking[0].ActSeek.ShouldBeInRange(from: standing[^1].ActSeek, to: standing[^1].ActSeek + 0.02);
        walking[0].FullMix.ShouldBeInRange(from: 0.5, to: 0.95);
        walking[^1].FullMix.ShouldBe(expected: 0);
    }

    /// <summary>
    /// After a blow the actor holds its guard for about four seconds and then eases back to rest without a jump.
    /// </summary>
    [Fact]
    public void Guard_HoldsAfterABlow()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 1000, until: 1690, step: 10, actor: _ => Actor(strike: (1000, 1700)));
        List<RigFrame> after = Play(motion: motion, from: 1700, until: 8000, step: 10, actor: _ => Actor());
        after[300].IdleBlend.ShouldBe(expected: 1);
        after[^1].IdleBlend.ShouldBe(expected: 0);
        after.Zip(second: after.Skip(count: 1)).Max(selector: pair => Math.Abs(value: pair.Second.IdleBlend
                - pair.First.IdleBlend)).ShouldBeLessThan(expected: 0.1);
        after.FindIndex(match: frame => frame.IdleBlend < 1).ShouldBeInRange(from: 380, to: 410);
    }

    /// <summary>
    /// A hit shows as a short pulse with a painful face. It peaks just after the drawn blow of the attacker has landed.
    /// </summary>
    [Fact]
    public void Flinch_AnswersTheBlow()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 990, until: 1500, step: 1,
                actor: _ => Actor(flinchAt: 1000));
        int peak = frames.FindIndex(match: frame => frame.Flinch >= frames.Max(selector: other => other.Flinch));
        (peak - 10).ShouldBeInRange(from: (int)RigStrike.LeadMilliseconds, to: 90);
        frames[5].Flinch.ShouldBe(expected: 0);
        frames[peak].Expression.ShouldBe(expected: RigNames.Pain);
        frames[^1].Flinch.ShouldBe(expected: 0);
        frames[^1].IdleBlend.ShouldBeGreaterThan(expected: 0.9, customMessage: "a hit raises the guard");
    }

    /// <summary>A ranged strike without a bow spits, right at the start of its interval.</summary>
    [Fact]
    public void Spit_ShowsANaturalShot()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 1000, until: 2000, step: 10,
                actor: _ => Actor(hostile: true, strike: (1000, 4000), aim: (5000, 1000)));
        frames.ShouldAllBe(elementPredicate: frame => frame.Act == RigNames.Spit);
        frames[5].ActSeek.ShouldBe(expected: 0.6, tolerance: 0.001);
        frames[^1].ActSeek.ShouldBe(expected: 1);
    }
}
