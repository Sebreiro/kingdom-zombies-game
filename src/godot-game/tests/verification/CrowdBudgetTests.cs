using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves which figures of a crowd exist, in which order they are built and when each of them moves.</summary>
[Trait("Tier", "1")]
public sealed class CrowdBudgetTests
{
    /// <summary>
    /// A figure is built within 28 u of the camera and kept up to 30 u, so one at the edge does not come and go.
    /// </summary>
    [Theory]
    [InlineData(28_000, true, true)]
    [InlineData(28_001, false, true)]
    [InlineData(30_000, false, true)]
    [InlineData(30_001, false, false)]
    public void Near_Boundaries_AreInclusive(int distance, bool near, bool keeps)
    {
        const double Camera = -7000;
        CrowdBudget.Near(x: Camera + distance, camera: Camera).ShouldBe(expected: near);
        CrowdBudget.Near(x: Camera - distance, camera: Camera).ShouldBe(expected: near);
        CrowdBudget.Keeps(x: Camera + distance, camera: Camera).ShouldBe(expected: keeps);
        CrowdBudget.Keeps(x: Camera - distance, camera: Camera).ShouldBe(expected: keeps);
    }

    /// <summary>
    /// The player's own character comes first, then the nearest, and equal distances follow the ID, whatever the order
    /// of the state is.
    /// </summary>
    [Fact]
    public void Build_Order_OwnSurvivorThenNearest()
    {
        EquipmentProjectionSubject[] subjects = [Zombie(id: "b", x: 3000), Zombie(id: "far", x: -9000),
            Zombie(id: "own", x: 20_000), Zombie(id: "a", x: -1000), Zombie(id: "B", x: -1000)];
        foreach (EquipmentProjectionSubject[] input in new[] { subjects, [.. subjects.Reverse()] })
        {
            CrowdBudget.Order(subjects: input, own: "own", camera: 1000).Select(selector: subject => subject.Id)
                    .ShouldBe(expected: ["own", "B", "a", "b", "far"]);
        }
    }

    /// <summary>
    /// The characters of the other players come right after the own one, so the label of a player who just joined does
    /// not stand there without a body. Camp survivors and zombies follow, however near they are.
    /// </summary>
    [Fact]
    public void Build_Order_PlayersComeBeforeTheCamp()
    {
        EquipmentProjectionSubject[] subjects = [Zombie(id: "near", x: 0), Player(id: "guest-2", x: 9000),
            Zombie(id: "far", x: 12_000), Player(id: "guest-1", x: -3000), Player(id: "own", x: 20_000)];
        foreach (string? own in new[] { "own", null })
        {
            CrowdBudget.Order(subjects: subjects, own: own, camera: 0).Select(selector: subject => subject.Id)
                    .ShouldBe(expected: own is null ? ["guest-1", "guest-2", "own", "near", "far"]
                            : ["own", "guest-1", "guest-2", "near", "far"]);
        }
    }

