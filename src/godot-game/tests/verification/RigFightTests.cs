using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;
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
    [InlineData("IT-25", false, "Empty", false, "strike_right_swing_a", "strike_right_swing_b")]
    [InlineData("Empty", false, "IT-26", false, "strike_left_swing_a", "strike_left_swing_b", "strike_left_swing_a")]
    [InlineData("IT-25", false, "IT-26", false, "strike_both_swing_swing", "strike_both_swing_swing")]
    [InlineData("IT-26", false, "IT-03", false, "strike_both_swing_thrust", "strike_both_swing_thrust")]
    [InlineData("IT-26", true, "Empty", false, "strike_left_punch_a", "strike_left_punch_b")]
    [InlineData("IT-06", true, "Empty", false, "strike_left_punch_a", "strike_left_punch_b")]
    [InlineData("IT-08", false, "Empty", false, "strike_left_punch_a", "strike_left_punch_b")]
    [InlineData("Empty", false, "IT-08", false, "strike_right_punch_a", "strike_right_punch_b")]
    [InlineData("IT-08", false, "IT-09", false, "strike_right_punch_a", "strike_right_punch_b")]
    public void Strike_ChoosesTheHand(string right, bool rightBroken, string left, bool leftBroken,
            params string[] expected)
    {
        string[] clips = [.. expected.Select(selector: (_, turn) => RigStrike.Choose(
                left: Layer(slot: "left", item: left, broken: leftBroken),
                right: Layer(slot: "right", item: right, broken: rightBroken), strike: turn + 1).Clip)];
        clips.ShouldBe(expected: expected);
    }

    /// <summary>
    /// The strike of a player names its hand, and that hand alone shows its blow: the one of its weapon, or a punch
    /// when it is free, whatever the other hand holds. The blow changes with the number of the hand's own strike.
    /// Hands that struck together show the blow of two weapons; with a fist among them the right hand strikes first.
    /// </summary>
    [Theory]
    [InlineData("IT-04", "IT-03", "right", "strike_right_swing_a", "strike_right_swing_b", "strike_right_swing_a")]
    [InlineData("IT-04", "IT-03", "left", "strike_left_thrust_a", "strike_left_thrust_b", "strike_left_thrust_a")]
    [InlineData("IT-04", "IT-03", "both", "strike_both_swing_thrust", "strike_both_swing_thrust")]
    [InlineData("IT-07", "Empty", "left", "strike_left_punch_a", "strike_left_punch_b")]
    [InlineData("Empty", "IT-05", "right", "strike_right_punch_a", "strike_right_punch_b")]
    [InlineData("IT-04!", "IT-05", "right", "strike_right_punch_a", "strike_right_punch_b")]
    [InlineData("Empty", "Empty", "both", "strike_right_punch_a", "strike_right_punch_b")]
    [InlineData("IT-04", "Empty", "both", "strike_right_swing_a", "strike_right_swing_b")]
    [InlineData("Empty", "IT-03", "both", "strike_right_punch_a", "strike_right_punch_b")]
    public void Strike_OfAHand_ShowsTheBlowOfThatHand(string right, string left, string hand,
            params string[] expected)
    {
        EquipmentProjectionLayer near = Layer(slot: "right", item: right.TrimEnd(trimChar: '!'),
                broken: right.EndsWith(value: '!'));
        EquipmentProjectionLayer far = Layer(slot: "left", item: left);
        string[] clips = [.. expected.Select(selector: (_, turn) => RigStrike.Choose(left: far, right: near,
                strike: turn + 1, hand: hand).Clip)];
        clips.ShouldBe(expected: expected);
    }

    /// <summary>
    /// Hands that struck together without a blow in common show two blows: the right hand first, and the left hand
    /// when the second blow of two weapons would land. A strike of one hand that the other hand joins changes to that
    /// picture, and a machine that first sees the actor in the middle of the strike shows the same.
    /// </summary>
    [Fact]
    public void Strike_OfBothHandsWithAFist_ShowsOneBlowAfterTheOther()
    {
        EquipmentProjectionLayer club = Layer(slot: "right", item: "IT-04");
        EquipmentProjectionLayer knife = Layer(slot: "left", item: "IT-03");
        EquipmentProjectionLayer free = Layer(slot: "left", item: "Empty");
        RigStrike.Follow(left: free, right: club, strike: 1, hand: "both").ShouldBe(
                expected: ("strike_left_punch_a", "punch"));
        RigStrike.Follow(left: free, right: club, strike: 2, hand: "both").ShouldBe(
                expected: ("strike_left_punch_b", "punch"));
        RigStrike.Follow(left: knife, right: Layer(slot: "right", item: "Empty"), strike: 1, hand: "both")
                .ShouldBe(expected: ("strike_left_thrust_a", "thrust"));
        RigStrike.Follow(left: knife, right: club, strike: 1, hand: "both").ShouldBeNull();
        foreach (string? single in new[] { "left", "right", null })
        {
            RigStrike.Follow(left: free, right: club, strike: 1, hand: single).ShouldBeNull();
        }

        RigStrike.FollowMilliseconds.ShouldBe(expected: 140);
        RigMotion motion = Motion();
        List<RigFrame> alone = Play(motion: motion, from: 1000, until: 1030, step: 10, actor: _ => Actor(
                strike: (1000, 1700), strikes: 1, hand: ("left", 1)));
        alone.ShouldAllBe(elementPredicate: frame => frame.Act == "strike_left_punch_a");
        EquipmentProjectionSubject joined = Actor(strike: (1000, 1716), strikes: 2, hand: ("both", 1));
        List<RigFrame> first = Play(motion: motion, from: 1040, until: 1130, step: 10, actor: _ => joined);
        first.ShouldAllBe(elementPredicate: frame => frame.Act == "strike_right_punch_a");
        List<RigFrame> then = Play(motion: motion, from: 1140, until: 1700, step: 10, actor: _ => joined);
        then.ShouldAllBe(elementPredicate: frame => frame.Act == "strike_left_punch_a");
        then[0].ActSeek.ShouldBeLessThan(expected: then[5].ActSeek);
        then[^1].ActSeek.ShouldBeGreaterThan(expected: 0.9);
        foreach ((long at, string clip) in new[] { (1100L, "strike_right_punch_a"), (1300L, "strike_left_punch_a") })
        {
            Motion().Advance(subject: joined, elapsed: at, cursor: null, work: null).Act.ShouldBe(expected: clip);
        }
    }

    /// <summary>
    /// Fists take turns from one strike to the next, whatever time lies between two strikes. The hand follows from the
    /// public count of the strikes alone, so an actor first seen in the middle of the fight shows the same hand, and so
    /// does its sound.
    /// </summary>
    [Fact]
    public void Strike_AlternatesAndAgreesAfterALateJoin()
    {
        RigMotion early = Motion();
        var hands = new List<string?>();
        double at = 7000;
        foreach (int pause in new[] { 700, 1400, 705, 2100, 733, 1400, 700, 9000 })
        {
            EquipmentProjectionSubject actor = Actor(strike: (at, at + 700), strikes: hands.Count + 1);
            List<RigFrame> frames = Play(motion: early, from: (long)at, until: (long)at + 690, actor: _ => actor);
            string? late = Motion().Advance(subject: actor, elapsed: (long)at + 300, cursor: null, work: null).Act;
            frames[^1].Act.ShouldBe(expected: late);
            SoundHands.Blows(actor: actor).Single().Right.ShouldBe(expected: late is "strike_right_punch_a"
                    or "strike_right_punch_b");
            hands.Add(item: late);
            at += pause;
        }

        string[] round = ["strike_right_punch_a", "strike_left_punch_a", "strike_right_punch_b",
            "strike_left_punch_b"];
        hands.ShouldBe(expected: [.. round, .. round]);
    }

    /// <summary>The count starts again far below zero one day; the hands take turns right through that.</summary>
    [Fact]
    public void Strike_AlternatesThroughTheEndOfTheCount()
    {
        int[] counts = [int.MaxValue - 2, int.MaxValue - 1, int.MaxValue, int.MinValue, int.MinValue + 1];
        string?[] hands = [.. counts.Select(selector: count => Motion().Advance(subject: Actor(strike: (1000, 1700),
                strikes: count), elapsed: 1100, cursor: null, work: null).Act)];
        hands.ShouldBe(expected: ["strike_right_punch_a", "strike_left_punch_a", "strike_right_punch_b",
            "strike_left_punch_b", "strike_right_punch_a"]);
    }

    /// <summary>
    /// Hands that change in the middle of a strike do not change the blow: a club that made way for a bow still swings
    /// to its end.
    /// </summary>
    [Fact]
    public void Strike_KeepsItsBlowWhenTheHandsChange()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 1000, until: 1200, step: 10, actor: _ => Actor(strike: (1000, 1900), strikes: 1,
                layers: [Layer(slot: "right", item: "IT-04")]));
        List<RigFrame> swapped = Play(motion: motion, from: 1210, until: 1890, step: 10, actor: _ => Actor(
                strike: (1000, 1900), strikes: 1, layers: [Bow, Arrows], arrowReady: true));
        swapped.ShouldAllBe(elementPredicate: frame => frame.Act == "strike_right_swing_a");
        swapped[^1].ActSeek.ShouldBeGreaterThan(expected: 0.95);
        List<RigFrame> next = Play(motion: motion, from: 1900, until: 2200, step: 10, actor: _ => Actor(strike: (1900,
                2600), strikes: 2));
        next.ShouldAllBe(elementPredicate: frame => frame.Act == "strike_left_punch_a");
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

    /// <summary>
    /// Only zombies spit: a survivor that puts its bow away right after a shot just lets the arms sink.
    /// </summary>
    [Theory]
    [InlineData("Empty")]
    [InlineData("IT-04")]
    public void Spit_NotForAnArcherThatPutsTheBowAway(string item)
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 1000, until: 1300, step: 10, actor: _ => Actor(strike: (1000, 2200),
                aim: (20_000, 1600), layers: [Bow, Arrows], arrowReady: true));
        List<RigFrame> away = Play(motion: motion, from: 1310, until: 2190, step: 10, actor: _ => Actor(
                strike: (1000, 2200), aim: (20_000, 1600), layers: [Layer(slot: "right", item: item)]));
        away.ShouldAllBe(elementPredicate: frame => frame.Act == RigNames.BowBack);
        (away[^1].UpperMix, away[^1].FullMix, away[^1].IdleBlend).ShouldBe(expected: (0, 0, 0));
    }

    /// <summary>The clip library names the times of the pain that the game shows.</summary>
    [Fact]
    public void Flinch_KeepsTheTimesOfTheClipLibrary()
    {
        using var library = JsonDocument.Parse(json: File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/animation/locomotion-melee.json")));
        JsonElement times = library.RootElement.GetProperty(propertyName: "timing").GetProperty(
                propertyName: "flinchSeconds");
        string[] names = ["from", "peak", "until"];
        int[] moments = [.. names.Select(selector: name =>
                (int)Math.Round(a: 1000 * times.GetProperty(propertyName: name).GetDouble()))];
        List<RigFrame> frames = Play(motion: Motion(), from: 0, until: 500, step: 1, actor: _ => Actor(flinchAt: 0));
        frames.FindIndex(match: frame => frame.Flinch > 0).ShouldBe(expected: moments[0] + 1);
        frames[moments[1]].Flinch.ShouldBe(expected: 1);
        frames.FindLastIndex(match: frame => frame.Flinch > 0).ShouldBe(expected: moments[2] - 1);
    }
}
