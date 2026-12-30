using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigFightSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies what a drawn body does when a blow meets it: the reactions, the stumbles and the order.</summary>
[Trait("Tier", "1")]
public sealed class RigReactionTests
{
    /// <summary>
    /// The kind and the side of the hit choose one reaction, which peaks soon after the hit and is over after 300 ms.
    /// The plain flinch that the host publishes with the hit does not show beside it.
    /// </summary>
    [Theory]
    [InlineData("punch", 1, "head")]
    [InlineData("thrust", 1, "fold")]
    [InlineData("kick", 1, "fold")]
    [InlineData("swing", 1, "turn")]
    [InlineData("punch", -1, "back")]
    [InlineData("swing", -1, "back")]
    [InlineData("arrow", 1, "flinch")]
    [InlineData("spit", 1, "flinch")]
    public void Hit_ShowsOneReaction(string kind, int side, string expected)
    {
        foreach (bool hostile in new[] { false, true })
        {
            Dictionary<long, RigFrame> frames = Show(hostile: hostile, fight: _ => Fighter(hostile: hostile,
                    hit: Hit(kind: kind, side: side), flinch: Start));
            Reactions(frame: frames[Start]).ShouldAllBe(elementPredicate: reaction => reaction.Amount == 0);
            Reactions(frame: frames[Start + 70]).Where(predicate: reaction => reaction.Amount > 0)
                    .Select(selector: reaction => reaction.Name).ShouldBe(expected: [expected]);
            frames[Start + 70].Expression.ShouldBe(expected: RigNames.Pain);
            Reactions(frame: frames[Start + 310]).ShouldAllBe(elementPredicate: reaction => reaction.Amount == 0);
        }
    }

    /// <summary>A heavy blow shows more than a plain one, and a kick that only pushes shows less.</summary>
    [Fact]
    public void Hit_ShowsItsStrength()
    {
        double plain = Show(fight: _ => Fighter(hit: Hit(kind: "thrust")))[Start + 70].HitFold;
        double heavy = Show(fight: _ => Fighter(hit: Hit(kind: "thrust", heavy: true)))[Start + 70].HitFold;
        double kick = Show(fight: _ => Fighter(hit: Hit(kind: "kick")))[Start + 70].HitFold;
        heavy.ShouldBeGreaterThan(expected: plain);
        plain.ShouldBeGreaterThan(expected: kick);
        kick.ShouldBeGreaterThan(expected: 0);
    }

    /// <summary>
    /// The two stumbles take turns with the hits of an actor, the same on every machine, and a stumble shows without a
    /// second reaction over it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stagger_TakesTurns(bool hostile)
    {
        string?[] clips = [.. Enumerable.Range(start: 1, count: 4).Select(selector: number =>
        {
            Dictionary<long, RigFrame> frames = Show(hostile: hostile, fight: _ => Fighter(hostile: hostile,
                    hit: Hit(effect: "stagger", push: 16, number: number)));
            frames[Start + 300].ActSeek.ShouldBe(expected: 0.3, tolerance: 0.001);
            frames[Start + 70].HitTurn.ShouldBe(expected: 0);
            frames[Start + 1000].FullMix.ShouldBe(expected: 0);
            return frames[Start + 300].Act;
        })];
        clips.ShouldAllBe(elementPredicate: clip => clip == "stagger_a" || clip == "stagger_b");
        clips[1].ShouldBe(expected: clips[3]);
        clips[0].ShouldBe(expected: clips[2]);
        clips[0].ShouldNotBe(expected: clips[1], comparer: StringComparer.Ordinal);
    }

