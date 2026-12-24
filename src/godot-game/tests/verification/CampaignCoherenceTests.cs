using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the campaign is one coherent state: a run that is captured around any event restores to the same bytes
/// and goes on like a run that was never interrupted.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignCoherenceTests
{
    /// <summary>Lists every capture point with its instant or its time after the event.</summary>
    public static TheoryData<string, long> Points => [.. _points.Select(selector: row => (row.point, row.at))];

    /// <summary>
    /// The run of the first scheduled night is captured in the publication of the dusk. A second session restores it
    /// and stays equal to the first one, which was never restored.
    /// </summary>
    [Fact]
    public void NightTwo_CapturedAtTheDusk_ContinuesTheSame()
    {
        FoundationSession run = At(instant: Dusk);
        FoundationSession restored = Load(fresh: Empty, data: run.CaptureRunSnapshot());
        restored.CaptureRunSnapshot().ShouldBe(expected: run.CaptureRunSnapshot());
        Root(session: restored).Campaign.LastZombie.ShouldBe(expected: 2);
        CampCoherenceTests.LockStep(first: run, second: restored, steps: [.. _later, 1000, 60_000]);
        Root(session: restored).Campaign.LastZombie.ShouldBe(expected: 12);
    }

    /// <summary>
    /// The four runs that the tests start from have not ended, and they have the zombies that their points need: none
    /// before the first scheduled night, and one on each side later.
    /// </summary>
    [Fact]
    public void Baselines_HaveWhatThePointsNeed()
    {
        for (int index = 0; index < _baselines.Value.Length; index++)
        {
            RunPublication root = Root(session: Load(fresh: Empty, data: _baselines.Value[index]));
            root.ElapsedMilliseconds.ShouldBe(expected: _starts[index]);
            root.Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
            string[] living = [.. Living(root: root).Select(selector: row => row.SourceId)];
            living.Any(predicate: id => id is "left.portal.1").ShouldBe(expected: index > 1);
            living.Any(predicate: id => id is "right.portal.1").ShouldBe(expected: index > 1);
        }
    }

    /// <summary>
    /// Every capture point is what its name says, and a new session restores it to the same bytes: 1 ms before, at and
    /// 1 ms after each dusk and dawn, and around each event.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Points))]
    public void Phase08_E152_EveryBoundary_RestoresToEqualBytes(string point, long at)
    {
        (FoundationSession run, Func<FoundationSession> fresh) = Reach(point: point, at: at);
        Facts(root: Root(session: run)).ShouldBe(expected: _points.Single(predicate: row => row.at == at
                && CampOrderTests.Same(left: row.point, right: point)).facts);
        byte[] captured = run.CaptureRunSnapshot();
        FoundationSession restored = Load(fresh: fresh, data: captured);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        restored.Snapshot.Revision.ShouldBe(expected: run.Snapshot.Revision);
        run.CaptureRunSnapshot().ShouldBe(expected: captured);
    }

    /// <summary>
    /// From every capture point the restored run and the run that went on without a break have the same bytes after
    /// each step: the same queue, release progress, zombies, items, orders and retreat.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Points))]
    public void Phase08_E155_RestoredRun_EqualsTheControl(string point, long at)
    {
        (FoundationSession run, Func<FoundationSession> fresh) = Reach(point: point, at: at);
        FoundationSession restored = Load(fresh: fresh, data: run.CaptureRunSnapshot());
        CampCoherenceTests.LockStep(first: run, second: restored, steps: _later);
    }

    /// <summary>
    /// The captures before and after one command, or before and after a dawn, both restore. The first one takes the
    /// command from its own revision with the same result. The second one answers the repeated command as a replay and
    /// never does it again. Both go on like the run that was not restored.
    /// </summary>
    [Theory]
    [InlineData("strike")]
    [InlineData("send")]
    [InlineData("recall")]
    [InlineData("continue")]
    [InlineData("dawn 3")]
    public void Phase08_E153_NeighbouringRevisions_BothContinue(string command)
    {
        (FoundationSession run, Func<FoundationSession> fresh, Func<FoundationSession, string> act, string answer,
                string repeated) = Command(name: command);
        byte[] before = run.CaptureRunSnapshot();
        long revision = run.Snapshot.Revision;
        act(arg: run).ShouldBe(expected: answer);
        byte[] after = run.CaptureRunSnapshot();
        run.Snapshot.Revision.ShouldBe(expected: revision + 1);

        FoundationSession first = Load(fresh: fresh, data: before);
        FoundationSession second = Load(fresh: fresh, data: after);
        (first.Snapshot.Revision, second.Snapshot.Revision).ShouldBe(expected: (revision, revision + 1));
        act(arg: first).ShouldBe(expected: answer);
        first.CaptureRunSnapshot().ShouldBe(expected: after);
        if (repeated.Length > 0)
        {
            act(arg: second).ShouldBe(expected: repeated);
        }

        second.CaptureRunSnapshot().ShouldBe(expected: after);
        CampCoherenceTests.LockStep(first: run, second: second, steps: _later);
        foreach (long step in _later)
        {
            first.Step(elapsedMilliseconds: step);
        }

        first.CaptureRunSnapshot().ShouldBe(expected: run.CaptureRunSnapshot());
    }

    /// <summary>
    /// A zombie walked into its portal while a tower aimed at it and its own arrow was in the air. The arrow keeps a
    /// source without a row, nothing else names the zombie, and the run restores and goes on.
    /// </summary>
    [Fact]
    public void ExitedZombie_UnderATowersAim_Restores()
    {
        FoundationSession run = Exit(after: 142);
        RunPublication before = Root(session: run);
        before.Camp.Guards.Slots.ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
        before.Combat.Arrows.ShouldContain(elementPredicate: row => row.SourceId == First);
        before.Inventory.CarriedBy(survivorId: First).ShouldNotBeEmpty();
        run.Step(elapsedMilliseconds: 16);
        FoundationSession restored = Load(fresh: Field, data: run.CaptureRunSnapshot());
        RunPublication gone = Root(session: restored);
        gone.Combat.Arrows.ShouldContain(elementPredicate: row => row.SourceId == First);
        gone.Campaign.Zombies.ShouldBeEmpty();
        gone.Campaign.LastZombie.ShouldBe(expected: 1);
        gone.Population.Survivors.ShouldAllBe(elementPredicate: row => !row.Hostile);
        gone.World.Hostiles.ShouldBeEmpty();
        gone.Camp.Guards.Slots.ShouldAllBe(elementPredicate: row => row.TargetId != First);
        gone.Inventory.CarriedBy(survivorId: First).ShouldBeEmpty();
        CampCoherenceTests.LockStep(first: run, second: restored, steps: [.. Enumerable.Repeat(element: 100L,
                count: 12)]);
        Root(session: restored).Camp.Guards.Attackers.ShouldBeEmpty();
    }

    /// <summary>
    /// The largest regular wave of the table is captured in the middle of its release. The restored run sends the same
    /// rest with the same items.
    /// </summary>
    [Fact]
    public void LargeWave_CapturedInRelease_ContinuesTheSame()
    {
        FoundationSession run = Siege();
        ImmutableArray<StageSettings> stages = _definitions.Value.Campaign.Progression.Stages;
        int largest = stages.Max(selector: stage => stage.Regular);
        int day = Enumerable.Range(start: 2, count: 100).First(predicate: number => stages[
                _definitions.Value.Campaign.Progression.StageIndex(day: number)].Regular == largest);
        ZombieRetreatTests.SetClock(session: run, at: ((day - 1) * 900_000L) + 599_000);
        run.Step(elapsedMilliseconds: 1000);
        run.Step(elapsedMilliseconds: 30_000);
        RunPublication root = Root(session: run);
        root.Campaign.Waves.Select(selector: wave => (wave.Kind, wave.Inputs.Count, wave.Released)).ShouldBe(expected:
        [
            (WaveKind.Regular, largest, (largest / 3) + 1), (WaveKind.Regular, largest, (largest / 3) + 1),
        ]);
        FoundationSession restored = Load(fresh: Empty, data: run.CaptureRunSnapshot());
        restored.CaptureRunSnapshot().ShouldBe(expected: run.CaptureRunSnapshot());
        CampCoherenceTests.LockStep(first: run, second: restored, steps: [1, 99, 900, 5000]);
        Root(session: restored).Campaign.LastZombie.ShouldBeGreaterThan(expected: root.Campaign.LastZombie);
    }

    private const string First = SpitAndAcidTests.First;
    private const string Player = SurvivorsMeleeTests.Owner;
    private const string Last = CampVictoryTests.Last;
    private const long Dawn = 900_000;
    private const long Dusk = 1_500_000;

    /// <summary>The times of the four runs that every test of the siege starts from.</summary>
    private static readonly ImmutableArray<long> _starts = [889_000, 1_489_000, 1_790_000, 2_690_000];

    /// <summary>The steps after a capture: small ones first, one far step last.</summary>
    private static readonly ImmutableArray<long> _later = [1, 1, 98, 100, 250, 250, 1000, 2000, 5000, 60_000];

    private static readonly Lazy<RunDefinitions> _definitions = new(valueFactory: () => RunDefinitions.Load(
            read: SurvivorsLoadTests.Resource));

    private static readonly Lazy<ImmutableArray<byte[]>> _baselines = new(valueFactory: Prepare);

    /// <summary>
    /// The capture points and what each one must show: day, waves with their released zombies, living zombies by mode,
    /// rows of dead ones, flying and ended shots, orders, and the outcome.
    /// </summary>
    private static readonly ImmutableArray<(string point, long at, string facts)> _points =
    [
        ("dawn 2", 899_999, "day 1"),
        ("dawn 2", 900_000, "day 2"),
        ("dawn 2", 900_001, "day 2"),
        ("night 2", 1_499_999, "day 2"),
        ("night 2", 1_500_000, "day 2, regular.2.left.portal.1 1/6, regular.2.right.portal.1 1/6, attack 2"),
        ("night 2", 1_500_001, "day 2, regular.2.left.portal.1 1/6, regular.2.right.portal.1 1/6, attack 2"),
        ("dawn 3", 1_799_999, "day 2, attack 4, dead 8, ended 2"),
        ("dawn 3", 1_800_000, "day 3, retreat 4, dead 8, ended 2"),
        ("dawn 3", 1_800_001, "day 3, retreat 4, dead 8, ended 2"),
        ("portal hit", 0, "day 1, defense.left.portal.1.1 0/6"),
        ("portal hit", 1999, "day 1, defense.left.portal.1.1 0/6"),
        ("portal hit", 2000, "day 1, defense.left.portal.1.1 1/6, attack 1"),
        ("destruction", 0,
                "day 1, defense.left.portal.1.1 1/6, retaliation.right.portal.1.left.portal.1 0/6, "
                        + "retaliation.right.portal.1.right.portal.2 1/6, attack 2"),
        ("destruction", 8999,
                "day 2, defense.left.portal.1.1 6/6, retaliation.right.portal.1.left.portal.1 0/6, "
                        + "retaliation.right.portal.1.right.portal.2 1/6, retreat 7"),
        ("destruction", 9000,
                "day 2, retaliation.right.portal.1.left.portal.1 1/6, "
                        + "retaliation.right.portal.1.right.portal.2 1/6, attack 1, retreat 7"),
        ("destruction", 9001,
                "day 2, retaliation.right.portal.1.left.portal.1 1/6, "
                        + "retaliation.right.portal.1.right.portal.2 1/6, attack 1, retreat 7"),
        ("release", 7000, "day 1, defense.left.portal.1.1 4/6, attack 4"),
        ("stage change", 2_699_000, "day 3, defense.left.portal.1.2 0/6, attack 4, dead 30, ended 3"),
        ("stage change", 2_700_000, "day 4, defense.left.portal.1.2 0/6, retreat 4, dead 30, shots 3"),
        ("stage change", 2_701_000, "day 4, defense.left.portal.1.2 1/6, attack 1, retreat 3, dead 31, ended 3"),
        ("squad paid", 0, "day 1, Outbound"),
        ("squad out", 10_000, "day 1, Outbound"),
        ("squad back", 11_000, "day 1, Returning"),
        ("exit under aim", 142, "day 2, retreat 1, shots 2"),
        ("exit under aim", 158, "day 2, shots 2"),
        ("corpse gone", 0, "day 2, dead 1"),
        ("corpse gone", 1, "day 2"),
        ("victory", 0, "day 1, won 700"),
        ("continue", 0, "day 1, won 700, closed"),
        ("defeat", 0, "day 1, lost 700"),
        ("defeat after victory", 0, "day 1, won 700, lost 1700"),
        ("fractions", 100, "day 1, defense.right.portal.1.1 0/6, attack 1, shots 2"),
        ("fractions", 1700, "day 1, defense.right.portal.1.1 0/6, attack 1, shots 1, ended 1"),
    ];

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    private static FoundationSession Siege()
    {
        return Mode(mode: "camp-siege");
    }

    /// <summary>Gives a new session without a test setup. It can load every run with the tables of the game.</summary>
    private static FoundationSession Empty()
    {
        return new FoundationSession(sessionId: "empty", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation, definitions: _definitions.Value, authoredCamp: true);
    }

    private static FoundationSession LastPortal()
    {
        return Mode(mode: "camp-last-portal");
    }

    /// <summary>Gives a run whose only survivor stands far on the left side.</summary>
    private static FoundationSession Field()
    {
        return SpitAndAcidTests.Field(person: -30_000);
    }

    private static FoundationSession Mode(string mode)
    {
        return CampCombatFixture.CreateCamp(mode: mode, sessionId: "scenario", playerId: "host", actorId: "actor",
                definitions: _definitions.Value);
    }

    private static FoundationSession Load(Func<FoundationSession> fresh, byte[] data)
    {
        FoundationSession session = fresh();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    /// <summary>
    /// Plays the siege once and keeps the bytes of its four starts. Around every dusk and dawn the steps are small.
    /// In the third night they are 5 s long, so the camp holds until its end. Two hits 60 s before the last start bring
    /// defenders to both sides, because the zombies of that night are dead.
    /// </summary>
    private static ImmutableArray<byte[]> Prepare()
    {
        FoundationSession run = Siege();
        List<byte[]> bytes = [];
        foreach (long start in _starts)
        {
            if (start == _starts[^1])
            {
                Walk(run: run, to: start - 60_000, far: 5000);
                Hit(run: run, portal: "left.portal.1", damage: 1);
                Hit(run: run, portal: Last, damage: 1, sequence: 2);
            }

            Walk(run: run, to: start, far: start == _starts[^1] ? 5000 : 60_000);
            bytes.Add(item: run.CaptureRunSnapshot());
        }

        return [.. bytes];
    }

    /// <summary>Steps a run to an instant: with 1 s within 10 s of a dusk or dawn, else with the far step.</summary>
    private static void Walk(FoundationSession run, long to, long far)
    {
        long at = CampCoherenceTests.Elapsed(session: run);
        while (at < to)
        {
            long phase = at % Dawn;
            long next = phase < 10_000 || phase is >= 590_000 and < 610_000 or >= 890_000 ? 1000
                    : Math.Min(val1: far, val2: (phase < 590_000 ? 590_000 : 890_000) - phase);
            next = Math.Min(val1: next, val2: to - at);
            run.Step(elapsedMilliseconds: next);
            at += next;
        }
    }

    /// <summary>
    /// Goes on from the last start before an instant. The last step is 500 ms, so it can cross a dusk or dawn.
    /// </summary>
    private static FoundationSession At(long instant)
    {
        int index = _starts.Count(predicate: start => start < instant) - 1;
        FoundationSession run = Load(fresh: Empty, data: _baselines.Value[index]);
        Walk(run: run, to: instant - 500, far: 1000);
        run.Step(elapsedMilliseconds: 500);
        Root(session: run).ElapsedMilliseconds.ShouldBe(expected: instant);
        return run;
    }

    /// <summary>
    /// Brings a run to a capture point by the ways of the game and of the test driver. The second value makes a new
    /// session that can load it.
    /// </summary>
    private static (FoundationSession run, Func<FoundationSession> fresh) Reach(string point, long at)
    {
        return point switch
        {
            "dawn 2" or "night 2" or "dawn 3" => (At(instant: at), Empty),
            "portal hit" or "release" => (Provoked(after: at), Empty),
            "destruction" => (Destroyed(after: at), Empty),
            "stage change" => (Staged(instant: at), Empty),
            "squad paid" or "squad out" or "squad back" => (Sent(after: at), Empty),
            "exit under aim" => (Exit(after: at), Field),
            "corpse gone" => (Fallen(after: at), Field),
            "fractions" => (Shots(after: at), Empty),
            _ => (Ended(how: point), Empty),
        };
    }


    /// <summary>Hits a portal once with the request of the test driver.</summary>
    private static void Hit(FoundationSession run, string portal, decimal damage, long sequence = 1)
    {
        Dispatch(run: run, kind: "fixture-portal-attack", request: new
        {
            Target = portal,
            Damage = damage,
        }, sequence: sequence).ShouldBe(expected: "Accepted");
    }

    /// <summary>Sends one request of the player and gives the answer, with a mark when it was a replay.</summary>
    private static string Dispatch(FoundationSession run, string kind, object request, long sequence = 1)
    {
        (string status, bool replayed, _) = run.DispatchRunAction(identity: (run.Snapshot.SessionId, "local", "host"),
                key: (Player, 1, sequence), kind: kind, request: JsonSerializer.SerializeToElement(value: request));
        return replayed ? status + " again" : status;
    }

    /// <summary>Hits the first left portal at 889,000 ms and goes on for a time.</summary>
    private static FoundationSession Provoked(long after)
    {
        FoundationSession run = Load(fresh: Siege, data: _baselines.Value[0]);
        Hit(run: run, portal: "left.portal.1", damage: 1);
        run.Step(elapsedMilliseconds: after);
        return run;
    }

    /// <summary>
    /// Destroys the first right portal while the first left one sends its defenders for 9,000 ms more. So one of the
    /// two sources is busy, and the other one starts at once.
    /// </summary>
    private static FoundationSession Destroyed(long after)
    {
        FoundationSession run = Provoked(after: 3000);
        Hit(run: run, portal: Last, damage: 10_000, sequence: 2);
        run.Step(elapsedMilliseconds: after);
        return run;
    }

    /// <summary>
    /// Hits a portal at 2,699,000 ms. Its wave is ready at 2,701,000, after the dawn of the next stage.
    /// </summary>
    private static FoundationSession Staged(long instant)
    {
        FoundationSession run = Load(fresh: Siege, data: _baselines.Value[3]);
        Walk(run: run, to: Dawn * 3 - 1000, far: 1000);
        Hit(run: run, portal: "left.portal.1", damage: 1, sequence: 3);
        Walk(run: run, to: instant, far: 1000);
        return run;
    }

    /// <summary>
    /// Pays a squad at the left rally. After 10 s it is outside the camp, and then the player calls it back.
    /// </summary>
    private static FoundationSession Sent(long after)
    {
        FoundationSession run = RallyOrderTests.Ready();
        Send(run: run).ShouldBe(expected: "Accepted");
        for (long at = 0; at < after; at += 1000)
        {
            if (at == 10_000)
            {
                Recall(run: run).ShouldBe(expected: "Accepted");
            }

            run.Step(elapsedMilliseconds: 1000);
        }

        return run;
    }

    private static string Send(FoundationSession run)
    {
        return Dispatch(run: run, kind: "camp-assault", request: new
        {
            Rally = "left.rally",
            Price = 25,
            Target = "left.portal.1",
        });
    }

    private static string Recall(FoundationSession run)
    {
        return Dispatch(run: run, kind: "camp-recall", request: new
        {
            Rally = "left.rally",
            Order = "assault.left.1",
        }, sequence: 2);
    }

    /// <summary>
    /// Lets an archer in retreat shoot at the tower that aims at it, 200 subunits before its portal. After 158 ms it is
    /// gone and its arrow still flies.
    /// </summary>
    private static FoundationSession Exit(long after)
    {
        FoundationSession run = Field();
        run.Step(elapsedMilliseconds: 1);
        _ = ZombieArchetypeTests.Zombie(session: run, archetype: "archer", x: SpitAndAcidTests.Local(at: 90_000),
                health: 1000);
        foreach ((string item, string slot, int quantity) in new[]
        {
            ("IT-12", "legs", 1), ("IT-07", "right-hand", 1), ("IT-02", "left-hand", 30),
        })
        {
            _ = SurvivorsMeleeTests.Equip(session: run, id: item, slot: slot, owner: First, quantity: quantity);
        }

        _ = SpitAndAcidTests.Raise(session: run, id: "right.tower.2", at: 82_000);
        CampOrderTests.EditStructure(session: run, id: "right.tower.2", edit: row => row["X"] = 82_000);
        ZombieRetreatTests.SetClock(session: run, at: Dawn - 1000);
        foreach (long step in new[] { 0, 100, 800, 100, 7000 })
        {
            run.Step(elapsedMilliseconds: step);
        }

        run.AttackUncontrolled(survivorId: First, sequence: 1, aim: new CombatAim(x: 82_000, y: 1250)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        run.Step(elapsedMilliseconds: after);
        return run;
    }

    /// <summary>
    /// Kills a zombie without items and waits until its empty corpse is gone. The next step drops its row.
    /// </summary>
    private static FoundationSession Fallen(long after)
    {
        FoundationSession run = Field();
        ZombieRetreatTests.SetClock(session: run, at: Dawn + 5000);
        _ = SpitAndAcidTests.Add(session: run, archetype: "shambler", at: 60_000);
        run.TryUpdateVitals(survivorId: First, health: 5, stamina: 100).ShouldBeTrue();
        CampOrderTests.Seed(session: run, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Player, x: SpitAndAcidTests.Local(at: 59_500));
            CampSafetyTests.Survivor(root: root, id: Player)["Facing"] = 1;
        });
        run.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.ShouldHaveSingleItem().Lethal
                .ShouldBeTrue();
        SpitAndAcidTests.Place(session: run, id: Player, at: -30_000);
        run.Step(elapsedMilliseconds: 180_000);
        run.Step(elapsedMilliseconds: after);
        return run;
    }

    /// <summary>Ends a run with one living portal: won, won and closed, lost, or won and then lost.</summary>
    private static FoundationSession Ended(string how)
    {
        FoundationSession run = LastPortal();
        run.Step(elapsedMilliseconds: 700);
        if (how is not "defeat")
        {
            Hit(run: run, portal: Last, damage: 10_000);
            run.Step(elapsedMilliseconds: how is "victory" ? 0 : 1000);
        }

        if (how is "continue")
        {
            run.DismissVictory(bindingId: "local").ShouldBeTrue();
        }
        else if (how is not "victory")
        {
            CampDefeatTests.Batter(session: run, health: 0);
        }

        return run;
    }

    /// <summary>
    /// Takes half a point from a portal. A stand-in shoots at a survivor, and a spitter spits at another one.
    /// </summary>
    private static FoundationSession Shots(long after)
    {
        FoundationSession run = LastPortal();
        run.Step(elapsedMilliseconds: 1);
        _ = ZombieArchetypeTests.Zombie(session: run, archetype: "spitter", x: CampOrderTests.Relative(session: run,
                x: 5000));
        Hit(run: run, portal: Last, damage: 0.5m);
        Dispatch(run: run, kind: "fixture-attack", request: new
        {
            Target = RunCombatFixture.CampRanged,
            Survivor = "survivor-02",
        }, sequence: 2).ShouldBe(expected: "Accepted");
        run.Step(elapsedMilliseconds: after);
        return run;
    }

    /// <summary>
    /// Gives a run one command before its effect, a way to load it, the command, its answer and the answer of a repeat.
    /// A dawn is no command, so nobody can repeat it.
    /// </summary>
    private static (FoundationSession run, Func<FoundationSession> fresh, Func<FoundationSession, string> act,
            string answer, string repeated) Command(string name)
    {
        switch (name)
        {
            case "strike":
                FoundationSession striker = LastPortal();
                striker.Step(elapsedMilliseconds: 1000);
                CampOrderTests.Seed(session: striker, edit: root =>
                {
                    CampSafetyTests.Move(root: root, id: Player, x: CampOrderTests.Relative(session: striker,
                            x: 99_000));
                    CampSafetyTests.Survivor(root: root, id: Player)["Facing"] = 1;
                });
                return (striker, Empty, Strike, "Accepted", "Accepted again");
            case "send":
                return (RallyOrderTests.Ready(), Empty, Send, "Accepted", "Accepted again");
            case "recall":
                return (Sent(after: 10_000), Empty, Recall, "Accepted", "Accepted again");
            case "continue":
                return (Ended(how: "victory"), Empty, session => session.DismissVictory(bindingId: "local")
                        ? "closed" : "nothing", "closed", "nothing");
            default:
                return (At(instant: (Dawn * 2) - 1), Empty, session =>
                {
                    session.Step(elapsedMilliseconds: 1);
                    return "";
                }, "", "");
        }
    }

    private static string Strike(FoundationSession run)
    {
        return Dispatch(run: run, kind: "attack", request: new
        {
            AimX = (double?)null,
            AimY = (double?)null,
        });
    }

    /// <summary>Lists the records of the zombies that live.</summary>
    private static ZombieRecord[] Living(RunPublication root)
    {
        return [.. root.Campaign.Zombies.Where(predicate: record => root.Population.Survivors.Any(predicate: row =>
                row.Health > 0 && CampOrderTests.Same(left: row.Id, right: record.Id)))];
    }

    /// <summary>Writes what a capture point must show. A list, count or end that is not there has no word.</summary>
    private static string Facts(RunPublication root)
    {
        ZombieRecord[] living = Living(root: root);
        int home = living.Count(predicate: row => row.Mode == ZombieMode.Retreat);
        (string name, int count)[] counts =
        [
            ("attack", living.Length - home), ("retreat", home), ("dead", root.Campaign.Zombies.Length - living.Length),
            ("shots", root.Combat.Arrows.Length), ("ended", root.Combat.Impacts.Length),
        ];
        CampaignOutcome outcome = root.Campaign.Outcome;
        IEnumerable<string> words =
        [
            FormattableString.Invariant(formattable: $"day {root.Camp.Clock.Day}"),
            .. root.Campaign.Waves.Select(selector: wave => FormattableString.Invariant(
                    formattable: $"{wave.Id[5..]} {wave.Released}/{wave.Inputs.Count}")),
            .. counts.Where(predicate: row => row.count > 0).Select(selector: row => FormattableString.Invariant(
                    formattable: $"{row.name} {row.count}")),
            .. root.Campaign.Orders.Select(selector: order => order.Phase.ToString()),
            outcome.VictoryAt is null ? "" : FormattableString.Invariant(formattable: $"won {outcome.VictoryAt}"),
            outcome.Dismissed ? "closed" : "",
            outcome.DefeatAt is null ? "" : FormattableString.Invariant(formattable: $"lost {outcome.DefeatAt}"),
        ];
        return string.Join(separator: ", ", values: words.Where(predicate: word => word.Length > 0));
    }
}
