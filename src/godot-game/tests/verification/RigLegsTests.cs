using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the legs of a rigged actor: gaits, walking backward, turns, skids, jumps, the lean and the audible moments.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigLegsTests
{
    /// <summary>The walk cycle turns with the distance covered, so a planted foot does not slide.</summary>
    [Fact]
    public void Walk_CycleFollowsDistance()
    {
        RigFrame coarse = Travel(speed: 1.0, step: 50, until: 1000)[^1];
        RigFrame fine = Travel(speed: 1.0, step: 10, until: 1000)[^1];
        (coarse.Loco, coarse.GaitBlend).ShouldBe(expected: (RigNames.Move, 0));
        coarse.LocoSeek.ShouldBe(expected: 1.0 / WalkStride, tolerance: 0.001);
        fine.LocoSeek.ShouldBe(expected: coarse.LocoSeek, tolerance: 0.001);
    }

    /// <summary>A fast actor blends from the walk through the jog into the run.</summary>
    [Fact]
    public void Run_BlendsTowardTheRunGait()
    {
        Travel(speed: 1.5, step: 50, until: 2000)[^1].GaitBlend.ShouldBe(expected: 0);
        Travel(speed: 2.4, step: 50, until: 2000)[^1].GaitBlend.ShouldBeInRange(from: 0.4, to: 0.6);
        Travel(speed: 5.1, step: 50, until: 2000)[^1].GaitBlend.ShouldBeGreaterThan(expected: 1.95);
        Travel(speed: 5.1, step: 50, until: 50)[^1].GaitBlend.ShouldBeGreaterThan(expected: 1.95,
                customMessage: "the first step already runs");
    }

    /// <summary>An actor that walks against an obstacle keeps stepping at a plain walking pace.</summary>
    [Fact]
    public void Walk_BlockedActorStillSteps()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 0, until: 500, step: 250,
                actor: _ => Actor(movement: "walk"));
        frames[1].LocoSeek.ShouldBe(expected: 1.2 * 0.25 / WalkStride, tolerance: 0.001);
    }

    /// <summary>
    /// Walking backward covers the backward stride, and the change between forward and backward keeps the phase, so the
    /// legs go on where they are.
    /// </summary>
    [Fact]
    public void Back_KeepsThePhase()
    {
        RigMotion motion = Motion();
        List<RigFrame> ahead = Play(motion: motion, from: 0, until: 400, step: 10,
                actor: time => Actor(movement: "walk", x: 1.5 * time));
        List<RigFrame> behind = Play(motion: motion, from: 410, until: 800, step: 10,
                actor: time => Actor(movement: "back", x: 600 - (2.0 * (time - 400))));
        behind[0].Loco.ShouldBe(expected: RigNames.Back);
        Forward(from: ahead[^1].LocoSeek, to: behind[0].LocoSeek).ShouldBe(expected: 0.02 / BackStride,
                tolerance: 0.001);
        Forward(from: behind[0].LocoSeek, to: behind[^1].LocoSeek).ShouldBe(expected: 0.78 / BackStride,
                tolerance: 0.002);
    }

    /// <summary>
    /// An actor that stood steps off with one foot passing the other instead of in the middle of a stride.
    /// </summary>
    [Fact]
    public void Walk_AfterAStand_StepsOff()
    {
        RigMotion motion = Motion(offset: 0.95);
        _ = Play(motion: motion, from: 0, until: 500, actor: _ => Actor());
        RigFrame first = motion.Advance(subject: Actor(movement: "walk", x: 20), elapsed: 516, cursor: null,
                work: null);
        first.LocoSeek.ShouldBeInRange(from: 0.28, to: 0.31);
    }

    /// <summary>
    /// A turn on the spot takes about 0.22 s: the head looks first, the body narrows and changes its side half way, and
    /// the turn clip runs through it.
    /// </summary>
    [Fact]
    public void Turn_HeadLeadsAndTheBodyFollows()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 96, actor: _ => Actor());
        List<RigFrame> turn = Play(motion: motion, from: 100, until: 400, step: 10, actor: _ => Actor(facing: -1));
        int flip = turn.FindIndex(match: frame => frame.Facing == -1);
        flip.ShouldBeInRange(from: 9, to: 12);
        turn[flip - 1].Head.ShouldBeLessThan(expected: -0.9, customMessage: "the head already looks back");
        turn[flip].Head.ShouldBeGreaterThan(expected: 0.9);
        turn[flip].Width.ShouldBeLessThan(expected: 0.6);
        turn.Take(count: flip).ShouldAllBe(elementPredicate: frame => frame.Loco == RigNames.Turn);
        Smallest(frames: turn, value: frame => frame.Width).ShouldBeGreaterThan(expected: 0.3);
        RigFrame done = turn[^1];
        (done.Loco, done.Facing, done.Width, done.Head).ShouldBe(expected: (RigNames.Idle, -1, 1, 1));
    }

    /// <summary>A turn that is called back runs back the way it came.</summary>
    [Fact]
    public void Turn_CanChangeItsMind()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 96, actor: _ => Actor());
        RigFrame half = Play(motion: motion, from: 100, until: 150, step: 10, actor: _ => Actor(facing: -1))[^1];
        List<RigFrame> back = Play(motion: motion, from: 160, until: 300, step: 10, actor: _ => Actor(facing: 1));
        half.Loco.ShouldBe(expected: RigNames.Turn);
        back.ShouldAllBe(elementPredicate: frame => frame.Facing == 1);
        back[0].LocoSeek.ShouldBeLessThan(expected: half.LocoSeek);
        back[^1].Loco.ShouldBe(expected: RigNames.Idle);
    }

    /// <summary>
    /// A walker whose look changes keeps walking: until the body has changed its side the same legs go on, and after it
    /// they walk backward.
    /// </summary>
    [Fact]
    public void Turn_WhileWalking_KeepsTheLegsGoing()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 400, step: 10, actor: time => Actor(movement: "walk", x: 3.0 * time));
        List<RigFrame> turn = Play(motion: motion, from: 410, until: 800, step: 10,
                actor: time => Actor(movement: "back", x: 3.0 * time, facing: -1));
        turn.ShouldAllBe(elementPredicate: frame => frame.Loco == (frame.Facing == 1 ? RigNames.Move : RigNames.Back));
        turn[0].Facing.ShouldBe(expected: 1);
        turn[^1].Facing.ShouldBe(expected: -1);
    }

    /// <summary>A runner that stops skids for a moment, and any new step ends it.</summary>
    [Fact]
    public void Skid_StopsARunner()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        List<RigFrame> stop = Play(motion: motion, from: 510, until: 900, step: 10, actor: _ => Actor(x: 2550));
        stop[0].Loco.ShouldBe(expected: RigNames.Skid);
        stop[0].Beats.Select(selector: beat => beat.Kind).ShouldBe(expected: [RigBeatKind.Skid]);
        int still = stop.FindIndex(match: frame => frame.Loco is RigNames.Idle);
        still.ShouldBeInRange(from: 20, to: 30);
        stop[still - 1].LocoSeek.ShouldBe(expected: (still - 1) / 100.0, tolerance: 0.001);
        _ = Play(motion: motion, from: 910, until: 1400, step: 10,
                actor: time => Actor(movement: "faster", x: 2550 + (5.1 * (time - 900))));
        _ = motion.Advance(subject: Actor(x: 5049), elapsed: 1410, cursor: null, work: null);
        motion.Advance(subject: Actor(movement: "walk", x: 5079), elapsed: 1420, cursor: null, work: null).Loco
                .ShouldBe(expected: RigNames.Move);
    }

    /// <summary>A walker stops without a skid.</summary>
    [Fact]
    public void Skid_NotForAWalker()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "walk", x: 3.0 * time));
        motion.Advance(subject: Actor(x: 1500), elapsed: 510, cursor: null, work: null).Loco
                .ShouldBe(expected: RigNames.Idle);
    }

    /// <summary>
    /// Only a runner in motion brakes. One that has stood, however shortly after the sprint, steps off to the other
    /// side without a skid and without its sound.
    /// </summary>
    [Theory]
    [InlineData("faster", -1, 5000)]
    [InlineData("faster", -1, 300)]
    [InlineData("walk", -1, 5000)]
    [InlineData("back", 1, 5000)]
    public void Skid_NotAfterAStand(string movement, int facing, long stand)
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        _ = Play(motion: motion, from: 510, until: 500 + stand, step: 10, actor: _ => Actor(x: 2550));
        long start = 500 + stand;
        List<RigFrame> off = Play(motion: motion, from: start + 10, until: start + 600, step: 10,
                actor: time => Actor(movement: movement, x: 2550 - (4 * (time - start)), facing: facing));
        off.ShouldAllBe(elementPredicate: frame => frame.Loco != RigNames.Skid);
        off.SelectMany(selector: frame => frame.Beats).ShouldAllBe(elementPredicate: beat =>
                beat.Kind != RigBeatKind.Skid);
    }

    /// <summary>A runner that turns back brakes first, on the old side, and then runs the other way.</summary>
    [Fact]
    public void Skid_ReversesARunner()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        List<RigFrame> turn = Play(motion: motion, from: 510, until: 900, step: 10,
                actor: time => Actor(movement: "faster", x: 2550 - (5.1 * (time - 500)), facing: -1));
        (turn[0].Loco, turn[0].Facing).ShouldBe(expected: (RigNames.Skid, 1));
        int run = turn.FindIndex(match: frame => frame.Loco is RigNames.Move);
        run.ShouldBeInRange(from: 10, to: 16);
        turn[run].Facing.ShouldBe(expected: -1);
        turn.Skip(count: run).ShouldAllBe(elementPredicate: frame => frame.Loco == RigNames.Move);
        turn.Take(count: run).ShouldAllBe(elementPredicate: frame => frame.Loco == RigNames.Skid);
    }

    /// <summary>
    /// The pointer turns the actor a moment before the keys send it back; the runner still brakes until it has turned.
    /// </summary>
    [Fact]
    public void Skid_ReversesARunnerThatLooksBackFirst()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        _ = Play(motion: motion, from: 510, until: 520, step: 10, actor: time => Actor(movement: "back",
                x: 2550 + (2 * (time - 500)), facing: -1));
        List<RigFrame> turn = Play(motion: motion, from: 530, until: 900, step: 10,
                actor: time => Actor(movement: "faster", x: 2590 - (5.1 * (time - 520)), facing: -1));
        turn[0].Loco.ShouldBe(expected: RigNames.Skid);
        turn[0].Beats.Select(selector: beat => beat.Kind).ShouldContain(expected: RigBeatKind.Skid);
        int run = turn.FindIndex(match: frame => frame.Loco is RigNames.Move);
        run.ShouldBeInRange(from: 7, to: 13);
        turn.Skip(count: run).ShouldAllBe(elementPredicate: frame => frame.Loco == RigNames.Move);
    }

    /// <summary>A runner that is sent back without looking back brakes for a moment and then walks backward.</summary>
    [Fact]
    public void Skid_BeforeWalkingBackward()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        List<RigFrame> back = Play(motion: motion, from: 510, until: 900, step: 10,
                actor: time => Actor(movement: "back", x: 2550 - (2 * (time - 500))));
        back[0].Loco.ShouldBe(expected: RigNames.Skid);
        int walk = back.FindIndex(match: frame => frame.Loco is RigNames.Back);
        walk.ShouldBeInRange(from: 10, to: 15);
        back.Skip(count: walk).ShouldAllBe(elementPredicate: frame => frame.Loco == RigNames.Back);
    }

    /// <summary>A runner that stops and turns round at once brakes only until it faces the other way.</summary>
    [Fact]
    public void Skid_EndsWithTheTurn()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        List<RigFrame> stop = Play(motion: motion, from: 510, until: 900, step: 10,
                actor: _ => Actor(x: 2550, facing: -1));
        stop[0].Loco.ShouldBe(expected: RigNames.Skid);
        stop.Where(predicate: frame => frame.Loco is RigNames.Skid)
                .ShouldAllBe(elementPredicate: frame => frame.Facing == 1);
        stop.ShouldContain(elementPredicate: frame => frame.Loco == RigNames.Turn && frame.Facing == -1);
    }

    /// <summary>
    /// The jump clip starts at the take-off, follows the clock and holds its last pose in a long fall; then the actor
    /// lands, and a step ends the landing early.
    /// </summary>
    [Fact]
    public void Jump_FliesAndLands()
    {
        RigMotion motion = Motion();
        _ = motion.Advance(subject: Actor(), elapsed: 990, cursor: null, work: null);
        RigFrame start = motion.Advance(subject: Actor(movement: "jump"), elapsed: 1000, cursor: null, work: null);
        RigFrame later = motion.Advance(subject: Actor(movement: "jump", y: 1500), elapsed: 1200, cursor: null,
                work: null);
        _ = Play(motion: motion, from: 1400, until: 2200, step: 200, actor: _ => Actor(movement: "jump", y: 900));
        RigFrame fall = motion.Advance(subject: Actor(movement: "jump", y: 100), elapsed: 2400, cursor: null,
                work: null);
        RigFrame land = motion.Advance(subject: Actor(), elapsed: 2410, cursor: null, work: null);
        (start.Loco, start.LocoSeek).ShouldBe(expected: (RigNames.Air, 0));
        start.Beats.Single().Kind.ShouldBe(expected: RigBeatKind.Takeoff);
        later.LocoSeek.ShouldBe(expected: 0.2, tolerance: 0.0001);
        fall.LocoSeek.ShouldBe(expected: RigNames.JumpSeconds);
        (land.Loco, land.LocoSeek).ShouldBe(expected: (RigNames.Land, 0));
        land.Beats.Single().Kind.ShouldBe(expected: RigBeatKind.Land);
        land.Beats.Single().Strength.ShouldBe(expected: 0.5, tolerance: 0.001, customMessage: "a plain jump");
        motion.Advance(subject: Actor(movement: "walk", x: 300), elapsed: 2510, cursor: null, work: null).Loco
                .ShouldBe(expected: RigNames.Move);
    }

    /// <summary>A step ends the landing for good: an actor that stops again right after it just stands.</summary>
    [Fact]
    public void Land_DoesNotComeBack()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 90, step: 10, actor: _ => Actor(movement: "jump", y: 500));
        motion.Advance(subject: Actor(movement: "walk"), elapsed: 100, cursor: null, work: null).Loco
                .ShouldBe(expected: RigNames.Land);
        List<RigFrame> walk = Play(motion: motion, from: 110, until: 200, step: 10,
                actor: time => Actor(movement: "walk", x: 3 * (time - 100)));
        walk[^1].Loco.ShouldBe(expected: RigNames.Move);
        Play(motion: motion, from: 210, until: 500, step: 10, actor: _ => Actor(x: 300))
                .ShouldAllBe(elementPredicate: frame => frame.Loco == RigNames.Idle);
    }

    /// <summary>The body leans into a start, stands upright at a steady speed and leans back at a stop.</summary>
    [Fact]
    public void Lean_FollowsTheChangeOfSpeed()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 96, actor: _ => Actor());
        List<RigFrame> walk = Play(motion: motion, from: 100, until: 1500, step: 10,
                actor: time => Actor(movement: "walk", x: 3.0 * (time - 90)));
        List<RigFrame> stop = Play(motion: motion, from: 1510, until: 2500, step: 10, actor: _ => Actor(x: 4230));
        walk.Max(selector: frame => frame.Lean).ShouldBeInRange(from: 0.4, to: 1);
        walk[^1].Lean.ShouldBe(expected: 0, tolerance: 0.02);
        stop.Min(selector: frame => frame.Lean).ShouldBeInRange(from: -1, to: -0.4);
        stop[^1].Lean.ShouldBe(expected: 0, tolerance: 0.02);
        Largest(frames: walk, value: frame => frame.Lean).ShouldBeLessThan(expected: 0.1, customMessage: "no jump");
    }

    /// <summary>
    /// A foot that comes down sounds once, with the kind of its gait and a strength that grows with the speed.
    /// </summary>
    [Theory]
    [InlineData("walk", 1.7, "StepWalk")]
    [InlineData("faster", 5.1, "StepRun")]
    [InlineData("back", -2.0, "StepBack")]
    public void Steps_SoundWhenAFootComesDown(string movement, double speed, string kind)
    {
        List<RigFrame> frames = Travel(speed: speed, step: 16, until: 4000, movement: movement);
        RigBeat[] beats = [.. frames.SelectMany(selector: frame => frame.Beats)];
        double stride = movement is "back" ? BackStride : movement is "walk" ? WalkStride : RunStride;
        double steps = Math.Abs(value: speed) * 4 / stride * 2;
        beats.ShouldAllBe(elementPredicate: beat => beat.Kind.ToString() == kind);
        ((double)beats.Length).ShouldBe(expected: steps, tolerance: movement is "walk" ? 1.1 : 1);
        beats[^1].Strength.ShouldBe(expected: Math.Abs(value: speed) / (RunStride * 1.48), tolerance: 0.02);
        frames.ShouldAllBe(elementPredicate: frame => frame.Beats.Length <= 1);
        frames[0].Beats.ShouldBeEmpty(customMessage: "the first frame has no past");
    }

    /// <summary>A long gap in the clock makes no sound: nobody saw what happened in it.</summary>
    [Fact]
    public void Steps_SilentAfterATimeJump()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 500, step: 10, actor: time => Actor(movement: "faster",
                x: 5.1 * time));
        motion.Advance(subject: Actor(movement: "faster", x: 7650), elapsed: 1500, cursor: null, work: null).Beats
                .ShouldBeEmpty();
        motion.Advance(subject: Actor(movement: "jump", x: 7650), elapsed: 3500, cursor: null, work: null).Beats
                .ShouldBeEmpty();
    }

    private static List<RigFrame> Travel(double speed, int step, long until, string movement = "walk")
    {
        return Play(motion: Motion(), from: 0, until: until, step: step,
                actor: time => Actor(movement: movement, x: speed * time));
    }

    private static double Forward(double from, double to)
    {
        return to - from - Math.Floor(d: to - from);
    }

    private static double Smallest(List<RigFrame> frames, Func<RigFrame, double> value)
    {
        return frames.Min(selector: value);
    }

    private static double Largest(List<RigFrame> frames, Func<RigFrame, double> value)
    {
        return frames.Zip(second: frames.Skip(count: 1), resultSelector: (first, second) =>
                Math.Abs(value: value(arg: second) - value(arg: first))).Max();
    }
}