    /// <summary>A frame always builds one figure, and the next ones only while less than 3 ms are spent.</summary>
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 90_000, true)]
    [InlineData(1, 2999, true)]
    [InlineData(1, 3000, false)]
    [InlineData(7, 2999, true)]
    public void Build_Time_StopsAtTheLimit(int built, int microseconds, bool builds)
    {
        CrowdBudget.Builds(built: built, microseconds: microseconds).ShouldBe(expected: builds);
    }

    /// <summary>Sixteen rigs of a body wait for reuse, and the rig of a corpse never does.</summary>
    [Theory]
    [InlineData(0, false, true)]
    [InlineData(15, false, true)]
    [InlineData(16, false, false)]
    [InlineData(0, true, false)]
    public void Pool_IsBounded(int waiting, bool fallen, bool pools)
    {
        CrowdBudget.Pools(waiting: waiting, fallen: fallen).ShouldBe(expected: pools);
    }

    /// <summary>
    /// Up to 60 figures move in every frame, up to 120 in every second and more in every third. The turns go round
    /// evenly.
    /// </summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(60, 1)]
    [InlineData(61, 2)]
    [InlineData(120, 2)]
    [InlineData(121, 3)]
    [InlineData(300, 3)]
    public void Turns_Counts_ChangeAt60And120(int rigs, int every)
    {
        CrowdBudget.Every(rigs: rigs).ShouldBe(expected: every);
        List<bool[]> frames = Play(rigs: rigs, lengths: Enumerable.Repeat(element: 16, count: 60));
        for (int start = 0; start + every <= frames.Count; start++)
        {
            for (int rig = 0; rig < rigs; rig++)
            {
                int turns = frames.Skip(count: start).Take(count: every).Count(predicate: frame => frame[rig]);
                turns.ShouldBeGreaterThanOrEqualTo(expected: 1, customMessage: "rig " + rig + " at " + start);
                (rigs % every == 0 && turns > 1).ShouldBeFalse(customMessage: "rig " + rig + " at " + start);
            }
        }

        int[] loads = [.. frames.Select(selector: frame => frame.Count(predicate: turn => turn))];
        (loads.Max() - loads.Min()).ShouldBeLessThanOrEqualTo(expected: 1);
        loads.Max().ShouldBe(expected: (rigs + every - 1) / every);
    }

    /// <summary>
    /// The player's own character, a teammate and everybody in a strike or a flinch move in every frame, also among 300
    /// figures. Camp survivors without a player and calm zombies take turns.
    /// </summary>
    [Fact]
    public void Turns_Always_IgnoreTheLimit()
    {
        EquipmentProjectionSubject own = Actor();
        CrowdBudget.Always(subject: own, own: own.Id, elapsed: 1000).ShouldBeTrue();
        CrowdBudget.Always(subject: own, own: "survivor-02", elapsed: 1000).ShouldBeFalse();
        CrowdBudget.Always(subject: Player(), own: "survivor-02", elapsed: 1000).ShouldBeTrue();
        EquipmentProjectionSubject striker = Actor(hostile: true, strike: (1000, 2200));
        (long, bool)[] strike = [(999, false), (1000, true), (2199, true), (2200, false)];
        foreach ((long elapsed, bool always) in strike)
        {
            CrowdBudget.Always(subject: striker, own: null, elapsed: elapsed).ShouldBe(expected: always);
        }

        EquipmentProjectionSubject hit = Actor(hostile: true, flinchAt: 1000);
        (long, bool)[] flinch = [(999, false), (1000, true), (1299, true), (1300, false)];
        foreach ((long elapsed, bool always) in flinch)
        {
            CrowdBudget.Always(subject: hit, own: null, elapsed: elapsed).ShouldBe(expected: always);
        }

        (string, int, long)[] reactions =
                [("none", 0, 300), ("none", 8, 300), ("stagger", 16, 600), ("stagger", 0, 420)];
        foreach ((string effect, int push, long length) in reactions)
        {
            EquipmentProjectionSubject shaken = RigFightSamples.Fighter(hostile: true, hit: RigFightSamples.Hit(
                    effect: effect, push: push));
            CrowdBudget.Always(subject: shaken, own: null, elapsed: 1000).ShouldBeTrue();
            CrowdBudget.Always(subject: shaken, own: null, elapsed: 999 + length).ShouldBeTrue();
            CrowdBudget.Always(subject: shaken, own: null, elapsed: 1000 + length).ShouldBeFalse();
        }

        List<bool[]> frames = Play(rigs: 300, lengths: Enumerable.Repeat(element: 16, count: 30), always: 40);
        frames.ShouldAllBe(elementPredicate: frame => frame.Take(count: 40).All(predicate: turn => turn));
        frames.Skip(count: 1).ShouldAllBe(elementPredicate: frame => frame.Count(predicate: turn => turn) <= 40 + 87);
    }

    /// <summary>
    /// No figure waits longer than 250 ms of game time with frames of up to 130 ms, because the motion cuts a longer
    /// step and its sounds would be lost. A length of 0 stands for frames that change all the time.
    /// </summary>
    [Theory]
    [InlineData(16, 48)]
    [InlineData(50, 150)]
    [InlineData(90, 180)]
    [InlineData(130, 130)]
    [InlineData(0, 250)]
    public void Turns_LongFrames_WaitAtMost250Milliseconds(int length, int most)
    {
        var random = new Random(Seed: 813);
        int[] lengths = [.. Enumerable.Range(start: 0, count: 2000).Select(selector: _ =>
                length > 0 ? length : random.Next(minValue: 4, maxValue: 131))];
        List<bool[]> frames = Play(rigs: 300, lengths: lengths);
        int longest = 0;
        for (int rig = 0; rig < 300; rig++)
        {
            int waited = 0;
            for (int index = 0; index < frames.Count; index++)
            {
                waited += lengths[index];
                longest = Math.Max(val1: longest, val2: waited);
                waited = frames[index][rig] ? 0 : waited;
            }
        }

        longest.ShouldBeInRange(from: length > 0 ? most : 180, to: most);
    }

    /// <summary>A new figure and one from before a restored state move at once.</summary>
    [Fact]
    public void Turns_NewOrRestored_AreDue()
    {
        ImmutableArray<(bool, double)> rigs = [.. Enumerable.Repeat(element: (false, 16.0), count: 298),
            (false, double.PositiveInfinity), (false, -5000.0)];
        ImmutableArray<bool> turns = CrowdBudget.Turns(rigs: rigs, frame: 16);
        turns[^1].ShouldBeTrue();
        turns[^2].ShouldBeTrue();
        CrowdBudget.Turns(rigs: [.. Enumerable.Repeat(element: (false, -1.0), count: 300)], frame: 16)
                .ShouldAllBe(elementPredicate: turn => turn);
    }

    /// <summary>
    /// Runs a crowd through frames of these lengths in milliseconds and gets for each frame who moved. The first ones
    /// always move.
    /// </summary>
    private static List<bool[]> Play(int rigs, IEnumerable<int> lengths, int always = 0)
    {
        var frames = new List<bool[]>();
        double[] waited = new double[rigs];
        foreach (int length in lengths)
        {
            ImmutableArray<bool> turns = CrowdBudget.Turns(rigs: [.. waited.Select(selector: (wait, index) =>
                    (index < always, wait + length))], frame: length);
            for (int index = 0; index < rigs; index++)
            {
                waited[index] = turns[index] ? 0 : waited[index] + length;
            }

            frames.Add(item: [.. turns]);
        }

        return frames;
    }

    private static EquipmentProjectionSubject Zombie(string id, double x)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-02", at: (x, 0), facing: 1, layers: [],
                crowned: false, hostile: true, movement: "walk");
    }

    private static EquipmentProjectionSubject Player(string id = "survivor-01", double x = 0)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-01", at: (x, 0), facing: 1, layers: [],
                crowned: true, hostile: false, movement: "idle")
        {
            Binding = "peer.2",
        };
    }
}
