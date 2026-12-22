using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the rig motion: how an actor's published state on the game clock becomes animation tree parameters.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigMotionTests
{
    /// <summary>A standing actor shows the idle state with no action and no bow.</summary>
    [Fact]
    public void Idle_ShowsIdleWithoutAction()
    {
        RigFrame frame = Motion().Advance(subject: Subject(), elapsed: 1000, cursor: null, work: null);
        frame.Loco.ShouldBe(expected: RigNames.Idle);
        frame.UpperMix.ShouldBe(expected: 0);
        frame.FullMix.ShouldBe(expected: 0);
        frame.BowStage.ShouldBe(expected: RigNames.BowInactive);
        frame.IdleSeek.ShouldBeInRange(from: 0, to: RigNames.IdleSeconds);
    }

    /// <summary>The walk cycle turns with the distance covered, so a planted foot does not slide.</summary>
    [Fact]
    public void Walk_CycleFollowsDistance()
    {
        RigFrame coarse = Travel(speed: 1.0, stepMilliseconds: 50, steps: 20);
        RigFrame fine = Travel(speed: 1.0, stepMilliseconds: 10, steps: 100);
        coarse.Loco.ShouldBe(expected: RigNames.Move);
        coarse.GaitBlend.ShouldBe(expected: 0);
        coarse.GaitSeek.ShouldBe(expected: 1.0 / WalkStride, tolerance: 0.001);
        fine.GaitSeek.ShouldBe(expected: coarse.GaitSeek, tolerance: 0.001);
    }

    /// <summary>A fast actor blends from the walk through the jog into the run.</summary>
    [Fact]
    public void Run_BlendsTowardTheRunGait()
    {
        Travel(speed: 2.0, stepMilliseconds: 50, steps: 40).GaitBlend.ShouldBeInRange(from: 0.4, to: 0.6);
        Travel(speed: 5.0, stepMilliseconds: 50, steps: 40).GaitBlend.ShouldBeGreaterThan(expected: 1.95);
    }

    /// <summary>A runner shows the run gait on its first step instead of easing in from the walk.</summary>
    [Fact]
    public void Run_StartsAtTheRunGait()
    {
        Travel(speed: 5.0, stepMilliseconds: 50, steps: 1).GaitBlend.ShouldBeGreaterThan(expected: 1.95);
    }

    /// <summary>A mover that stopped and starts again shows the gait of its new speed on the first step.</summary>
    [Fact]
    public void Run_AfterAStop_StartsAtTheRunGait()
    {
        RigMotion motion = Motion();
        _ = motion.Advance(subject: Subject(movement: "walk"), elapsed: 0, cursor: null, work: null);
        _ = motion.Advance(subject: Subject(movement: "walk", x: 100), elapsed: 50, cursor: null, work: null);
        _ = motion.Advance(subject: Subject(movement: "idle", x: 100), elapsed: 100, cursor: null, work: null);
        RigFrame run = motion.Advance(subject: Subject(movement: "walk", x: 350), elapsed: 150, cursor: null,
                work: null);
        run.GaitBlend.ShouldBeGreaterThan(expected: 1.95);
    }

    /// <summary>An actor that walks against an obstacle keeps stepping at a plain walking pace.</summary>
    [Fact]
    public void Walk_BlockedActorStillSteps()
    {
        RigMotion motion = Motion();
        _ = motion.Advance(subject: Subject(movement: "walk"), elapsed: 0, cursor: null, work: null);
        RigFrame frame = motion.Advance(subject: Subject(movement: "walk"), elapsed: 500, cursor: null, work: null);
        frame.GaitSeek.ShouldBe(expected: 1.2 * 0.25 / WalkStride, tolerance: 0.001);
    }

    /// <summary>The jump clip starts when the actor leaves the ground and follows the game clock.</summary>
    [Fact]
    public void Jump_SeeksFromTakeoff()
    {
        RigMotion motion = Motion();
        _ = motion.Advance(subject: Subject(), elapsed: 900, cursor: null, work: null);
        RigFrame start = motion.Advance(subject: Subject(movement: "jump"), elapsed: 1000, cursor: null, work: null);
        RigFrame later = motion.Advance(subject: Subject(movement: "jump"), elapsed: 1300, cursor: null, work: null);
        start.Loco.ShouldBe(expected: RigNames.Air);
        start.JumpSeek.ShouldBe(expected: 0);
        later.JumpSeek.ShouldBe(expected: 0.3, tolerance: 0.0001);
    }

    /// <summary>A melee strike plays the clip of the held weapons across the attack interval.</summary>
    [Fact]
    public void Strike_FollowsTheAttackInterval()
    {
        RigMotion motion = Motion();
        EquipmentProjectionSubject striking = Subject(strikeAt: 1000, strikeUntil: 1600,
                layers: [Layer(slot: "right", item: "IT-04")]);
        _ = motion.Advance(subject: Subject(), elapsed: 900, cursor: null, work: null);
        _ = motion.Advance(subject: striking, elapsed: 1000, cursor: null, work: null);
        RigFrame frame = motion.Advance(subject: striking, elapsed: 1300, cursor: null, work: null);
        frame.Act.ShouldBe(expected: "strike_swing_none");
        frame.ActSeek.ShouldBe(expected: 0.5, tolerance: 0.0001);
        frame.UpperMix.ShouldBe(expected: 1);
        frame.BowStage.ShouldBe(expected: RigNames.BowInactive);
    }

    /// <summary>Each hand strikes in the style of what it holds; a broken weapon does not strike.</summary>
    [Theory]
    [InlineData("Empty", false, "Empty", false, "strike_punch_none")]
    [InlineData("IT-03", false, "IT-05", false, "strike_thrust_swing")]
    [InlineData("Empty", false, "IT-03", false, "strike_none_thrust")]
    [InlineData("IT-06", true, "Empty", false, "strike_punch_none")]
    [InlineData("IT-08", false, "Empty", false, "strike_none_punch")]
    [InlineData("IT-08", false, "IT-09", false, "strike_punch_none")]
    public void Strike_PicksTheClipOfBothHands(string right, bool rightBroken, string left, bool leftBroken,
            string expected)
    {
        RigStrike.Clip(left: new EquipmentProjectionLayer(slot: "left", item: left, broken: leftBroken),
                right: new EquipmentProjectionLayer(slot: "right", item: right, broken: rightBroken))
                .ShouldBe(expected: expected);
    }

    /// <summary>
    /// A loaded bow prepares, then aims where the cursor points and faces it. The cursor heights are measured from
    /// the release point, so a cursor at the release height is a level aim.
    /// </summary>
    [Fact]
    public void Bow_AimsAtTheCursor()
    {
        RigMotion motion = Motion();
        EquipmentProjectionSubject archer = Subject(arrowReady: true, layers: [Layer(slot: "left", item: "IT-07")]);
        RigFrame start = motion.Advance(subject: archer, elapsed: 1000, cursor: (5000, Release), work: null);
        RigFrame half = motion.Advance(subject: archer, elapsed: 1100, cursor: (1000, Release + 1000), work: null);
        RigFrame held = motion.Advance(subject: archer, elapsed: 1300, cursor: (-1000, Release), work: null);
        start.Act.ShouldBe(expected: RigNames.BowBack);
        start.ActSeek.ShouldBe(expected: 0.5, tolerance: 0.0001);
        start.BowStage.ShouldBe(expected: RigNames.BowPrepare);
        start.LeftArrow.ShouldBeTrue();
        start.RightArrow.ShouldBeFalse();
        half.ActSeek.ShouldBe(expected: 0.75, tolerance: 0.0001);
        half.BowDraw.ShouldBe(expected: 0.5, tolerance: 0.0001);
        held.Facing.ShouldBe(expected: -1);
        held.BowStage.ShouldBe(expected: RigNames.BowAim);
        held.BowDraw.ShouldBe(expected: 1);
    }

    /// <summary>The bow follows the aim all the way from straight down to straight up.</summary>
    [Theory]
    [InlineData(-5000, 0.0)]
    [InlineData(5000, 1.0)]
    public void Bow_FollowsTheAimToTheVertical(double height, double seek)
    {
        EquipmentProjectionSubject archer = Subject(arrowReady: true, layers: [Layer(slot: "left", item: "IT-07")]);
        Motion().Advance(subject: archer, elapsed: 1000, cursor: (0, height), work: null).ActSeek
                .ShouldBe(expected: seek, tolerance: 0.0001);
    }

    /// <summary>
    /// The bow elevation is measured from the release point, the feet raised by the release height, and not from
    /// the feet: a cursor at the feet height points the bow down, and a jumping archer raises the release point.
    /// </summary>
    [Fact]
    public void Bow_ElevationIsMeasuredFromTheReleasePoint()
    {
        ImmutableArray<EquipmentProjectionLayer> layers = [Layer(slot: "left", item: "IT-07")];
        EquipmentProjectionSubject standing = Subject(arrowReady: true, layers: layers);
        var jumping = new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 500), facing: 1,
                layers: layers, crowned: false, hostile: false, movement: "jump", arrowReady: true);
        double down = Math.Atan2(y: -Release, x: 5000) * 180 / Math.PI;
        Motion().Advance(subject: standing, elapsed: 1000, cursor: (5000, Release), work: null).ActSeek
                .ShouldBe(expected: 0.5, tolerance: 0.0001);
        Motion().Advance(subject: standing, elapsed: 1000, cursor: (5000, 0), work: null).ActSeek
                .ShouldBe(expected: (down + RigNames.AimLimitDegrees) / (2 * RigNames.AimLimitDegrees),
                        tolerance: 0.0001);
        Motion().Advance(subject: jumping, elapsed: 1000, cursor: (5000, Release + 500), work: null).ActSeek
                .ShouldBe(expected: 0.5, tolerance: 0.0001);
        Motion().Advance(subject: standing, elapsed: 1000, cursor: (Release, 2 * Release), work: null).ActSeek
                .ShouldBe(expected: 0.75, tolerance: 0.0001);
    }

    /// <summary>The game copy of the release height equals the core rule that launches the arrow.</summary>
    [Fact]
    public void Bow_ReleaseHeightMatchesTheCoreRule()
    {
        RigNames.ReleaseHeightSubunits.ShouldBe(expected: RunProjectiles.ReleaseHeightSubunits);
    }

    /// <summary>A bow without arrows keeps aiming but draws nothing.</summary>
    [Fact]
    public void Bow_UnloadedKeepsAimWithoutAnArrow()
    {
        RigFrame frame = Motion().Advance(subject: Subject(layers: [Layer(slot: "right", item: "IT-07")]),
                elapsed: 1000, cursor: (5000, 2000), work: null);
        frame.Act.ShouldBe(expected: RigNames.BowFront);
        frame.BowStage.ShouldBe(expected: RigNames.BowAim);
        frame.BowDraw.ShouldBe(expected: 0);
        frame.LeftArrow.ShouldBeFalse();
        frame.RightArrow.ShouldBeFalse();
    }

    /// <summary>A committed shot releases the string, then nocks and draws the next arrow.</summary>
    [Fact]
    public void Bow_ShotRecoversAndNocksTheNextArrow()
    {
        RigMotion motion = Motion();
        EquipmentProjectionSubject shot = Subject(arrowReady: true, aim: (5000, Release), strikeAt: 1000,
                strikeUntil: 2000, layers: [Layer(slot: "left", item: "IT-07")]);
        RigFrame release = motion.Advance(subject: shot, elapsed: 1050, cursor: null, work: null);
        RigFrame empty = motion.Advance(subject: shot, elapsed: 1300, cursor: null, work: null);
        RigFrame nocking = motion.Advance(subject: shot, elapsed: 1750, cursor: null, work: null);
        release.BowStage.ShouldBe(expected: RigNames.BowRecovery);
        release.BowDraw.ShouldBe(expected: 0.5, tolerance: 0.0001);
        release.LeftArrow.ShouldBeFalse();
        empty.BowDraw.ShouldBe(expected: 0);
        nocking.BowDraw.ShouldBe(expected: 0.5, tolerance: 0.0001);
        nocking.LeftArrow.ShouldBeTrue();
        nocking.Act.ShouldBe(expected: RigNames.BowBack);
    }

    /// <summary>A dead actor plays the collapse once and stays down.</summary>
    [Fact]
    public void Death_CollapsesOverTheCollapseTime()
    {
        RigMotion motion = Motion();
        RigFrame falling = motion.Advance(subject: Subject(diedAt: 1000), elapsed: 1350, cursor: null, work: null);
        RigFrame down = motion.Advance(subject: Subject(diedAt: 1000), elapsed: 9000, cursor: null, work: "Build");
        falling.Full.ShouldBe(expected: RigNames.Death);
        falling.FullSeek.ShouldBe(expected: 0.5, tolerance: 0.0001);
        falling.FullMix.ShouldBe(expected: 1);
        down.FullSeek.ShouldBe(expected: 1);
        down.Tool.ShouldBeNull();
    }

    /// <summary>A hit shows as a short pulse that rises fast and fades.</summary>
    [Fact]
    public void Flinch_PulsesAfterAHit()
    {
        RigMotion motion = Motion();
        EquipmentProjectionSubject hit = Subject(flinchAt: 1000);
        motion.Advance(subject: hit, elapsed: 990, cursor: null, work: null).Flinch.ShouldBe(expected: 0);
        motion.Advance(subject: hit, elapsed: 1062, cursor: null, work: null).Flinch
                .ShouldBe(expected: 1, tolerance: 0.01);
        motion.Advance(subject: hit, elapsed: 1250, cursor: null, work: null).Flinch.ShouldBe(expected: 0);
    }

    /// <summary>Camp work shows as an action: carrying while walking, tools only while standing.</summary>
    [Fact]
    public void Work_ShowsTheCampAction()
    {
        RigFrame carry = Motion().Advance(subject: Subject(movement: "walk"), elapsed: 1000, cursor: null,
                work: "Carry");
        RigFrame build = Motion().Advance(subject: Subject(), elapsed: 1000, cursor: null, work: "Build");
        RigFrame walking = Motion().Advance(subject: Subject(movement: "walk"), elapsed: 1000, cursor: null,
                work: "Chop");
        RigFrame chop = Motion().Advance(subject: Subject(), elapsed: 1000, cursor: null, work: "Chop");
        RigFrame gather = Motion().Advance(subject: Subject(), elapsed: 1000, cursor: null, work: "Gather");
        carry.Act.ShouldBe(expected: RigNames.Carry);
        carry.Tool.ShouldBeNull();
        (build.Act, build.Tool, build.UpperMix).ShouldBe(expected: (RigNames.Hammer, RigNames.Hammer, 1.0));
        (walking.Act, walking.Tool).ShouldBe(expected: (null, null));
        (chop.Act, chop.Tool).ShouldBe(expected: (RigNames.Chop, RigNames.Axe));
        (gather.Full, gather.FullMix).ShouldBe(expected: (RigNames.Gather, 1.0));
    }

    /// <summary>The same snapshots always give the same poses.</summary>
    [Fact]
    public void Motion_IsDeterministic()
    {
        RigFrame first = Travel(speed: 3.0, stepMilliseconds: 33, steps: 30);
        RigFrame second = Travel(speed: 3.0, stepMilliseconds: 33, steps: 30);
        (second.GaitSeek, second.GaitBlend, second.IdleSeek).ShouldBe(
                expected: (first.GaitSeek, first.GaitBlend, first.IdleSeek));
    }

    /// <summary>Survivors wear the survivor rig; a hostile keeps one of the seven zombie rigs.</summary>
    [Fact]
    public void Bodies_MapActorsToRigs()
    {
        RigBodies.For(id: "survivor-03", hostile: false).ShouldBe(expected: "CH-01");
        string[] zombies = [.. Enumerable.Range(start: 0, count: 200).Select(selector: index =>
                RigBodies.For(id: "zombie-" + index, hostile: true))];
        zombies.Distinct(comparer: StringComparer.Ordinal).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: RigBodies.All.Skip(count: 1));
        RigBodies.For(id: "zombie-7", hostile: true).ShouldBe(expected: zombies[7]);
        RigBodies.ScenePath(body: "CH-04").ShouldBe(expected: "assets/characters/rig/ch04.tscn");
        _ = Should.Throw<ArgumentException>(actual: () => RigBodies.ScenePath(body: "CH-09"));
    }

    private const double WalkStride = 1.2;
    private const double Release = RigNames.ReleaseHeightSubunits;

    private static RigMotion Motion()
    {
        return new RigMotion(walkStride: WalkStride, jogStride: 1.6, runStride: 2.4, offset: 0,
                collapseMilliseconds: 700);
    }

    private static RigFrame Travel(double speed, int stepMilliseconds, int steps)
    {
        RigMotion motion = Motion();
        RigFrame frame = motion.Advance(subject: Subject(movement: "walk"), elapsed: 0, cursor: null, work: null);
        for (int step = 1; step <= steps; step++)
        {
            long elapsed = (long)step * stepMilliseconds;
            frame = motion.Advance(subject: Subject(movement: "walk", x: speed * elapsed), elapsed: elapsed,
                    cursor: null, work: null);
        }

        return frame;
    }

    private static EquipmentProjectionLayer Layer(string slot, string item)
    {
        return new EquipmentProjectionLayer(slot: slot, item: item, broken: false);
    }

    private static EquipmentProjectionSubject Subject(string movement = "idle", double x = 0,
            ImmutableArray<EquipmentProjectionLayer> layers = default, double? strikeAt = null,
            double? strikeUntil = null, (double x, double y)? aim = null, double? flinchAt = null,
            bool arrowReady = false, double? diedAt = null)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (x, 0), facing: 1,
                layers: layers.IsDefault ? [] : layers, crowned: false, hostile: false, movement: movement,
                strikeAt: strikeAt, strikeUntil: strikeUntil, aim: aim, flinchAt: flinchAt, arrowReady: arrowReady,
                diedAt: diedAt);
    }
}