    /// <summary>A stumble after a blow from behind goes forward, with the chest driven on.</summary>
    [Fact]
    public void Stagger_FromBehind_GoesForward()
    {
        Dictionary<long, RigFrame> frames = Show(fight: _ => Fighter(hit: Hit(side: -1, effect: "stagger", push: 16)));
        frames[Start + 10].Act.ShouldBe(expected: "stagger_b");
        frames[Start + 10].ActSeek.ShouldBeGreaterThan(expected: 0.3);
        frames[Start + 70].HitBack.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The host publishes only the last hit. A weaker one in the middle of a stumble does not end it, because the host
    /// still holds the body; a new stumble replaces it.
    /// </summary>
    [Theory]
    [InlineData("thrust")]
    [InlineData("arrow")]
    public void Stagger_ThenAWeakHit_GoesOn(string kind)
    {
        Dictionary<long, RigFrame> frames = Show(hostile: true, fight: time => Fighter(hostile: true,
                hit: time < Start + 100 ? Hit(effect: "stagger", push: 16)
                        : Hit(kind: kind, number: 2, at: Start + 100)));
        frames[Start + 90].Act.ShouldNotBeNull().ShouldStartWith(expected: "stagger_");
        frames[Start + 400].Act.ShouldBe(expected: frames[Start + 90].Act);
        frames[Start + 400].ActSeek.ShouldBe(expected: 0.4, tolerance: 0.001);
        frames[Start + 900].FullMix.ShouldBe(expected: 0);

        Dictionary<long, RigFrame> again = Show(fight: time => Fighter(hit: Hit(effect: "stagger", push: 16,
                number: time < Start + 200 ? 1 : 2, at: time < Start + 200 ? Start : Start + 200)));
        again[Start + 300].ActSeek.ShouldBe(expected: 0.1, tolerance: 0.001);
        again[Start + 300].Act.ShouldNotBe(expected: again[Start + 190].Act, comparer: StringComparer.Ordinal);
    }

    /// <summary>A fall ends a stumble for good: it does not come back when the body gets up early.</summary>
    [Fact]
    public void Stagger_ThenAFall_DoesNotComeBack()
    {
        Dictionary<long, RigFrame> frames = Show(fight: time => Fighter(hit: time < Start + 100
                ? Hit(effect: "stagger", push: 20) : Hit(effect: "down", number: 2, at: Start + 100),
                fall: time is >= Start + 100 and < Start + 400 ? Fall(at: Start + 100, lasts: 300) : null));
        frames[Start + 90].Act.ShouldNotBeNull().ShouldStartWith(expected: "stagger_");
        frames.Where(predicate: frame => frame.Key >= Start + 400).ShouldAllBe(elementPredicate: frame =>
                frame.Value.Act != "stagger_a" && frame.Value.Act != "stagger_b");
    }

    /// <summary>
    /// The ground wins over everything, a stumble over every blow that began before it, and what it ended does not
    /// come back. A blow that begins after the stumble shows.
    /// </summary>
    [Fact]
    public void Order_IsGroundThenStumbleThenBlow()
    {
        Dictionary<long, RigFrame> ground = Show(fight: _ => Fighter(right: Bat, strike: Start, heavy: true,
                hand: ("right", 1), windUp: WindUp(lands: 400, hand: "right"), shove: Start,
                hit: Hit(effect: "stagger", push: 16), fall: Fall()));
        ground[Start + 300].Act.ShouldNotBeNull().ShouldStartWith(expected: "fall_");
        ground[Start + 1450].Act.ShouldNotBeNull().ShouldStartWith(expected: "rise_");

        Dictionary<long, RigFrame> stumble = Show(fight: time => Fighter(right: Bat, strike: Start, heavy: true,
                hand: ("right", 1), windUp: WindUp(lands: 400, hand: "right"),
                hit: time < Start + 100 ? null : Hit(effect: "stagger", push: 16, at: Start + 100),
                shove: time < Start + 500 ? null : Start + 500));
        stumble[Start + 90].Act.ShouldBe(expected: "heavy_right_swing");
        stumble[Start + 400].Act.ShouldNotBeNull().ShouldStartWith(expected: "stagger_");
        stumble[Start + 550].Act.ShouldBe(expected: "kick");
        stumble.Where(predicate: frame => frame.Key > Start + 100).ShouldAllBe(elementPredicate: frame =>
                frame.Value.Act != "heavy_right_swing");
    }

    /// <summary>
    /// An action that takes over from another one keeps the last pose for some frames, so nothing jumps.
    /// </summary>
    [Fact]
    public void Change_FromOneActionToAnother_KeepsThePose()
    {
        Dictionary<long, RigFrame> frames = Show(fight: time => Fighter(shove: Start,
                fall: time < Start + 200 ? null : Fall(at: Start + 200)));
        int before = frames[Start + 190].Switch;
        frames[Start + 200].Switch.ShouldBe(expected: before + 1);
        double[] kept = [.. Enumerable.Range(start: 20, count: 10)
                .Select(selector: step => frames[Start + (step * 10)].Kept)];
        kept[0].ShouldBeInRange(from: 0.7, to: 0.99);
        kept.ShouldBeInOrder(expectedSortDirection: SortDirection.Descending);
        kept[^1].ShouldBe(expected: 0);
    }

    private static (string Name, double Amount)[] Reactions(RigFrame frame)
    {
        return [("head", frame.HitHead), ("fold", frame.HitFold), ("turn", frame.HitTurn), ("back", frame.HitBack),
            ("flinch", frame.Flinch)];
    }
}
