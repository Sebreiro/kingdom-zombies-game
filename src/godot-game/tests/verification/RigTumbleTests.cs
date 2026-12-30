using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigFightSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies the drawn knockdown: the fall, the lying body, the rise and the way into death.</summary>
[Trait("Tier", "1")]
public sealed class RigTumbleTests
{
    /// <summary>
    /// A person and a zombie fall away from the blow, lie in the last picture, and stand when the host lets them act.
    /// </summary>
    [Theory]
    [InlineData(false, 1, "back")]
    [InlineData(false, -1, "front")]
    [InlineData(true, 1, "back")]
    [InlineData(true, -1, "front")]
    public void Fall_LiesAndRisesInTime(bool hostile, int side, string way)
    {
        Dictionary<long, RigFrame> frames = Show(hostile: hostile, fight: time => Fighter(hostile: hostile, right: Bat,
                hit: Hit(side: side, effect: "down", push: 6), fall: time < Start + 1400 ? Fall(side: side) : null));
        string down = frames[Start].Act.ShouldNotBeNull();
        down.ShouldStartWith(expected: "fall_" + way + "_");
        frames[Start].ActSeek.ShouldBe(expected: 0, tolerance: 0.001);
        frames[Start + 400].ActSeek.ShouldBe(expected: 0.4, tolerance: 0.001);
        frames[Start + 790].Act.ShouldBe(expected: down);
        frames[Start + 790].ActSeek.ShouldBe(expected: 0.8, tolerance: 0.011);
        string up = frames[Start + 800].Act.ShouldNotBeNull();
        up.ShouldStartWith(expected: "rise_" + way + "_");
        frames[Start + 800].ActSeek.ShouldBe(expected: 0, tolerance: 0.001);
        frames[Start + 1390].ActSeek.ShouldBe(expected: 0.59, tolerance: 0.001);
        frames[Start + 1390].FullMix.ShouldBe(expected: 1);
        frames[Start + 1600].FullMix.ShouldBe(expected: 0);
        frames[Start + 1600].IdleBlend.ShouldBe(expected: 1);
        frames.Values.ShouldAllBe(elementPredicate: frame => frame.Facing == 1);
    }

    /// <summary>A body that stays down longer holds the last picture of the fall until its rise.</summary>
    [Fact]
    public void Fall_ThatLastsLonger_HoldsTheLastPicture()
    {
        Dictionary<long, RigFrame> frames = Show(fight: _ => Fighter(fall: Fall(lasts: 2400)));
        frames.Where(predicate: frame => frame.Key is >= Start + 800 and < Start + 1800).ShouldAllBe(elementPredicate:
                frame => frame.Value.Act == frames[Start].Act
                        && frame.Value.ActSeek >= 0.8 && frame.Value.FullMix >= 1);
        frames[Start + 1800].Act.ShouldNotBeNull().ShouldStartWith(expected: "rise_back_");
    }

    /// <summary>
    /// The moment and the actor choose the clips, the same on every machine and also for one that sees the actor late;
    /// all of them come up.
    /// </summary>
    [Fact]
    public void Fall_ChoosesTheSameClipsEverywhere()
    {
        (string down, string up)[] seen = [.. Enumerable.Range(start: 0, count: 200).SelectMany(selector: at =>
                Enumerable.Range(start: 0, count: 2).Select(selector: way => RigTumble.Clips(at: at * 50,
                        front: way == 0, offset: 0.37)))];
        seen.Select(selector: clips => clips.down).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: 5);
        seen.Select(selector: clips => clips.up).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: 4);
        RigFrame watched = Show(offset: 0.37, fight: _ => Fighter(fall: Fall()))[Start + 500];
        RigFrame late = RigSamples.Motion(offset: 0.37).Advance(subject: Fighter(fall: Fall()), elapsed: Start + 500,
                cursor: null, work: null);
        (late.Act, late.ActSeek, late.FullMix).ShouldBe(expected: (watched.Act, watched.ActSeek, 1));
    }

    /// <summary>The thud of a fall asks for its clip and gets the one that is drawn; who stands has none.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Falls_NamesTheDrawnClip(int side)
    {
        RigFrame drawn = Show(offset: 0.37, fight: _ => Fighter(fall: Fall(side: side)))[Start + 100];
        RigTumble.Falls(subject: Fighter(fall: Fall(side: side)), offset: 0.37).ShouldBe(expected: drawn.Act);
        RigTumble.Falls(subject: Fighter(), offset: 0.37).ShouldBeNull();
    }

    /// <summary>
    /// Whoever dies in a fall goes on turning over, and whoever dies lying or getting up does not turn: the physics
    /// takes the pose that shows.
    /// </summary>
    [Fact]
    public void Death_OnTheGround_GetsTheTurnOfTheFall()
    {
        Dictionary<long, RigFrame> frames = Show(fight: _ => Fighter(fall: Fall()));
        frames[Start + 150].Roll.ShouldNotBeNull().ShouldBeLessThan(expected: 0);
        frames[Start + 600].Roll.ShouldBe(expected: 0);
        frames[Start + 1000].Roll.ShouldBe(expected: 0);
        frames[Start - 10].Roll.ShouldBeNull();
        frames[Start + 1500].Roll.ShouldBeNull();
        Show(fight: _ => Fighter(fall: Fall(side: -1)))[Start + 150].Roll.ShouldNotBeNull()
                .ShouldBeGreaterThan(expected: 0);
    }
}
