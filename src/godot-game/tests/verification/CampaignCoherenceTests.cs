using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using Change = System.Action<System.Text.Json.Nodes.JsonObject>;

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

    /// <summary>Lists the changes that make a part of the campaign impossible.</summary>
    public static TheoryData<string> Malformed => [.. _malformed.Select(selector: row => row.name)];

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
        CampCoherenceTests.LockStep(first: run, second: restored, steps: [.. _later, 1, 100, 250, 2000, 1000, 60_000]);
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
        Capture capture = Reached(point: point, at: at);
        Facts(root: capture.Root).ShouldBe(expected: _points.Single(predicate: row => row.at == at
                && CampOrderTests.Same(left: row.point, right: point)).facts);
        capture.Again.ShouldBe(expected: capture.Bytes);
        Facts(root: capture.RestoredRoot).ShouldBe(expected: Facts(root: capture.Root));
        capture.RestoredRoot.Snapshot.Revision.ShouldBe(expected: capture.Root.Snapshot.Revision);
    }

    /// <summary>
    /// From every capture point the restored run and the run that went on without a break have the same bytes after
    /// each step: the same queue, release progress, zombies, items, orders and retreat. The short states of a fight end
    /// with a load, so they end in both runs first.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Points))]
    public void Phase08_E155_RestoredRun_EqualsTheControl(string point, long at)
    {
        Capture capture = Reached(point: point, at: at);
        capture.Run.CaptureRunSnapshot().ShouldBe(expected: capture.Bytes);
        FightDriver.Calm(session: capture.Run);
        FightDriver.Calm(session: capture.Restored);
        CampCoherenceTests.LockStep(first: capture.Run, second: capture.Restored, steps: _later);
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

    /// <summary>
    /// One wrong value in the campaign part of a real run refuses the whole snapshot, and the session keeps its root,
    /// its bytes and its revision. The same bytes without the change restore.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Malformed))]
    public void Malformed_CampaignPart_IsRefusedWhole(string name)
    {
        (_, string source, string problem, Change edit) = _malformed.Single(predicate: row =>
                CampOrderTests.Same(left: row.name, right: name));
        byte[] valid = _sources.Value[key: source];
        FoundationSession session = Target(source: source);
        long revision = session.Snapshot.Revision;
        string error = CampCoherenceTests.Rejects(session: session, data: Edited(data: valid, edit: edit), label: name);
        error.ShouldStartWith(expected: "RUN_SNAPSHOT_" + problem);
        session.Snapshot.Revision.ShouldBe(expected: revision);
    }

    /// <summary>
    /// A portal that the tables do not have refuses the run, also when each part of the run agrees about it: after a
    /// change of the ID in the whole run, and with tables that lost the portal. Else the first wave of this portal
    /// would stop the run for good.
    /// </summary>
    [Fact]
    public void Portal_UnknownToTheTables_RefusesTheRun()
    {
        const string Gate = "right.gate.1";
        byte[] data = _baselines.Value[1];
        byte[] renamed = Encoding.UTF8.GetBytes(s: Encoding.UTF8.GetString(bytes: data).Replace(oldValue: Last,
                newValue: Gate, comparisonType: StringComparison.Ordinal));
        CampCoherenceTests.Rejects(session: Empty(), data: renamed).ShouldBe(
                expected: "RUN_SNAPSHOT_CAMPAIGN_PORTALS");
        var tables = RunDefinitions.Load(read: (path, limit) => Encoding.UTF8.GetBytes(s: Encoding.UTF8.GetString(
                bytes: SurvivorsLoadTests.Resource(path: path, limit: limit).ShouldNotBeNull()).Replace(oldValue: Last,
                        newValue: Gate, comparisonType: StringComparison.Ordinal)));
        CampCoherenceTests.Rejects(session: Empty(definitions: tables), data: data).ShouldBe(
                expected: "RUN_SNAPSHOT_CAMPAIGN_PORTALS");
    }

    /// <summary>
    /// A run without waves, orders and zombies restores: before its first step, after a step of 0 ms, and without a
    /// camp, where the campaign has no entry at all.
    /// </summary>
    [Theory]
    [InlineData("new")]
    [InlineData("step of 0")]
    [InlineData("no camp")]
    public void Phase08_E154_EmptyCampaign_Restores(string state)
    {
        Func<FoundationSession> fresh = state is "no camp" ? () => SurvivorsMeleeTests.Start() : Siege;
        FoundationSession run = fresh();
        if (state is "step of 0")
        {
            run.Step(elapsedMilliseconds: 0);
        }

        RunCampaign campaign = Root(session: run).Campaign;
        campaign.IsEmpty.ShouldBe(expected: state is "no camp");
        (campaign.Waves.Length, campaign.Zombies.Length, campaign.Orders.Length).ShouldBe(expected: (0, 0, 0));
        FoundationSession restored = Load(fresh: fresh, data: run.CaptureRunSnapshot());
        restored.CaptureRunSnapshot().ShouldBe(expected: run.CaptureRunSnapshot());
        CampCoherenceTests.LockStep(first: run, second: restored, steps: _later);
        Root(session: restored).Campaign.IsEmpty.ShouldBe(expected: state is "no camp");
    }

    /// <summary>
    /// A snapshot keeps every decimal: a place, health, the time of a hit, the health of a portal, and an arrow with
    /// its place, speed and gravity. The restored run counts on with the same decimals.
    /// </summary>
    [Fact]
    public void Phase08_E156_Fractions_StayExact()
    {
        FoundationSession run = Shots(after: 100);
        CampOrderTests.Seed(session: run, edit: root =>
        {
            JsonObject person = CampSafetyTests.Survivor(root: root, id: "survivor-03");
            person["Position"] = 12_345.678901m;
            person["Health"] = 0.001m;
            person["FlinchAt"] = 57.123456m;
        });
        RunPublication root = Root(session: run);
        RunPublication copy = Root(session: Load(fresh: Empty, data: run.CaptureRunSnapshot()));
        RunSurvivor hurt = copy.Population.Survivors.Single(predicate: row => row.Id is "survivor-03");
        (hurt.PositionSubunitsExact, hurt.Health, hurt.FlinchAt).ShouldBe(expected: (12_345.678901m, 0.001m,
                57.123456m));
        copy.Campaign.Portals.Single(predicate: row => row.Id is Last).Health.ShouldBe(expected: 2499.5m);
        copy.Combat.Arrows.Select(selector: Flight).ShouldBe(expected: root.Combat.Arrows.Select(selector: Flight));
        copy.Combat.Arrows.Select(selector: arrow => arrow.Path.Acceleration).ShouldBe(expected: [-0.0112m, 0]);
        copy.Combat.Arrows.ShouldAllBe(elementPredicate: arrow => arrow.Velocity.x % 0.000001m != 0);

        FoundationSession shot = Shot();
        RunPublication hit = Root(session: Load(fresh: Empty, data: shot.CaptureRunSnapshot()));
        hit.Combat.Impacts.ShouldHaveSingleItem().At.ShouldBe(expected: 1160.161130m);
        hit.Combat.Impacts.ShouldBe(expected: Root(session: shot).Combat.Impacts);
        CampCoherenceTests.LockStep(first: run, second: Load(fresh: Empty, data: run.CaptureRunSnapshot()),
                steps: [1, 98, 250, 1000]);
    }

    /// <summary>
    /// A session restores the same bytes, goes on, restores them again and goes on again. Both times it is equal to
    /// the run that was never restored, and nothing happens a second time: no wave, charge, event or award. One defense
    /// and two retaliations have 18 zombies.
    /// </summary>
    [Theory]
    [InlineData("destruction")]
    [InlineData("squad paid")]
    [InlineData("victory")]
    public void Phase08_E157_RestoredTwice_RepeatsNothing(string point)
    {
        (FoundationSession run, Func<FoundationSession> fresh) = Reach(point: point, at: 0);
        byte[] captured = run.CaptureRunSnapshot();
        string before = Tally(run: run);
        (long, long, long?) once = Once(run: run);
        FoundationSession restored = fresh();
        for (int round = 0; round < 2; round++)
        {
            restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
            Tally(run: restored).ShouldBe(expected: before);
            restored.Step(elapsedMilliseconds: 0);
            Tally(run: restored).ShouldBe(expected: before);
            if (round == 0)
            {
                restored.Step(elapsedMilliseconds: 5000);
            }
        }

        run.Step(elapsedMilliseconds: 0);
        CampCoherenceTests.LockStep(first: run, second: restored, steps: _later);
        Once(run: restored).ShouldBe(expected: once);
        Root(session: restored).Campaign.LastZombie.ShouldBe(expected: point is "destruction" ? 18 : 0);
    }

    /// <summary>
    /// Four states are legal although they look wrong. A zombie without a record stays where it is. A record keeps
    /// going when its wave is gone. A dead warrior leaves its side and its squad in the next step. A portal can live
    /// while its place in the territory is not active.
    /// </summary>
    [Fact]
    public void Accepted_States_AreRepairedOrKept()
    {
        FoundationSession lone = Load(fresh: Empty, data: Edited(data: _sources.Value[key: "defense"], edit: root =>
        {
            CampaignRootTests.Rows(root: root, name: "Zombies").RemoveAt(index: 3);
            CampaignRootTests.Rows(root: root, name: "Waves").Clear();
            Territory(root: root, id: "left.portal.3")["Active"] = false;
        }));
        RunPublication before = Root(session: lone);
        lone.Step(elapsedMilliseconds: 1000);
        RunPublication after = Root(session: lone);
        after.Campaign.Zombies.Length.ShouldBe(expected: 3);
        after.Campaign.LastZombie.ShouldBe(expected: 4);
        foreach (RunSurvivor zombie in before.Population.Survivors.Where(predicate: row => row.Hostile))
        {
            decimal walked = after.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                    right: zombie.Id)).PositionSubunitsExact - zombie.PositionSubunitsExact;
            (walked == 0).ShouldBe(expected: zombie.Id is "zombie-000004", customMessage: zombie.Id);
        }

        after.Campaign.Portals[2].Health.ShouldBe(expected: 8000);
        after.Camp.Territory.Portals.Single(predicate: row => row.Id is "left.portal.3").Active.ShouldBeFalse();

        FoundationSession squad = Sent(after: 0);
        RallyOrderTests.Slay(session: squad, victims: ["survivor-02"]);
        squad = Load(fresh: Empty, data: Edited(data: squad.CaptureRunSnapshot(), edit: root =>
        {
            CampaignRootTests.Rows(root: root, name: "Warriors").Insert(index: 0, item: new JsonObject
            {
                ["SurvivorId"] = "survivor-02",
                ["Side"] = 0,
            });
            CampaignRootTests.Row(root: root, name: "Orders", index: 0)["Members"].ShouldNotBeNull().AsArray()
                    .Insert(index: 0, item: "survivor-02");
        }));
        Named(run: squad, id: "survivor-02").ShouldBe(expected: (true, true));
        squad.Step(elapsedMilliseconds: 1);
        Named(run: squad, id: "survivor-02").ShouldBe(expected: (false, false));
        Root(session: squad).Campaign.Orders.ShouldHaveSingleItem().Members.Length.ShouldBe(expected: 7);
    }

    /// <summary>
    /// Three states come from no rule and are accepted all the same: a night wave of a later day, a retaliation for a
    /// portal that lives, and a night that is already counted by day. Each one costs the run a wave when its time
    /// comes. It never makes a wave twice, and the run can still be saved.
    /// </summary>
    [Fact]
    public void Harmless_States_NeverMakeAWaveTwice()
    {
        const long Night = RegularWaveTests.Dusk;
        const string Left = "left.portal.1";
        RunPublication early = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: Night - 1), waves:
                [ReleaseQueueTests.Wave(kind: WaveKind.Regular, trigger: 1, count: 3, window: 9000, source: Left,
                        at: Night - 1)]);
        early = Saved(root: ReleaseQueueTests.Settle(root: Saved(root: early), now: Night));
        early.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Inputs.Count)).ShouldBe(expected:
                [(RegularWaveTests.Left, 3), (RegularWaveTests.Right, 6)]);

        RunPublication revenge = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: Night - 10_000), waves:
                [ReleaseQueueTests.Wave(kind: WaveKind.Retaliation, trigger: 1, count: 3, window: 9000,
                        at: Night - 10_000)]);
        revenge = Saved(root: PortalDefenseTests.Struck(root: Saved(root: revenge), now: Night - 9000,
                PortalDefenseTests.Hit(portal: "right.portal.2", damage: 5000)));
        revenge.Campaign.Portals.Count(predicate: row => row.DestroyedAt is null).ShouldBe(expected: 5);
        revenge.Campaign.Waves.Select(selector: wave => (wave.SourceId, wave.Inputs.Count)).ShouldBe(expected:
                [(Left, 6), (Last, 3)]);

        RunPublication counted = ReleaseQueueTests.Start(at: Night - 1);
        counted = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: counted), edit: Set(value: 2,
                path: ["LastNightDay"]));
        counted = Saved(root: ReleaseQueueTests.Settle(root: counted, now: Night));
        counted.Campaign.Waves.ShouldBeEmpty();
        counted.Campaign.LastNightDay.ShouldBe(expected: 2);
    }

    /// <summary>
    /// Every list of the campaign part has one order. The same rows in reverse are refused, or they restore to the
    /// bytes of the right order. The weights of a wave are values with a fixed place and no rows, so they do not count
    /// here.
    /// </summary>
    [Theory]
    [InlineData("Portals", "destroyed")]
    [InlineData("Waves", "destroyed")]
    [InlineData("Zombies", "destroyed")]
    [InlineData("Warriors", "destroyed")]
    [InlineData("Explored", "portal shot")]
    [InlineData("Orders", "order")]
    [InlineData("Members", "order")]
    public void ReorderedRows_EitherRefuseOrRestoreCanonical(string list, string source)
    {
        byte[] valid = _sources.Value[key: source];
        FoundationSession session = Target(source: source);
        if (list is "Orders")
        {
            valid = Edited(data: valid, edit: Second);
            session = Load(fresh: Empty, data: valid);
        }

        byte[] reversed = Edited(data: valid, edit: root =>
        {
            JsonArray rows = list is "Members" ? CampaignRootTests.Row(root: root, name: "Orders", index: 0)[list]
                    .ShouldNotBeNull().AsArray() : CampaignRootTests.Rows(root: root, name: list);
            rows.Count.ShouldBeGreaterThan(expected: 1);
            for (int index = 1; index < rows.Count; index++)
            {
                rows.Insert(index: 0, item: CampaignRootTests.Taken(rows: rows, index: index));
            }
        });
        reversed.ShouldNotBe(expected: valid);
        if (session.TryRestoreRunSnapshot(data: reversed, error: out _))
        {
            session.CaptureRunSnapshot().ShouldBe(expected: valid);
        }
        else
        {
            _ = CampCoherenceTests.Rejects(session: session, data: reversed, label: list);
        }
    }

    /// <summary>
    /// A wave that waits keeps its number of zombies, its weights and its quality when the run is restored with other
    /// tables. The waves of the next night use the new numbers.
    /// </summary>
    [Fact]
    public void ChangedTables_KeepWaitingWaves()
    {
        FoundationSession run = Load(fresh: Siege, data: _baselines.Value[1]);
        Hit(run: run, portal: "left.portal.1", damage: 1);
        byte[] captured = run.CaptureRunSnapshot();
        CampaignWave old = Root(session: run).Campaign.Waves.ShouldHaveSingleItem();
        old.StartedAt.ShouldBeNull();
        var changed = RunDefinitions.Load(read: CampCoherenceTests.Reconfigured(
                ("content/config/zombie-progression.json", "\"regularPerPortal\": 6,", "\"regularPerPortal\": 9,"),
                ("content/config/portals-assaults.json", "\"defenders\": 6,", "\"defenders\": 8,")));
        FoundationSession restored = Load(fresh: () => Empty(definitions: changed), data: captured);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        foreach (long step in new[] { 2000, 8000, 999 })
        {
            restored.Step(elapsedMilliseconds: step);
        }

        CampaignWave started = Root(session: restored).Campaign.Waves.ShouldHaveSingleItem();
        started.StartedAt.ShouldBe(expected: 1_491_000);
        started.Inputs.Weights.ShouldBe(expected: old.Inputs.Weights);
        (started.Inputs with { Weights = old.Inputs.Weights }).ShouldBe(expected: old.Inputs);
        started.Inputs.Count.ShouldBe(expected: 6);
        restored.Step(elapsedMilliseconds: 1);
        Root(session: restored).Campaign.Waves.Where(predicate: wave => wave.Kind == WaveKind.Regular)
                .Select(selector: wave => wave.Inputs.Count).ShouldBe(expected: [9, 9]);
    }

    /// <summary>
    /// A run just below its highest numbers gives out the last ones. After that it gets no wave, no zombie and no order
    /// any more, but it goes on, and each of its saves loads again. One more in the snapshot is refused.
    /// </summary>
    [Fact]
    public void HighestNumbers_AreGivenOutAndTheRunGoesOn()
    {
        const long Limit = CampaignChecks.MaximumIssued;
        FoundationSession run = Load(fresh: Siege, data: Edited(data: _baselines.Value[0], edit: Raised(below: 1)));
        Hit(run: run, portal: "left.portal.1", damage: 1);
        run.Step(elapsedMilliseconds: 12_000);
        RunCampaign campaign = Root(session: run).Campaign;
        campaign.Zombies.ShouldHaveSingleItem().Id.ShouldBe(expected: "zombie-999999");
        campaign.Zombies[0].WaveId.ShouldBe(expected: "wave.defense.left.portal.1.999999999");
        (campaign.NextTrigger, campaign.LastZombie).ShouldBe(expected: (Limit, CampaignChecks.MaximumZombies));
        CampOrderTests.RoundTrip(session: run);

        run = Load(fresh: Siege, data: Edited(data: _baselines.Value[1], edit: Raised(below: 0)));
        Hit(run: run, portal: "left.portal.1", damage: 1);
        Hit(run: run, portal: Last, damage: 10_000, sequence: 2);
        run.Step(elapsedMilliseconds: 30_000);
        campaign = Root(session: run).Campaign;
        (campaign.LastNightDay, campaign.Waves.Length, campaign.Zombies.Length).ShouldBe(expected: (2, 0, 0));
        campaign.Portals.Count(predicate: portal => portal.DestroyedAt is not null).ShouldBe(expected: 1);
        CampOrderTests.RoundTrip(session: run);

        foreach ((int below, string answer) in new[] { (1, "Accepted"), (0, "Unavailable") })
        {
            FoundationSession squad = Load(fresh: Empty, data: Edited(
                    data: RallyOrderTests.Ready().CaptureRunSnapshot(), edit: Raised(below: below)));
            Send(run: squad).ShouldBe(expected: answer);
            squad.Step(elapsedMilliseconds: 1000);
            Root(session: squad).Campaign.Orders.Select(selector: order => order.Id).ShouldBe(
                    expected: below == 1 ? ["assault.left.1000000000"] : []);
            CampOrderTests.RoundTrip(session: squad);
        }

        foreach ((string counter, long limit) in new[]
        {
            ("NextTrigger", Limit), ("LastZombie", CampaignChecks.MaximumZombies), ("LastOrder", Limit),
        })
        {
            CampCoherenceTests.Rejects(session: run, data: Edited(data: _baselines.Value[0], edit: Set(
                    value: limit + 1, path: [counter]))).ShouldBe(expected: "RUN_SNAPSHOT_CAMPAIGN_COUNTERS");
        }
    }

    /// <summary>
    /// A run whose items have used up all numbers goes on: no new zombie comes, instead of an error in each step. A
    /// tower without a number for its arrow holds its fire.
    /// </summary>
    [Fact]
    public void LastItemNumber_StopsTheZombiesAndNotTheRun()
    {
        FoundationSession run = Load(fresh: Siege, data: Edited(data: _baselines.Value[1], edit: root =>
                root["Inventory"].ShouldNotBeNull()["NextItemId"] = long.MaxValue - 1));
        run.Step(elapsedMilliseconds: 30_000);
        Root(session: run).ElapsedMilliseconds.ShouldBe(expected: _starts[1] + 30_000);
        Root(session: run).Campaign.Zombies.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: run);
        RunProjectiles.LaunchFrom(combat: new CombatState(fatalHits: [], arrows: [], impacts: [],
                lastArrowId: long.MaxValue), definitions: _definitions.Value, now: 0, sourceId: "main",
                origin: (0, 3000), aim: new CombatAim(x: 9000, y: 0), damage: 1).ShouldBeNull();
    }

    private const string First = SpitAndAcidTests.First;
    private const string Player = SurvivorsMeleeTests.Owner;
    private const string Last = CampVictoryTests.Last;
    private const string Nan = "@nan@";
    private const string Huge = "@huge@";
    private const long Dawn = 900_000;
    private const long Dusk = 1_500_000;

    /// <summary>The times of the four runs that every test of the siege starts from.</summary>
    private static readonly ImmutableArray<long> _starts = [889_000, 1_489_000, 1_790_000, 2_690_000];

    /// <summary>
    /// How long before its start a run hits the nearest portal of each side, or 0. A camp can kill a whole night wave,
    /// so without defenders the zombies that the points need would depend on the draws.
    /// </summary>
    private static readonly ImmutableArray<long> _provoked = [0, 0, 20_000, 40_000];

    /// <summary>The steps after a capture: small ones first, one far step last.</summary>
    private static readonly ImmutableArray<long> _later = [1, 98, 250, 1000, 5000, 60_000];

    private static readonly Lazy<RunDefinitions> _definitions = new(valueFactory: () => RunDefinitions.Load(
            read: SurvivorsLoadTests.Resource));

    /// <summary>
    /// The wrong states: number and name, the run that the change starts from, the group of the refusal, and the
    /// change.
    /// </summary>
    private static readonly ImmutableArray<(string name, string source, string problem, Change edit)> _malformed =
    [
        ("1 unknown portal", "defense", "CAMPAIGN_PORTALS", Set(value: "left.portal.0", path: ["Portals", 0, "Id"])),
        ("2 a portal twice", "defense", "CAMPAIGN_PORTALS", root => Copy(root: root, list: "Portals", index: 0)),
        ("3 a fallen portal with health", "destroyed", "CAMPAIGN_PORTALS",
                Set(value: 1, path: ["Portals", 3, "Health"])),
        ("4 a fallen portal in the territory", "destroyed", "CAMPAIGN_PORTALS",
                root => Territory(root: root, id: Last)["Active"] = true),
        ("5 health below 0", "defense", "CAMPAIGN_PORTALS", Set(value: -1, path: ["Portals", 0, "Health"])),
        ("5 health above the limit", "defense", "CAMPAIGN_PORTALS",
                Set(value: 1_000_001, path: ["Portals", 0, "Health"])),
        ("6 a wave of a fallen portal", "defense", "CAMPAIGN_WAVES",
                root =>
                {
                    JsonObject portal = CampaignRootTests.Row(root: root, name: "Portals", index: 0);
                    portal["Health"] = 0;
                    portal["DestroyedAt"] = 896_000;
                    Territory(root: root, id: "left.portal.1")["Active"] = false;
                }),
        ("7 more zombies out than in the wave", "defense", "CAMPAIGN_WAVES",
                Set(value: 7, path: ["Waves", 0, "Released"])),
        ("8 weights below 100", "defense", "CAMPAIGN_WAVES",
                Set(value: 74, path: ["Waves", 0, "Inputs", "Weights", 0])),
        ("9 an ID of another kind", "defense", "CAMPAIGN_WAVES", Set(value: 2, path: ["Waves", 0, "Kind"])),
        ("10 a trigger number that comes later", "defense", "CAMPAIGN_WAVES",
                Set(value: 2, path: ["Waves", 0, "Trigger"])),
        ("10 a shared trigger number", "destroyed", "CAMPAIGN_WAVES", Set(value: 1, path: ["Waves", 1, "Trigger"])),
        ("11 a record without a body", "defense", "CAMPAIGN_ZOMBIES",
                root =>
                {
                    Copy(root: root, list: "Zombies", index: 3)["Id"] = "zombie-000005";
                    CampaignRootTests.Section(root: root)["LastZombie"] = 5;
                }),
        ("12 an arrow of a zombie that never was", "exit", "",
                Arrow(value: "zombie-000002", index: 1, member: "SourceId")),
        ("13 a zombie above the last number", "defense", "CAMPAIGN_ZOMBIES", Set(value: 3, path: ["LastZombie"])),
        ("14 an unknown destination", "defense", "CAMPAIGN_ZOMBIES",
                Set(value: "left.portal.9", path: ["Zombies", 0, "DestinationId"])),
        ("15 two orders on one side", "order", "CAMPAIGN_ORDERS",
                root =>
                {
                    JsonNode order = Copy(root: root, list: "Orders", index: 0);
                    order["Id"] = "assault.left.2";
                    order["Members"] = new JsonArray("survivor-01");
                    CampaignRootTests.Section(root: root)["LastOrder"] = 2;
                }),
        ("16 one member in two orders", "order", "CAMPAIGN_ORDERS",
                root =>
                {
                    Second(root: root);
                    Set(value: "survivor-02", path: ["Orders", 1, "Members", 0])(obj: root);
                }),
        ("17 a member without a body", "order", "CAMPAIGN_ORDERS",
                Set(value: "survivor-99", path: ["Orders", 0, "Members", 7])),
        ("18 an order above the last number", "order", "CAMPAIGN_ORDERS", Set(value: 0, path: ["LastOrder"])),
        ("19 spans that overlap", "defense", "CAMPAIGN_EXPLORED", Spans(spans: [(-44_000, 0), (0, 10)])),
        ("20 spans out of order", "defense", "CAMPAIGN_EXPLORED", Spans(spans: [(5, 10), (-44_000, 0)])),
        ("21 a span beyond the map", "defense", "CAMPAIGN_EXPLORED", Spans(spans: [(-44_000, 320_001)])),
        ("22 a victory with a living portal", "defense", "CAMPAIGN_OUTCOME",
                root =>
                {
                    Set(value: 896_000, path: ["Outcome", "VictoryAt"])(obj: root);
                    Set(value: 1, path: ["Outcome", "VictoryDay"])(obj: root);
                }),
        ("23 a defeat without a cause", "defeat", "CAMPAIGN_OUTCOME",
                Set(value: false, path: ["Outcome", "MainDestroyed"])),
        ("24 a closed card without a victory", "defense", "CAMPAIGN_OUTCOME",
                Set(value: true, path: ["Outcome", "Dismissed"])),
        ("25 a side for nobody", "defense", "CAMPAIGN_WARRIORS",
                Set(value: "survivor-99", path: ["Warriors", 5, "SurvivorId"])),
        ("25 a warrior in the middle", "defense", "CAMPAIGN_WARRIORS", Set(value: 2, path: ["Warriors", 0, "Side"])),
        ("26 health that is no number", "defense", "", Set(value: Nan, path: ["Portals", 0, "Health"])),
        ("26 health that is too large to read", "defense", "", Set(value: Huge, path: ["Portals", 0, "Health"])),
        ("27 an unknown projectile", "shots", "", Arrow(value: 9, index: 1, member: "Type")),
        ("27 a spit of a friend", "shots", "",
                root =>
                {
                    Arrow(value: false, index: 1, member: "Hostile")(obj: root);
                    Arrow(value: Player, index: 1, member: "SourceId")(obj: root);
                }),
        ("28 a hit on an unknown portal", "portal shot", "",
                root => root["Combat"].ShouldNotBeNull()["Impacts"].ShouldNotBeNull()[0]
                        .ShouldNotBeNull()["TargetId"] = "right.portal.9"),
        ("29 spans that touch", "defense", "CAMPAIGN_EXPLORED", Spans(spans: [(-44_000, 0), (1, 10)])),
        ("30 a defense wave that is not counted", "defense", "CAMPAIGN_WAVES",
                Set(value: "wave.defense.left.portal.1.2", path: ["Waves", 0, "Id"])),
        ("31 more defenses than numbers", "defense", "CAMPAIGN_PORTALS",
                Set(value: 2, path: ["Portals", 0, "Defenses"])),
        ("31 numbers at the end of the range", "defense", "CAMPAIGN_COUNTERS",
                root =>
                {
                    Set(value: long.MaxValue, path: ["NextTrigger"])(obj: root);
                    Set(value: int.MaxValue, path: ["Portals", 0, "Defenses"])(obj: root);
                }),
        ("32 two started waves of one source", "destroyed", "CAMPAIGN_WAVES",
                Set(value: 892_000, path: ["Waves", 1, "StartedAt"])),
        ("33 members out of order", "order", "CAMPAIGN_ORDERS",
                root =>
                {
                    JsonArray members = CampaignRootTests.Row(root: root, name: "Orders", index: 0)["Members"]
                            .ShouldNotBeNull().AsArray();
                    members.Insert(index: 0, item: CampaignRootTests.Taken(rows: members, index: 1));
                }),
        ("34 the last zombie number of the range", "defense", "CAMPAIGN_COUNTERS",
                Set(value: long.MaxValue, path: ["LastZombie"])),
        ("34 the last order number of the range", "order", "CAMPAIGN_COUNTERS",
                Set(value: long.MaxValue, path: ["LastOrder"])),
        ("35 a contact of a zombie that comes later", "defense", "CAMPAIGN_ZOMBIES", Contact(id: "zombie-000006")),
        ("35 a contact of a zombie that is gone", "exit", "CAMPAIGN_ZOMBIES", Contact(id: "zombie-000001")),
        ("35 a blocker with the ID of a later zombie", "defense", "CAMPAIGN_ZOMBIES",
                root => root["World"].ShouldNotBeNull()["Blockers"].ShouldNotBeNull().AsArray().Add(
                        item: new JsonObject
                        {
                            ["Id"] = "zombie-000006",
                            ["Minimum"] = new JsonObject { ["X"] = 0, ["Y"] = 9000 },
                            ["Maximum"] = new JsonObject { ["X"] = 500, ["Y"] = 9500 },
                        })),
        ("36 a zombie number with seven digits", "defense", "CAMPAIGN_COUNTERS",
                Set(value: 1_000_000, path: ["LastZombie"])),
    ];

    /// <summary>One real run for each kind of event. The edits start from its bytes.</summary>
    private static readonly Lazy<Dictionary<string, byte[]>> _sources = new(valueFactory: () =>
            new Dictionary<string, byte[]>(comparer: StringComparer.Ordinal)
            {
                ["defense"] = Provoked(after: 7000).CaptureRunSnapshot(),
                ["night"] = At(instant: Dusk).CaptureRunSnapshot(),
                ["destroyed"] = Destroyed(after: 0).CaptureRunSnapshot(),
                ["order"] = Sent(after: 0).CaptureRunSnapshot(),
                ["victory"] = Ended(how: "continue").CaptureRunSnapshot(),
                ["defeat"] = Ended(how: "defeat").CaptureRunSnapshot(),
                ["exit"] = Exit(after: 158).CaptureRunSnapshot(),
                ["shots"] = Shots(after: 100).CaptureRunSnapshot(),
                ["portal shot"] = Shot().CaptureRunSnapshot(),
            });

    /// <summary>
    /// One session with each real run. A refused snapshot changes nothing, so every wrong state meets the same run.
    /// </summary>
    private static readonly Dictionary<string, FoundationSession> _targets = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// Each capture point is played and restored once. Only the lock-step goes on with the two sessions, and it checks
    /// first that nobody else did.
    /// </summary>
    private static readonly Dictionary<(string point, long at), Capture> _reached = [];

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
        // Blows push bodies away, so the last two shots leave later: they fly here, and without the push one has ended.
        ("dawn 3", 1_799_999, "day 2, attack 12, dead 12, shots 2"),
        // The same two late shots: the push of the blows moved them.
        ("dawn 3", 1_800_000, "day 3, retreat 12, dead 12, shots 2"),
        // The same two late shots: the push of the blows moved them.
        ("dawn 3", 1_800_001, "day 3, retreat 12, dead 12, shots 2"),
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
        // The push of the blows keeps more zombies alive: 9 and 26 dead, where 7 and 28 dead were without it. The
        // wind-up lands their blows one step of 1000 ms later, which makes it 25 dead with one shot more on its way.
        ("stage change", 2_699_000, "day 3, defense.left.portal.1.3 0/6, attack 9, dead 25, shots 1, ended 1"),
        // The same 9 zombies turn back. The push made them 9 and 26 dead, and the wind-up 25 dead and one ended shot.
        ("stage change", 2_700_000, "day 4, defense.left.portal.1.3 0/6, retreat 9, dead 25, shots 4, ended 1"),
        // The push saves the zombie that died here before (6 and 29 dead), so 9 still go. The wind-up again makes it 25
        // dead, with one shot in the air and one more that ended.
        ("stage change", 2_701_000,
                "day 4, defense.left.portal.1.3 1/6, attack 1, retreat 9, dead 25, shots 1, ended 4"),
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
        return Empty(definitions: _definitions.Value);
    }

    private static FoundationSession Empty(RunDefinitions definitions)
    {
        return new FoundationSession(sessionId: "empty", playerId: "host", actorId: "actor", secret: "empty",
                world: RunWorld.Foundation, definitions: definitions, authoredCamp: true);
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
    /// Plays the siege once and keeps the bytes of its four starts. The stash has nothing for the guards, so they stay
    /// at their posts. Around every dusk and dawn the steps are small.
    /// In the third night they are 5 s long, so the camp holds until its end. Two hits 20 s before the third start and
    /// two more 40 s before the last one bring defenders to both sides, because the zombies of that night can be dead.
    /// </summary>
    private static ImmutableArray<byte[]> Prepare()
    {
        FoundationSession run = Siege();
        CampRolesTests.NothingForAGuard(session: run);
        List<byte[]> bytes = [];
        long sequence = 1;
        foreach ((long start, long before) in _starts.Zip(second: _provoked))
        {
            if (before > 0)
            {
                Walk(run: run, to: start - before, far: 5000);
                Hit(run: run, portal: "left.portal.1", damage: 1, sequence: sequence++);
                Hit(run: run, portal: Last, damage: 1, sequence: sequence++);
            }

            Walk(run: run, to: start, far: before > 0 ? 5000 : 60_000);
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

    /// <summary>Gives the session with a real run that all wrong states of this run meet.</summary>
    private static FoundationSession Target(string source)
    {
        if (!_targets.TryGetValue(key: source, value: out FoundationSession? session))
        {
            session = Load(fresh: Empty, data: _sources.Value[key: source]);
            _targets.Add(key: source, value: session);
        }

        return session;
    }

    /// <summary>Plays and restores a capture point, or gives the one that an earlier test made.</summary>
    private static Capture Reached(string point, long at)
    {
        if (!_reached.TryGetValue(key: (point, at), value: out Capture? capture))
        {
            (FoundationSession run, Func<FoundationSession> fresh) = Reach(point: point, at: at);
            byte[] bytes = run.CaptureRunSnapshot();
            FoundationSession restored = Load(fresh: fresh, data: bytes);
            capture = new Capture
            {
                Run = run,
                Root = Root(session: run),
                Bytes = bytes,
                Restored = restored,
                RestoredRoot = Root(session: restored),
                Again = restored.CaptureRunSnapshot(),
            };
            _reached.Add(key: (point, at), value: capture);
        }

        return capture;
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
        Hit(run: run, portal: "left.portal.1", damage: 1, sequence: 5);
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

    /// <summary>Lets the player hit the last portal with an arrow. Its end is still in the state.</summary>
    private static FoundationSession Shot()
    {
        FoundationSession run = LastPortal();
        run.Step(elapsedMilliseconds: 1000);
        CampVictoryTests.Shoot(session: run);
        run.Step(elapsedMilliseconds: 200);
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

    /// <summary>
    /// Changes captured bytes. Two texts stand for numbers that no JSON writer makes: NaN, and one that is too large.
    /// </summary>
    private static byte[] Edited(byte[] data, Change edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString().Replace(oldValue: "\"" + Nan + "\"", newValue: "NaN",
                comparisonType: StringComparison.Ordinal).Replace(oldValue: "\"" + Huge + "\"", newValue: "1e400",
                        comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Raises every counter of the campaign to its limit, or a little below it.</summary>
    private static Change Raised(int below)
    {
        return root =>
        {
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["NextTrigger"] = CampaignChecks.MaximumIssued - below;
            campaign["LastZombie"] = CampaignChecks.MaximumZombies - below;
            campaign["LastOrder"] = CampaignChecks.MaximumIssued - below;
            CampaignRootTests.Row(root: root, name: "Portals", index: 0)["Defenses"]
                    = CampaignChecks.MaximumIssued - 2;
        };
    }

    /// <summary>Writes one value of the campaign part. The path has names and row numbers.</summary>
    private static Change Set(JsonNode? value, params object[] path)
    {
        return root =>
        {
            JsonNode place = CampaignRootTests.Section(root: root);
            foreach (object step in path[..^1])
            {
                place = (step is int row ? place[index: row] : place[propertyName: (string)step]).ShouldNotBeNull();
            }

            if (path[^1] is int index)
            {
                place[index: index] = value?.DeepClone();
            }
            else
            {
                place[propertyName: (string)path[^1]] = value?.DeepClone();
            }
        };
    }

    /// <summary>Puts one more contact into the world, at the place of the first one.</summary>
    private static Change Contact(string id)
    {
        return root =>
        {
            JsonArray contacts = root["World"].ShouldNotBeNull()["Hostiles"].ShouldNotBeNull().AsArray();
            contacts.Add(item: new JsonObject
            {
                ["Id"] = id,
                ["Contact"] = new JsonObject { ["X"] = 200_000, ["Y"] = 0 },
            });
        };
    }

    private static Change Arrow(JsonNode value, int index, string member)
    {
        return root => root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull()[index].ShouldNotBeNull()[member]
                = value.DeepClone();
    }

    private static Change Spans(params (int from, int to)[] spans)
    {
        return root => CampaignRootTests.Section(root: root)["Explored"] = new JsonArray(items: [.. spans.Select(
                selector: span => new JsonObject
                {
                    ["From"] = span.from,
                    ["To"] = span.to,
                })]);
    }

    /// <summary>Puts a copy of a row behind it and gives the copy.</summary>
    private static JsonNode Copy(JsonObject root, string list, int index)
    {
        JsonNode copy = CampaignRootTests.Row(root: root, name: list, index: index).DeepClone();
        CampaignRootTests.Rows(root: root, name: list).Insert(index: index + 1, item: copy);
        return copy;
    }

    /// <summary>Gives the last member of the left order an own order on the right side.</summary>
    private static void Second(JsonObject root)
    {
        JsonNode order = Copy(root: root, list: "Orders", index: 0);
        JsonArray left = CampaignRootTests.Row(root: root, name: "Orders", index: 0)["Members"].ShouldNotBeNull()
                .AsArray();
        order["Id"] = "assault.right.2";
        order["Side"] = 1;
        order["PortalId"] = Last;
        order["Members"] = new JsonArray(CampaignRootTests.Taken(rows: left, index: left.Count - 1));
        CampaignRootTests.Section(root: root)["LastOrder"] = 2;
    }

    private static JsonNode Territory(JsonObject root, string id)
    {
        return CampSeamTests.Rows(root: root, section: "Territory", name: "Portals").Single(predicate: row =>
                CampOrderTests.Same(left: (string?)row.ShouldNotBeNull()["Id"], right: id)).ShouldNotBeNull();
    }

    /// <summary>Captures a hand-driven run and restores it, so it is one that a snapshot can hold.</summary>
    private static RunPublication Saved(RunPublication root)
    {
        return ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: root));
    }

    /// <summary>Says if a survivor has a side and if it is in a squad.</summary>
    private static (bool warrior, bool member) Named(FoundationSession run, string id)
    {
        RunCampaign campaign = Root(session: run).Campaign;
        return (campaign.Warriors.Any(predicate: row => CampOrderTests.Same(left: row.SurvivorId, right: id)),
                campaign.Orders.Any(predicate: row => row.Members.Contains(value: id,
                        comparer: StringComparer.Ordinal)));
    }

    /// <summary>Writes how often things happened that must happen once: waves, orders, charges and events.</summary>
    private static string Tally(FoundationSession run)
    {
        RunPublication root = Root(session: run);
        return FormattableString.Invariant(formattable: $"""
                {root.Campaign.NextTrigger} {root.Campaign.LastOrder} {CampPaymentTests.Carried(session: run)}
                {string.Join(separator: ' ', values: root.Camp.Events.Select(selector: row => row.Sequence))}
                {root.Campaign.Outcome.VictoryAt} {root.Campaign.Outcome.DefeatAt}
                """);
    }

    /// <summary>Gives what stays as it is until the end: the orders, the money of the player and the victory.</summary>
    private static (long orders, long money, long? victory) Once(FoundationSession run)
    {
        RunCampaign campaign = Root(session: run).Campaign;
        return (campaign.LastOrder, CampPaymentTests.Carried(session: run), campaign.Outcome.VictoryAt);
    }

    private static (long, string, ProjectileType, (decimal, decimal), (decimal, decimal), decimal?) Flight(
            ProjectileArrow arrow)
    {
        return (arrow.Id, arrow.SourceId, arrow.Type, arrow.Position, arrow.Velocity, arrow.Path.Acceleration);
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

    /// <summary>
    /// A run at a capture point and the session that restored it, each with its state and bytes at that moment.
    /// </summary>
    private sealed record Capture
    {
        internal required FoundationSession Run { get; init; }
        internal required RunPublication Root { get; init; }
        internal required byte[] Bytes { get; init; }
        internal required FoundationSession Restored { get; init; }
        internal required RunPublication RestoredRoot { get; init; }
        internal required byte[] Again { get; init; }
    }
}
