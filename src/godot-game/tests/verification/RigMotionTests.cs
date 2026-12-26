using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the rig motion outside of movement and fighting: standing, exhaustion, small acts, the bag, eating,
/// reaching, camp work and death.
/// </summary>
[Trait("Tier", "1")]
public sealed class RigMotionTests
{
    /// <summary>
    /// A standing actor breathes at rest with no action and no bow; two actors do not breathe in step.
    /// </summary>
    [Fact]
    public void Idle_ShowsIdleWithoutAction()
    {
        RigFrame frame = Motion().Advance(subject: Actor(), elapsed: 1000, cursor: null, work: null);
        frame.Loco.ShouldBe(expected: RigNames.Idle);
        (frame.UpperMix, frame.FullMix, frame.IdleBlend, frame.Width, frame.Head).ShouldBe(expected: (0, 0, 0, 1, 1));
        frame.BowStage.ShouldBe(expected: RigNames.BowInactive);
        frame.LocoSeek.ShouldBe(expected: 1);
        Motion(offset: 0.5).Advance(subject: Actor(), elapsed: 1000, cursor: null, work: null).LocoSeek
                .ShouldBe(expected: 4);
    }

    /// <summary>
    /// A calm actor does something small every 10 to 25 seconds, always from its first to its last pose, and it blinks
    /// now and then. Two machines that watch the same actor see the same.
    /// </summary>
    [Fact]
    public void Calm_FidgetsAndBlinks()
    {
        List<RigFrame> frames = Play(motion: Motion(offset: 0.37), from: 0, until: 300_000, step: 20,
                actor: _ => Actor());
        List<RigFrame> late = Play(motion: Motion(offset: 0.37), from: 60_000, until: 300_000, step: 20,
                actor: _ => Actor());
        int[] starts = [.. Enumerable.Range(start: 1, count: frames.Count - 1).Where(predicate: index =>
                frames[index].Loco is RigNames.Fidget && frames[index - 1].Loco is not RigNames.Fidget)];
        starts.Length.ShouldBeInRange(from: 12, to: 20);
        starts.ShouldAllBe(elementPredicate: index => frames[index].LocoSeek < 0.03);
        starts.Zip(second: starts.Skip(count: 1)).ShouldAllBe(elementPredicate: pair =>
                (pair.Second - pair.First) * 20 >= 9000 && (pair.Second - pair.First) * 20 <= 25000);
        starts.Select(selector: index => frames[index].Fidget).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: 3);
        frames[^1000..].Select(selector: frame => (frame.Loco, frame.LocoSeek, frame.Expression))
                .ShouldBe(expected: late[^1000..].Select(selector: frame => (frame.Loco, frame.LocoSeek,
                frame.Expression)));
        double shut = frames.Count(predicate: frame => frame.Expression is RigNames.Blink) / (double)frames.Count;
        shut.ShouldBeInRange(from: 0.02, to: 0.05);
    }

    /// <summary>Any action ends a small act at once.</summary>
    [Fact]
    public void Calm_EndsWithAnyAction()
    {
        RigMotion motion = Motion(offset: 0.37);
        long start = 0;
        while (motion.Advance(subject: Actor(), elapsed: start, cursor: null, work: null).Loco is not RigNames.Fidget)
        {
            start += 20;
        }

        motion.Advance(subject: Actor(strike: (start + 20, start + 720)), elapsed: start + 20, cursor: null, work: null)
                .Loco.ShouldBe(expected: RigNames.Idle);
    }

    /// <summary>
    /// An actor that runs out of stamina sinks into its steps, then leans on its thighs with an open mouth until it has
    /// recovered well above the point where that began. It does not flicker between the two.
    /// </summary>
    [Fact]
    public void Fatigue_LeansOnTheThighsUntilItRecovers()
    {
        RigMotion motion = Motion();
        List<RigFrame> run = Play(motion: motion, from: 0, until: 8000, step: 20, actor: time => Actor(movement: "walk",
                x: 3.0 * time, stamina: 100 - ((int)(time / 800) * 10)));
        List<RigFrame> rest = Play(motion: motion, from: 8020, until: 14000, step: 20, actor: time => Actor(x: 24000,
                stamina: Math.Min(val1: 100, val2: (int)((time - 8000) / 600) * 10)));
        run[200].Tired.ShouldBeLessThan(expected: 0.05);
        run[^1].Tired.ShouldBeGreaterThan(expected: 0.9);
        rest[50].IdleBlend.ShouldBe(expected: -1);
        rest[50].Expression.ShouldBe(expected: RigNames.Strain);
        int up = rest.FindIndex(startIndex: 50, match: frame => frame.IdleBlend > -1);
        up.ShouldBeInRange(from: 118, to: 124, customMessage: "it straightens up at 40 percent");
        rest.Skip(count: up).ShouldAllBe(elementPredicate: frame => frame.Expression != RigNames.Strain);
        rest[^1].IdleBlend.ShouldBe(expected: 0);
    }

    /// <summary>
    /// An exhausted runner that stops and starts again rises and sinks smoothly, and one that dies does not straighten
    /// up before it falls.
    /// </summary>
    [Fact]
    public void Fatigue_NeverJerksUpright()
    {
        RigMotion motion = Motion();
        List<RigFrame> frames = Play(motion: motion, from: 0, until: 4400, step: 10, actor: time =>
                Actor(movement: time % 3000 < 1500 ? "faster" : "idle", stamina: 0,
                        x: 4 * ((time / 3000 * 1500) + Math.Min(val1: time % 3000, val2: 1500))));
        frames.Zip(second: frames.Skip(count: 1)).ShouldAllBe(elementPredicate: pair =>
                Math.Abs(value: pair.Second.Tired - pair.First.Tired) < 0.11);
        frames[290].Tired.ShouldBe(expected: 0, customMessage: "a rested pose of its own while it stands");
        frames[^1].Tired.ShouldBeGreaterThan(expected: 0.95);
        List<RigFrame> fall = Play(motion: motion, from: 4410, until: 4700, step: 10,
                actor: _ => Actor(x: 11_600, diedAt: 4405));
        fall.Prepend(element: frames[^1]).Zip(second: fall).ShouldAllBe(elementPredicate: pair =>
                Math.Abs(value: pair.Second.Tired - pair.First.Tired) < 0.25);
        fall[^1].Tired.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The pose of standing out of breath fades out within 0.1 seconds of a start, and the tired walk takes over just
    /// as fast, so the body stays bent.
    /// </summary>
    [Fact]
    public void Fatigue_StaysBentAtAStart()
    {
        List<RigFrame> frames = Play(motion: Motion(), from: 0, until: 3400, step: 16, actor: time =>
                Actor(movement: time < 3000 ? "idle" : "walk", stamina: 0,
                        x: 3 * Math.Max(val1: 0, val2: time - 2984)));
        int start = frames.FindIndex(match: frame => frame.Loco is not "idle");
        double[] bent = [.. frames.Skip(count: start - 1).Select(selector: (frame, index) =>
                frame.Tired - (frame.IdleBlend * Math.Max(val1: 0, val2: 1 - (index * 0.16))))];
        bent.ShouldAllBe(elementPredicate: share => share > 0.75 && share < 1.25);
    }

    /// <summary>A zombie never pants.</summary>
    [Fact]
    public void Fatigue_NotForZombies()
    {
        RigFrame frame = Play(motion: Motion(), from: 0, until: 3000, actor: _ => Actor(hostile: true, stamina: 0))[^1];
        (frame.IdleBlend, frame.Tired).ShouldBe(expected: (0, 0));
        frame.Expression.ShouldBeNull();
    }

    /// <summary>
    /// The inventory opens as a motion: the pack swings to the front, the hand searches it, and at the end it swings
    /// back. The hands are empty meanwhile.
    /// </summary>
    [Fact]
    public void Bag_SwingsToTheFrontAndBack()
    {
        ImmutableArray<EquipmentProjectionLayer> layers = [Layer(slot: "backpack", item: "IT-23"),
            Layer(slot: "right", item: "IT-05")];
        RigMotion motion = Motion();
        List<RigFrame> open = Play(motion: motion, from: 1000, until: 5000, step: 10,
                actor: _ => Actor(layers: layers, bag: (1000, true)));
        List<RigFrame> close = Play(motion: motion, from: 5010, until: 6000, step: 10,
                actor: _ => Actor(layers: layers, bag: (5010, false)));
        (open[0].Act, open[54].Act, open[60].Act).ShouldBe(expected: ("bag_open", "bag_open", "bag_search"));
        (open[19].PackFront, open[20].PackFront, open[^1].PackFront).ShouldBe(expected: (false, true, true));
        open[300].ActSeek.ShouldBe(expected: (3.0 - 0.55) % 2, tolerance: 0.001);
        open.ShouldAllBe(elementPredicate: frame => frame.HideRight && frame.HideLeft);
        (close[0].Act, close[23].PackFront, close[24].PackFront).ShouldBe(expected: ("bag_close", true, false));
        close[39].ActSeek.ShouldBe(expected: 0.39, tolerance: 0.001);
        (close[^1].UpperMix, close[^1].HideRight).ShouldBe(expected: (0, false));
    }

    /// <summary>A bag that is closed again before it was open goes back from where it was.</summary>
    [Fact]
    public void Bag_ClosedEarly_GoesBackFromWhereItWas()
    {
        RigMotion motion = Motion();
        ImmutableArray<EquipmentProjectionLayer> layers = [Layer(slot: "backpack", item: "IT-24")];
        _ = Play(motion: motion, from: 1000, until: 1110, step: 10, actor: _ => Actor(layers: layers, bag: (1000,
                true)));
        RigFrame close = motion.Advance(subject: Actor(layers: layers, bag: (1120, false)), elapsed: 1120, cursor: null,
                work: null);
        close.Act.ShouldBe(expected: "bag_close");
        close.ActSeek.ShouldBe(expected: 0.32, tolerance: 0.001);
        close.PackFront.ShouldBeFalse();
    }

    /// <summary>
    /// Without a pack the hands search the pockets, and an actor that walks off closes on its upper body.
    /// </summary>
    [Fact]
    public void Bag_WithoutAPack_SearchesThePockets()
    {
        RigMotion motion = Motion();
        RigFrame open = Play(motion: motion, from: 1000, until: 2000, step: 10, actor: _ => Actor(bag: (1000,
                true)))[^1];
        List<RigFrame> walk = Play(motion: motion, from: 2010, until: 2200, step: 10,
                actor: time => Actor(movement: "walk", x: 3 * (time - 2000), bag: (2010, false)));
        (open.Act, open.PackFront).ShouldBe(expected: ("pocket_search", false));
        walk[^1].Act.ShouldBe(expected: "pocket_close");
        (walk[^1].UpperMix, walk[^1].FullMix, walk[^1].Loco).ShouldBe(expected: (1, 0, RigNames.Move));
    }

    /// <summary>
    /// Eating brings food to the mouth for one second, the food that was in the hand when there was some, and reaching
    /// takes 0.6 s. The near hand puts its weapon away for both.
    /// </summary>
    [Fact]
    public void Hands_EatAndReach()
    {
        RigMotion motion = Motion();
        _ = motion.Advance(subject: Actor(layers: [Layer(slot: "right", item: "IT-08")]), elapsed: 990, cursor: null,
                work: null);
        RigFrame bite = motion.Advance(subject: Actor(eatAt: 1000), elapsed: 1400, cursor: null, work: null);
        (bite.Act, bite.Food, bite.HideRight).ShouldBe(expected: (RigNames.Eat, "IT-08", true));
        bite.ActSeek.ShouldBe(expected: 0.4, tolerance: 0.001);
        RigFrame packed = Motion().Advance(subject: Actor(eatAt: 1000, layers: [Layer(slot: "right", item: "IT-05")]),
                elapsed: 1400, cursor: null, work: null);
        packed.Food.ShouldBe(expected: "IT-09");
        RigFrame reach = Motion().Advance(subject: Actor(reachAt: 1000), elapsed: 1300, cursor: null, work: null);
        (reach.Act, reach.HideRight, reach.Food).ShouldBe(expected: (RigNames.Reach, true, null));
        reach.ActSeek.ShouldBe(expected: 0.5, tolerance: 0.001);
        Motion().Advance(subject: Actor(reachAt: 1000), elapsed: 1600, cursor: null, work: null).Act.ShouldBeNull();
    }

    /// <summary>Camp work shows as an action: carrying while walking, tools only while standing.</summary>
    [Fact]
    public void Work_ShowsTheCampAction()
    {
        RigFrame carry = Work(work: "Carry", movement: "walk");
        RigFrame build = Work(work: "Build", movement: "idle");
        RigFrame walking = Work(work: "Chop", movement: "walk");
        RigFrame chop = Work(work: "Chop", movement: "idle");
        RigFrame gather = Work(work: "Gather", movement: "idle");
        (carry.Act, carry.Tool, carry.UpperMix, carry.FullMix).ShouldBe(expected: (RigNames.Carry, null, 1, 0));
        (build.Act, build.Tool, build.FullMix).ShouldBe(expected: (RigNames.Hammer, RigNames.Hammer, 1));
        (walking.Act, walking.Tool).ShouldBe(expected: (null, null));
        (chop.Act, chop.Tool, chop.HideRight).ShouldBe(expected: (RigNames.Chop, RigNames.Axe, true));
        (gather.Act, gather.UpperMix, gather.FullMix).ShouldBe(expected: (RigNames.Gather, 0, 1));
    }

    /// <summary>Two workers of the same task do not move in step.</summary>
    [Theory]
    [InlineData("Build", "idle", 1)]
    [InlineData("Chop", "idle", 1)]
    [InlineData("Carry", "walk", RigNames.CarrySeconds)]
    [InlineData("Gather", "idle", RigNames.GatherSeconds)]
    [InlineData("Forage", "idle", RigNames.ForageSeconds)]
    public void Work_FollowsTheActorsOwnClock(string work, string movement, double seconds)
    {
        double[] seeks = [.. new[] { 0, 0.25, 0.5 }.Select(selector: offset => Motion(offset: offset).Advance(
                subject: Actor(movement: movement), elapsed: 10_100, cursor: null, work: work).ActSeek)];
        seeks.ShouldAllBe(elementPredicate: seek => seek >= 0 && seek < seconds);
        ((seeks[1] - seeks[0] + seconds) % seconds).ShouldBe(expected: seconds / 4, tolerance: 0.001);
        ((seeks[2] - seeks[0] + seconds) % seconds).ShouldBe(expected: seconds / 2, tolerance: 0.001);
    }

    /// <summary>
    /// A forager kneels with empty hands and digs twice in every round of three seconds. Each dig is a beat 50 ms
    /// before the hand meets the ground, so its sound fits. The kneeling down, an unsteady frame and a gatherer give
    /// no beat.
    /// </summary>
    [Fact]
    public void Forage_DigsTwiceInEveryRound()
    {
        ImmutableArray<EquipmentProjectionLayer> hands = [Layer(slot: "right", item: "IT-05"),
            Layer(slot: "left", item: "IT-25")];
        RigMotion motion = Motion();
        _ = motion.Advance(subject: Actor(layers: hands), elapsed: 0, cursor: null, work: null);
        List<RigFrame> frames = Play(motion: motion, from: 10, until: 6000, step: 10,
                actor: _ => Actor(layers: hands), work: "Forage");
        RigFrame kneeling = frames[100];
        (kneeling.Act, kneeling.Tool, kneeling.UpperMix, kneeling.FullMix).ShouldBe(expected: (RigNames.Forage, null,
                0, 1));
        frames.ShouldAllBe(elementPredicate: frame => frame.HideLeft && frame.HideRight);
        int[] digs = [.. Enumerable.Range(start: 0, count: frames.Count).Where(predicate: index =>
                frames[index].Beats.Any(predicate: beat => beat.Kind is RigBeatKind.Dig))];
        int[] moments = [450, 1150, 3450, 4150];
        digs.Length.ShouldBe(expected: moments.Length);
        foreach ((int dig, int at) in digs.Zip(second: moments))
        {
            ((dig + 1) * 10).ShouldBeInRange(from: at, to: at + 10);
        }

        Play(motion: Motion(), from: 0, until: 6000, step: 10, actor: _ => Actor(), work: "Gather").ShouldAllBe(
                elementPredicate: frame => frame.Beats.IsEmpty);
        RigMotion late = Motion();
        _ = Play(motion: late, from: 0, until: 400, step: 10, actor: _ => Actor(), work: "Forage");
        late.Advance(subject: Actor(), elapsed: 2000, cursor: null, work: "Forage").Beats.ShouldBeEmpty();
    }

    /// <summary>
    /// A dying actor goes down from whatever it did, over the collapse time; what it held falls to the ground, and it
    /// makes no sound of its own.
    /// </summary>
    [Fact]
    public void Death_FallsFromTheLastPose()
    {
        RigMotion motion = Motion();
        _ = Play(motion: motion, from: 0, until: 990, step: 10, actor: time => Actor(movement: "walk", x: 3.0 * time));
        List<RigFrame> fall = Play(motion: motion, from: 1000, until: 2000, step: 10,
                actor: _ => Actor(x: 2970, diedAt: 995));
        fall[0].FullMix.ShouldBeInRange(from: 0.05, to: 0.3);
        fall[15].FullMix.ShouldBe(expected: 1);
        fall[35].ActSeek.ShouldBe(expected: 355 / Collapse, tolerance: 0.001);
        (fall[20].Drop, fall[^1].Drop, fall[^1].ActSeek).ShouldBe(expected: (0, 1, 1));
        fall.ShouldAllBe(elementPredicate: frame => frame.Act == RigNames.Death && frame.Beats.IsEmpty);
        fall[^1].Expression.ShouldBe(expected: RigNames.Blink);
        fall.FindIndex(match: frame => frame.Rests).ShouldBe(expected: 70, customMessage: "nothing moves any more");
        fall[69].Drop.ShouldBe(expected: 1);
    }

    /// <summary>A body that was dead before it was first seen lies there at once.</summary>
    [Fact]
    public void Death_SeenLate_LiesThere()
    {
        RigFrame frame = Motion().Advance(subject: Actor(diedAt: 1000), elapsed: 9000, cursor: null, work: "Build");
        (frame.Act, frame.ActSeek, frame.FullMix, frame.Drop).ShouldBe(expected: (RigNames.Death, 1, 1, 1));
        frame.Tool.ShouldBeNull();
        frame.Rests.ShouldBeTrue();
        Motion().Advance(subject: Actor(), elapsed: 9000, cursor: null, work: null).Rests.ShouldBeFalse();
    }

    /// <summary>The same snapshots always give the same poses.</summary>
    [Fact]
    public void Motion_IsDeterministic()
    {
        List<RigFrame> first = Play(motion: Motion(), from: 0, until: 3000, step: 33,
                actor: time => Actor(movement: "walk", x: 3.0 * time));
        List<RigFrame> second = Play(motion: Motion(), from: 0, until: 3000, step: 33,
                actor: time => Actor(movement: "walk", x: 3.0 * time));
        second.Select(selector: frame => (frame.LocoSeek, frame.GaitBlend, frame.Lean)).ShouldBe(
                expected: first.Select(selector: frame => (frame.LocoSeek, frame.GaitBlend, frame.Lean)));
    }

    /// <summary>
    /// Survivors wear the survivor rig, and each archetype has a body of its own. A hostile stand-in without an
    /// archetype looks like a shambler.
    /// </summary>
    [Fact]
    public void Bodies_MapActorsToRigs()
    {
        RigBodies.For(archetype: null, hostile: false).ShouldBe(expected: "CH-01");
        string[] archetypes = ["shambler", "runner", "brute", "armored", "spitter", "archer", "bloater"];
        archetypes.Select(selector: archetype => RigBodies.For(archetype: archetype, hostile: true))
                .ShouldBe(expected: ["CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08"]);
        RigBodies.For(archetype: null, hostile: true).ShouldBe(expected: "CH-02");
        _ = Should.Throw<ArgumentException>(actual: () => RigBodies.For(archetype: "ghoul", hostile: true));
        RigBodies.ScenePath(body: "CH-04").ShouldBe(expected: "assets/characters/rig/ch04.tscn");
        _ = Should.Throw<ArgumentException>(actual: () => RigBodies.ScenePath(body: "CH-09"));
    }

    /// <summary>
    /// The game positions the clips by lengths of its own. Every generated rig carries the real ones, and both agree.
    /// </summary>
    [Fact]
    public void Clips_HaveTheLengthsTheGameCountsWith()
    {
        (string[] Clips, double Seconds)[] lengths =
        [
            (["idle", "idle_tired", "idle_ready"], RigNames.IdleSeconds),
            (["fidget_a", "fidget_b", "fidget_c"], RigNames.FidgetSeconds),
            (["jump"], RigNames.JumpSeconds), (["land"], RigNames.LandSeconds), (["skid"], RigNames.SkidSeconds),
            (["carry"], RigNames.CarrySeconds), (["gather"], RigNames.GatherSeconds),
            (["forage"], RigNames.ForageSeconds),
            (["bag_open", "pocket_open"], RigNames.OpenSeconds),
            (["bag_search", "pocket_search"], RigNames.SearchSeconds),
            (["bag_close", "pocket_close"], RigNames.CloseSeconds),
            (["walk", "jog", "run", "back", "turn", "hammer", "chop", "spit", "eat", "reach", "death",
                "strike_right_punch_a", "strike_left_swing_b", "strike_both_thrust_swing", "bow_hold_front",
                "bow_drawn_back"], 1),
        ];
        foreach (string body in RigBodies.All)
        {
            string[] scene = File.ReadAllLines(path: Path.Combine(path1: ProofProtocol.Root,
                    path2: "src/godot-game/game", path3: RigBodies.ScenePath(body: body)));
            foreach ((string[] clips, double seconds) in lengths)
            {
                foreach (string clip in clips)
                {
                    scene.ShouldContain(expected: FormattableString.Invariant(
                            formattable: $"metadata/length_{clip} = {seconds}"),
                            comparer: StringComparer.Ordinal, customMessage: body);
                }
            }
        }
    }

    /// <summary>
    /// A figure in a crowd moves in every second or third frame only. Its next turn gives the steps of the whole wait,
    /// so nobody walks in silence and no step sounds twice.
    /// </summary>
    [Theory]
    [InlineData("walk", 1.5)]
    [InlineData("faster", 5)]
    public void Steps_InTurns_AreAllHeard(string movement, double speed)
    {
        int[] steps = [.. new[] { 16L, 32, 48, 96 }.Select(selector: step => Play(motion: Motion(offset: 0.13), from: 0,
                until: 4000, step: step, actor: time => Actor(movement: movement, x: speed * time)).Sum(selector:
                        frame => frame.Beats.Count(predicate: beat => beat.Kind is RigBeatKind.StepWalk
                                or RigBeatKind.StepRun)))];
        steps[0].ShouldBeGreaterThan(expected: 5);
        steps.ShouldAllBe(elementPredicate: count => Math.Abs(value: count - steps[0]) <= 1);
    }

    private static RigFrame Work(string work, string movement)
    {
        return Motion().Advance(subject: Actor(movement: movement), elapsed: 1000, cursor: null, work: work);
    }
}
