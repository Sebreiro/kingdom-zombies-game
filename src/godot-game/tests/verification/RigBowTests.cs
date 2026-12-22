using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the bow of a rigged actor: it rests in a lowered hand, follows the public draw, snaps at the shot and
/// points along the line the arrow flies.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigBowTests
{
    /// <summary>
    /// A survivor that only carries its bow holds it in the lowered hand, also while the local pointer moves about. The
    /// stage still tells that the local actor aims.
    /// </summary>
    [Fact]
    public void Bow_RestsUntilItIsDrawn()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 0, until: 2000, cursor: (5000, Release),
                actor: _ => Actor(layers: [Bow, Arrows], arrowReady: true));
        frames.ShouldAllBe(elementPredicate: frame => frame.UpperMix == 0 && frame.Act == null && !frame.LeftArrow);
        frames[^1].BowStage.ShouldBe(expected: RigNames.BowAim);
        Motion().Advance(subject: Actor(layers: [Bow, Arrows], arrowReady: true), elapsed: 0, cursor: null, work: null)
                .BowStage.ShouldBe(expected: RigNames.BowInactive);
    }

    /// <summary>
    /// The draw follows the public draw from the start to the full pull; the arrow is on the string from the start, and
    /// the bow is up long before it is full.
    /// </summary>
    [Fact]
    public void Draw_FollowsThePublicDraw()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 990, actor: _ => Actor(layers: [Bow, Arrows], arrowReady: true));
        List<RigFrame> draw = Play(motion: motion, from: 1000, until: 2200, step: 10, actor: _ => Actor(
                layers: [Bow, Arrows], arrowReady: true, aim: (5000, Release), draw: (1000, 1800)));
        draw[0].Act.ShouldBe(expected: RigNames.BowBack);
        draw[0].LeftArrow.ShouldBeTrue();
        draw[40].BowDraw.ShouldBe(expected: 0.5, tolerance: 0.001);
        (draw[40].BowStage, draw[90].BowStage).ShouldBe(expected: (RigNames.BowPrepare, RigNames.BowAim));
        draw[90].BowDraw.ShouldBe(expected: 1);
        draw[20].UpperMix.ShouldBe(expected: 1);
        draw[20].FullMix.ShouldBe(expected: 1, customMessage: "a standing archer sets its feet");
    }

    /// <summary>The live pointer of the local actor steers the draw, and the other side of the body turns it.</summary>
    [Fact]
    public void Draw_FollowsTheLivePointer()
    {
        RigMotion motion = Motion();
        EquipmentProjectionSubject drawing = Actor(layers: [Bow, Arrows], arrowReady: true, aim: (5000, Release),
                draw: (0, 800));
        motion.Advance(subject: drawing, elapsed: 0, cursor: (1000, Release + 1000), work: null).ActSeek
                .ShouldBe(expected: 0.75, tolerance: 0.0001);
        RigFrame behind = Play(motion: motion, from: 10, until: 200, step: 10, cursor: (-1000, Release),
                actor: _ => drawing)[^1];
        (behind.Facing, behind.ActSeek).ShouldBe(expected: (-1, 0.5));
    }

    /// <summary>The bow follows the aim all the way from straight down to straight up.</summary>
    [Theory]
    [InlineData(0, -5000, 0.0)]
    [InlineData(5000, Release, 0.5)]
    [InlineData(Release, 2 * Release, 0.75)]
    [InlineData(0, 5000, 1.0)]
    public void Draw_FollowsTheAimToTheVertical(double x, double y, double seek)
    {
        Motion().Advance(subject: Actor(layers: [Bow, Arrows], arrowReady: true, aim: (x, y), draw: (900, 1700)),
                elapsed: 1000, cursor: null, work: null).ActSeek.ShouldBe(expected: seek, tolerance: 0.0001);
    }

    /// <summary>
    /// A shot snaps the string within three frames, keeps the bow up for a moment, lowers it, and shows no new arrow
    /// for a player who does not draw again.
    /// </summary>
    [Fact]
    public void Shot_SnapsAndLowersTheBow()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 990, step: 10, actor: _ => Actor(layers: [Bow, Arrows],
                arrowReady: true, aim: (5000, Release), draw: (0, 800)));
        List<RigFrame> shot = Play(motion: motion, from: 1000, until: 3500, step: 10, actor: time => Actor(
                layers: [Bow, Arrows], arrowReady: true, aim: time < 2200 ? (5000, Release) : null,
                strike: time < 2200 ? (1000, 2200) : null));
        shot[0].BowDraw.ShouldBe(expected: 1, tolerance: 0.001);
        shot[0].LeftArrow.ShouldBeFalse(customMessage: "the arrow has left");
        shot[5].BowDraw.ShouldBe(expected: 0);
        shot.ShouldAllBe(elementPredicate: frame => !frame.LeftArrow);
        shot[20].BowStage.ShouldBe(expected: RigNames.BowRecovery);
        Math.Abs(value: shot[2].ActSeek - 0.5).ShouldBeLessThan(expected: 0.02);
        shot[60].UpperMix.ShouldBe(expected: 1);
        shot[^1].UpperMix.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A player who holds the button again nocks before the next draw starts and draws from the string at rest.
    /// </summary>
    [Fact]
    public void Shot_ThenAnotherDraw()
    {
        RigMotion motion = Motion();
        List<RigFrame> frames = Play(motion: motion, from: 1000, until: 2400, step: 10, actor: time => Actor(
                layers: [Bow, Arrows], arrowReady: true, aim: (5000, Release), draw: (1600, 2400),
                strike: time < 2200 ? (1000, 2200) : null));
        (frames[20].BowDraw, frames[20].LeftArrow).ShouldBe(expected: (0, false));
        (frames[50].BowDraw, frames[50].LeftArrow).ShouldBe(expected: (0, true));
        frames[100].BowDraw.ShouldBe(expected: 0.5, tolerance: 0.001);
        frames.ShouldAllBe(elementPredicate: frame => frame.Act == RigNames.BowBack);
    }

    /// <summary>A draw that is given up eases the string back and then lowers the bow.</summary>
    [Fact]
    public void Draw_LetDownEasesBack()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 990, step: 10, actor: _ => Actor(layers: [Bow, Arrows],
                arrowReady: true, aim: (5000, Release), draw: (0, 800)));
        List<RigFrame> after = Play(motion: motion, from: 1000, until: 2600, step: 10,
                actor: _ => Actor(layers: [Bow, Arrows], arrowReady: true));
        after[0].BowDraw.ShouldBeInRange(from: 0.9, to: 1);
        after[20].BowDraw.ShouldBeInRange(from: 0.1, to: 0.6);
        after[40].BowDraw.ShouldBe(expected: 0);
        after[^1].UpperMix.ShouldBe(expected: 0);
        after.Zip(second: after.Skip(count: 1)).Max(selector: pair => pair.First.BowDraw - pair.Second.BowDraw)
                .ShouldBeLessThan(expected: 0.05);
    }

    /// <summary>
    /// An archer without a public draw draws as soon as it sees a target, holds, and after its shot nocks and draws
    /// again before the next one.
    /// </summary>
    [Fact]
    public void Archer_DrawsAtItsTarget()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 990, step: 10, actor: Archer);
        List<RigFrame> frames = Play(motion: motion, from: 1000, until: 4000, step: 10, actor: Archer,
                target: (-5000, 1000));
        frames[^1].Facing.ShouldBe(expected: -1);
        frames[100].BowDraw.ShouldBe(expected: 1);
        frames[100].LeftArrow.ShouldBeTrue();
        frames[130].BowDraw.ShouldBe(expected: 0, customMessage: "the shot at 2200 emptied the string");
        frames[238].BowDraw.ShouldBeGreaterThan(expected: 0.95);
        frames[^1].BowDraw.ShouldBe(expected: 1);

        static EquipmentProjectionSubject Archer(long time)
        {
            return Actor(layers: [Bow, Arrows], arrowReady: true, crowned: false,
                    aim: time is >= 2200 and < 3400 ? (-5000, 1000) : null,
                    strike: time is >= 2200 and < 3400 ? (2200, 3400) : null);
        }
    }

    /// <summary>
    /// The bow elevation is measured from the release point, the feet raised by the release height, and not from the
    /// feet; a jumping archer raises the release point.
    /// </summary>
    [Fact]
    public void Aim_IsMeasuredFromTheReleasePoint()
    {
        double down = Math.Atan2(y: -Release, x: 5000) * 180 / Math.PI;
        Motion().Advance(subject: Actor(layers: [Bow], aim: (5000, 0), draw: (0, 800)), elapsed: 0, cursor: null,
                work: null).ActSeek.ShouldBe(expected: (down + 90) / 180, tolerance: 0.0001);
        Motion().Advance(subject: Actor(layers: [Bow], movement: "jump", y: 500, aim: (5000, Release + 500),
                draw: (0, 800)), elapsed: 0, cursor: null, work: null).ActSeek.ShouldBe(expected: 0.5,
                        tolerance: 0.0001);
    }

    /// <summary>The game copy of the release height equals the core rule that launches the arrow.</summary>
    [Fact]
    public void Release_MatchesTheCoreRule()
    {
        RigNames.ReleaseHeightSubunits.ShouldBe(expected: RunProjectiles.ReleaseHeightSubunits);
    }
}
