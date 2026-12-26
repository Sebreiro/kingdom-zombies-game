using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the answer to a destroyed portal: one wave at once from the nearest living portal of each side, one time for
/// each destruction, and without a word to any player.
/// </summary>
[Trait("Tier", "1")]
public sealed class RetaliationTests
{
    /// <summary>
    /// E072: a destruction gives two waves, one or none, as many as sides still have a living portal. Each comes from
    /// the nearest living portal of its side.
    /// </summary>
    [Fact]
    public void Phase08_E072_EachSideWithAPortal_SendsOneWave()
    {
        foreach ((string[] destroyed, string[] sources) in new (string[], string[])[]
        {
            ([], ["left.portal.1", "right.portal.2"]),
            (["left.portal.1", "right.portal.2"], ["left.portal.2", "right.portal.3"]),
            (["left.portal.1", "left.portal.2", "left.portal.3"], ["right.portal.2"]),
            (["right.portal.2", "right.portal.3"], ["left.portal.1"]),
            (["left.portal.1", "left.portal.2", "left.portal.3", "right.portal.2", "right.portal.3"], []),
        })
        {
            RunPublication root = Felled(root: ReleaseQueueTests.Start(at: Noon, destroyed: destroyed), now: Noon,
                    portals: First);
            root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.SourceId, wave.Kind)).ShouldBe(
                    expected: sources.Select(selector: source => (Wave(destroyed: First, source: source), source,
                            WaveKind.Retaliation)));
            root.Campaign.NextTrigger.ShouldBe(expected: 1 + sources.Length);
        }
    }

    /// <summary>
    /// E073: two portals that fall together give four waves at the two sources that are left. When they fall one after
    /// the other, each destruction takes the sources of its own moment. A free source starts at once and a busy one
    /// after its window.
    /// </summary>
    [Fact]
    public void Phase08_E073_JointAndConsecutive_TakeTheirOwnSources()
    {
        RunPublication joint = Felled(root: ReleaseQueueTests.Start(at: Noon), now: Noon, portals:
                [First, "left.portal.1"]);
        Lanes(root: joint).ShouldBe(expected:
        [
            (Wave(destroyed: "left.portal.1", source: "left.portal.2"), Noon),
            (Wave(destroyed: "left.portal.1", source: "right.portal.2"), Noon),
            (Wave(destroyed: First, source: "left.portal.2"), null),
            (Wave(destroyed: First, source: "right.portal.2"), null),
        ]);
        joint = ReleaseQueueTests.Settle(root: joint, now: Noon + 59_999);
        joint.Campaign.Zombies.Length.ShouldBe(expected: 12);
        joint = ReleaseQueueTests.Settle(root: joint, now: Noon + 60_000);
        Lanes(root: joint).ShouldBe(expected:
        [
            (Wave(destroyed: First, source: "left.portal.2"), Noon + 60_000),
            (Wave(destroyed: First, source: "right.portal.2"), Noon + 60_000),
        ]);
        joint.Campaign.Zombies.Length.ShouldBe(expected: 14);

        RunPublication next = Felled(root: ReleaseQueueTests.Start(at: Noon), now: Noon, portals: First);
        Lanes(root: next).ShouldBe(expected:
        [
            (Wave(destroyed: First, source: "left.portal.1"), Noon),
            (Wave(destroyed: First, source: "right.portal.2"), Noon),
        ]);
        next = Felled(root: next, now: Noon + 1, portals: "left.portal.1");
        Lanes(root: next).ShouldBe(expected:
        [
            (Wave(destroyed: "left.portal.1", source: "left.portal.2"), Noon + 1),
            (Wave(destroyed: "left.portal.1", source: "right.portal.2"), null),
            (Wave(destroyed: First, source: "right.portal.2"), Noon),
        ]);
        ReleaseQueueTests.Settle(root: next, now: Noon + 60_000).Campaign.Waves.Single(predicate: wave =>
                CampOrderTests.Same(left: wave.Id, right: Wave(destroyed: "left.portal.1", source: "right.portal.2")))
                .StartedAt.ShouldBe(expected: Noon + 60_000);
    }

    /// <summary>
    /// E074: a real blow destroys the last portal. In the same publication there is no wave, no barrier is left and a
    /// survivor can walk through its place. Nobody comes later.
    /// </summary>
    [Fact]
    public void Phase08_E074_LastPortal_OpensAndSendsNothing()
    {
        FoundationSession session = CampaignRootTests.Authored(destroyed: ["left.portal.1", "left.portal.2",
            "left.portal.3", "right.portal.1", "right.portal.2"]);
        session.Step(elapsedMilliseconds: 1000);
        RunCampTerritory.Passable(world: CampSeamTests.Root(session: session).World, fromX: 270_000, toX: 290_000)
                .ShouldBeFalse();
        Fell(session: session, portal: "right.portal.3");
        RunPublication root = CampSeamTests.Root(session: session);
        root.Campaign.Portals.ShouldAllBe(elementPredicate: portal => portal.DestroyedAt != null);
        root.World.SurvivorBarriers.ShouldBeEmpty();
        RunCampTerritory.Passable(world: root.World, fromX: 270_000, toX: 290_000).ShouldBeTrue();
        root.Campaign.Waves.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 60_000);
        root = CampSeamTests.Root(session: session);
        (root.Campaign.Waves.Length, root.Campaign.LastZombie, root.Campaign.NextTrigger).ShouldBe(
                expected: (0, 0, 1));
    }

    /// <summary>
    /// E075: portals that fall in the same moment are never a source. A release that is under way ends first. Then its
    /// portal sends the defenders, the retaliation and the next regular wave in this order.
    /// </summary>
    [Fact]
    public void Phase08_E075_Sources_AreChosenAfterAllDestruction()
    {
        RunPublication three = Felled(root: ReleaseQueueTests.Start(at: Noon), now: Noon, portals:
                ["left.portal.2", "right.portal.2", First]);
        three.Campaign.Waves.Select(selector: wave => wave.SourceId).ShouldBe(expected: Enumerable.Repeat(
                element: (string[])["left.portal.1", "right.portal.3"], count: 3).SelectMany(selector: pair => pair));

        const string Source = "right.portal.2";
        RunPublication root = ReleaseQueueTests.Queued(waves:
        [
            ReleaseQueueTests.Wave(kind: WaveKind.Regular, trigger: 1, count: 6, window: 90_000, source: Source,
                    day: 1),
            ReleaseQueueTests.Wave(kind: WaveKind.Regular, trigger: 2, count: 6, window: 90_000, source: Source),
        ]);
        root = Felled(root: ReleaseQueueTests.Settle(root: root, now: Noon), now: Noon + 1000, portals: First);
        root = PortalDefenseTests.Struck(root: root, now: Noon + 2000, hits: PortalDefenseTests.Hit(portal: Source));
        (long at, string wave)[] times = [.. ReleaseQueueTests.Times(root: root, duration: 180_000).Where(
                predicate: row => row.wave.Contains(value: Source, comparisonType: StringComparison.Ordinal))];
        times.DistinctBy(keySelector: row => row.wave, comparer: StringComparer.Ordinal).Select(selector: row =>
                row.wave).ShouldBe(expected:
        [
            "wave.regular.1." + Source, PortalDefenseTests.Defense(portal: Source),
            Wave(destroyed: First, source: Source), "wave.regular.2." + Source,
        ]);
        times.DistinctBy(keySelector: row => row.wave, comparer: StringComparer.Ordinal).Select(selector: row =>
                row.at + 2000).ShouldBe(expected: [15_000, 90_000, 100_000, 160_000]);
    }

    /// <summary>
    /// E076: one millisecond before the destruction there is no wave. In its publication the wave is ready, started and
    /// has its first zombie at the source. The other five follow 10,000 ms apart, and the window has 60,000 ms.
    /// </summary>
    [Fact]
    public void Phase08_E076_Retaliation_StartsWithTheDestruction()
    {
        RunPublication before = PortalDefenseTests.Struck(root: ReleaseQueueTests.Start(at: Noon - 10), now: Noon - 1);
        before.Campaign.Waves.ShouldBeEmpty();
        RunPublication root = Felled(root: before, now: Noon, portals: First);
        foreach (CampaignWave wave in root.Campaign.Waves)
        {
            (wave.TriggeredAt, wave.ReadyAt, wave.StartedAt, wave.Released).ShouldBe(expected:
                    (Noon, Noon, Noon, 1));
            PortalDefenseTests.Strength(wave: wave).ShouldBe(expected: (0, 6, 60_000, "Q0"));
            wave.Inputs.Weights.ShouldBe(expected: PortalDefenseTests.Weights[0]);
        }

        root.Campaign.Zombies.Select(selector: row => row.SourceId).ShouldBe(expected:
                ["left.portal.1", "right.portal.2"]);
        root.Population.Survivors.Where(predicate: row => row.Hostile).Select(selector: row =>
                row.PositionSubunitsExact + root.World.Origin.X).ShouldBe(expected: [-102_000m, 192_000m]);
        ReleaseQueueTests.Times(root: root, duration: 60_000).Where(predicate: row => CampOrderTests.Same(
                left: row.wave, right: Wave(destroyed: First, source: "right.portal.2"))).Select(selector: row =>
                        row.at).ShouldBe(expected: [10_000, 20_000, 30_000, 40_000, 50_000]);
        ReleaseQueueTests.Settle(root: root, now: Noon + 59_999).Campaign.Waves.Length.ShouldBe(expected: 2);
        ReleaseQueueTests.Settle(root: root, now: Noon + 60_000).Campaign.Waves.ShouldBeEmpty();
    }

    /// <summary>
    /// E077: blows on the ruin, commands at the millisecond of the destruction, a step of 0 ms, a second settlement and
    /// a restore give no second answer to a destruction, also not after its waves are gone. When a source falls at the
    /// same millisecond by a later command, the first destruction does not look for a new source. A wave ID that
    /// exists is not used again.
    /// </summary>
    [Fact]
    public void Phase08_E077_Destruction_IsAnsweredOnce()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 1000);
        Fell(session: session, portal: First);
        ImmutableArray<CampaignWave> waves = CampSeamTests.Root(session: session).Campaign.Waves;
        waves.Length.ShouldBe(expected: 2);
        PortalDefenseTests.Blow(session: session, portal: First, id: "survivor-03");
        session.Step(elapsedMilliseconds: 0);
        session = PortalDefenseTests.Restored(session: session);
        PortalDefenseTests.Blow(session: session, portal: First, id: "survivor-04");
        RunPublication root = CampSeamTests.Root(session: session);
        root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Trigger, wave.Released)).ShouldBe(
                expected: waves.Select(selector: wave => (wave.Id, wave.Trigger, wave.Released)));
        (root.Campaign.NextTrigger, root.Campaign.LastZombie).ShouldBe(expected: (3, 2));
        session.Step(elapsedMilliseconds: 60_000);
        PortalDefenseTests.Blow(session: session, portal: First, id: "survivor-02");
        session.Step(elapsedMilliseconds: 60_000);
        root = CampSeamTests.Root(session: session);
        (root.Campaign.Waves.Length, root.Campaign.NextTrigger, root.Campaign.LastZombie).ShouldBe(
                expected: (0, 3, 12));

        RunPublication start = ReleaseQueueTests.Start(at: Noon);
        CampaignMoment moment = PortalDefenseTests.Moment(root: start, now: Noon, hits: Lethal(portal: First));
        CampaignFrame once = RunCampaign.Settle(moment: moment);
        CampaignFrame again = RunCampaign.Settle(moment: new CampaignMoment(previous: start,
                interval: moment.Interval, campaign: once.Campaign, candidate: once.Candidate, loot: once.Loot));
        again.Campaign.Waves.ShouldBe(expected: once.Campaign.Waves);
        (again.Campaign.NextTrigger, again.Campaign.LastZombie).ShouldBe(expected: (3, 2));

        RunPublication known = Felled(root: ReleaseQueueTests.Queued(waves: [ReleaseQueueTests.Wave(
                kind: WaveKind.Retaliation, trigger: 1, count: 2, window: 1000, ready: 5)]), now: Noon,
                portals: "right.portal.2");
        known.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Trigger, wave.Inputs.Count)).ShouldBe(expected:
        [
            (Wave(destroyed: "right.portal.2", source: "left.portal.1"), 2, 6),
            (ReleaseQueueTests.Retaliation, 1, 2),
        ]);

        RunPublication pair = Felled(root: start, now: Noon, portals: First);
        pair = Felled(root: pair, now: Noon, portals: "right.portal.2");
        Lanes(root: pair).Select(selector: row => row.id).ShouldBe(expected:
        [
            Wave(destroyed: First, source: "left.portal.1"),
            Wave(destroyed: "right.portal.2", source: "left.portal.1"),
            Wave(destroyed: "right.portal.2", source: "right.portal.3"),
        ]);
    }

    /// <summary>
    /// E078: two destructions of one moment give four different waves. Their triggers follow the destroyed portal and
    /// then the source, whatever the order of the hits is and whichever source is closer.
    /// </summary>
    [Fact]
    public void Phase08_E078_JointDestructions_GiveOneWavePerPair()
    {
        string[] fallen = [First, "right.portal.2"];
        foreach (string[] order in new[] { fallen, [.. fallen.Reverse()] })
        {
            RunPublication root = Felled(root: ReleaseQueueTests.Start(at: Noon), now: Noon, portals: order);
            root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Trigger)).ShouldBe(expected:
            [
                (Wave(destroyed: First, source: "left.portal.1"), 1),
                (Wave(destroyed: First, source: "right.portal.3"), 2),
                (Wave(destroyed: "right.portal.2", source: "left.portal.1"), 3),
                (Wave(destroyed: "right.portal.2", source: "right.portal.3"), 4),
            ]);
        }

        Felled(root: ReleaseQueueTests.Start(at: Noon), now: Noon, portals: "left.portal.1").Campaign.Waves.Select(
                selector: wave => (wave.SourceId, wave.Trigger)).ShouldBe(expected:
                        [("left.portal.2", 1), (First, 2)]);
    }

    /// <summary>
    /// E079: the wave IDs survive a restore and stand in ordinal order. The public world of the host and of a guest
    /// names no wave, no trigger and no retaliation, and no camp event tells about it.
    /// </summary>
    [Fact]
    public void Phase08_E079_WaveIds_StayWithTheHost()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 1000);
        (string, long, string)[] events = CampClockTests.Events(session: session);
        PortalDefenseTests.Blow(session: session, portal: "left.portal.1", id: "survivor-03");
        Fell(session: session, portal: First);
        string[] ids =
        [
            "wave.defense.left.portal.1.1", "wave.retaliation.right.portal.1.left.portal.1",
            "wave.retaliation.right.portal.1.right.portal.2",
        ];
        foreach (FoundationSession run in new[] { session, PortalDefenseTests.Restored(session: session) })
        {
            CampSeamTests.Root(session: run).Campaign.Waves.Select(selector: wave => wave.Id).ShouldBe(
                    expected: ids);
        }

        Silent(session: session);
        CampClockTests.Events(session: session).ShouldBe(expected: events);
        session.Step(elapsedMilliseconds: 10_000);
        CampSeamTests.Root(session: session).Campaign.Waves.Select(selector: wave => wave.Id).ShouldBe(expected: ids);
        Silent(session: session);
        CampClockTests.Events(session: session).ShouldBe(expected: events);
    }

    /// <summary>
    /// A hit and a destruction on day 3 keep stage 0, although their source is busy until day 4. The zombies are drawn
    /// with the old weights and quality. A hit and a destruction on day 4 use stage 1.
    /// </summary>
    [Fact]
    public void Trigger_BeforeEscalation_KeepsItsStage()
    {
        const long Dawn = 2_700_000;
        const string Source = "left.portal.1";
        RunPublication root = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: Dawn - 10_000), waves:
                [ReleaseQueueTests.Wave(kind: WaveKind.Defense, trigger: 1, count: 6, window: 60_000, source: Source,
                        at: Dawn - 10_000)]);
        root = PortalDefenseTests.Struck(root: ReleaseQueueTests.Settle(root: root, now: Dawn - 9000),
                now: Dawn - 5000, PortalDefenseTests.Hit(portal: Source), Lethal(portal: First));
        root = ReleaseQueueTests.Settle(root: root, now: Dawn + 49_999);
        CampaignWave[] waiting = [.. root.Campaign.Waves.Where(predicate: wave => wave.SourceId is Source
                && wave.StartedAt is null)];
        waiting.Select(selector: wave => wave.Id).ShouldBe(expected:
                [PortalDefenseTests.Defense(portal: Source, number: 2), Wave(destroyed: First, source: Source)]);
        root = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: root));
        root = ReleaseQueueTests.Settle(root: root, now: Dawn + 60_000);
        CampaignWave late = root.Campaign.Waves.ShouldHaveSingleItem();
        (late.Id, late.StartedAt).ShouldBe(expected: (waiting[1].Id, Dawn + 60_000));
        PortalDefenseTests.Strength(wave: late).ShouldBe(expected: (0, 6, 60_000, "Q0"));
        root = ReleaseQueueTests.Settle(root: root, now: Dawn + 120_000);
        foreach (CampaignWave wave in waiting)
        {
            PortalDefenseTests.Strength(wave: wave).ShouldBe(expected: (0, 6, wave.Inputs.WindowMs, "Q0"));
            Drawn(root: root, wave: wave.Id, count: 6, stage: 0);
        }

        root = PortalDefenseTests.Struck(root: root, now: Dawn + 121_000, PortalDefenseTests.Hit(portal: Source),
                Lethal(portal: "right.portal.2"));
        root.Campaign.Waves.Select(selector: PortalDefenseTests.Strength).ShouldBe(expected:
                [(1, 6, 10_000, "Q1"), (1, 10, 60_000, "Q1"), (1, 10, 60_000, "Q1")]);
        root.Campaign.Waves.ShouldAllBe(elementPredicate: wave => wave.Inputs.Weights.SequenceEqual(
                items: PortalDefenseTests.Weights[1]));
        root = ReleaseQueueTests.Settle(root: root, now: Dawn + 200_000);
        Drawn(root: root, wave: PortalDefenseTests.Defense(portal: Source, number: 3), count: 6, stage: 1);
        Drawn(root: root, wave: Wave(destroyed: "right.portal.2", source: "right.portal.3"), count: 10, stage: 1);
    }

    /// <summary>
    /// A source with a running and a waiting retaliation falls. Its work is gone, and its living zombies keep
    /// everything. The other source goes on, and the new destruction gets its own waves from the portals that are the
    /// nearest now.
    /// </summary>
    [Fact]
    public void Retaliation_SourceFalls_LosesOnlyItsWork()
    {
        const string Source = "right.portal.2";
        RunPublication root = Felled(root: ReleaseQueueTests.Start(at: Noon), now: Noon, portals: First);
        root = Felled(root: root, now: Noon + 1000, portals: "left.portal.1");
        root = ReleaseQueueTests.Settle(root: root, now: Noon + 15_000);
        string[] living = [.. root.Campaign.Zombies.Where(predicate: row => row.SourceId is Source).Select(
                selector: row => row.Id)];
        living.Length.ShouldBe(expected: 2);
        root.Campaign.Waves.Count(predicate: wave => wave.SourceId is Source).ShouldBe(expected: 2);
        RunPublication lost = Felled(root: root, now: Noon + 15_000, portals: Source);
        Lanes(root: lost).ShouldBe(expected:
        [
            (Wave(destroyed: "left.portal.1", source: "left.portal.2"), Noon + 1000),
            (Wave(destroyed: Source, source: "left.portal.2"), null),
            (Wave(destroyed: Source, source: "right.portal.3"), Noon + 15_000),
        ]);
        RunPublication end = ReleaseQueueTests.Settle(root: lost, now: Noon + 130_000);
        end.Campaign.Waves.ShouldBeEmpty();
        end.Campaign.Zombies.Where(predicate: row => row.SourceId is Source).Select(selector: row => row.Id).ShouldBe(
                expected: living);
        foreach (string id in living)
        {
            Body(root: end, id: id).ShouldBe(expected: Body(root: root, id: id));
            RegularWaveTests.Belongings(inventory: end.Inventory, id: id).ShouldBe(
                    expected: RegularWaveTests.Belongings(inventory: root.Inventory, id: id));
        }

        foreach (string wave in Lanes(root: lost).Select(selector: row => row.id))
        {
            PortalDefenseTests.Sent(root: end, wave: wave).ShouldBe(expected: 6);
        }
    }

    /// <summary>
    /// One portal is hit in the moment in which its neighbour falls. The defense gets the first trigger, but it is not
    /// ready yet, so the retaliation starts at once and the defenders come after its window.
    /// </summary>
    [Fact]
    public void Retaliation_WithDefenseAtTheSameSource_StartsFirst()
    {
        const string Source = "right.portal.2";
        RunPublication root = PortalDefenseTests.Struck(root: ReleaseQueueTests.Start(at: Noon), now: Noon,
                Lethal(portal: First), PortalDefenseTests.Hit(portal: Source));
        root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Trigger, wave.StartedAt)).ShouldBe(expected:
        [
            (PortalDefenseTests.Defense(portal: Source), 1, null),
            (Wave(destroyed: First, source: "left.portal.1"), 2, Noon),
            (Wave(destroyed: First, source: Source), 3, Noon),
        ]);
        (string id, long? started) next = Lanes(root: ReleaseQueueTests.Settle(root: root, now: Noon + 59_999))[0];
        next.ShouldBe(expected: (PortalDefenseTests.Defense(portal: Source), null));
        Lanes(root: ReleaseQueueTests.Settle(root: root, now: Noon + 60_000)).ShouldBe(expected:
                [(PortalDefenseTests.Defense(portal: Source), Noon + 60_000)]);
    }

    private const string First = "right.portal.1";
    private const long Noon = ReleaseQueueTests.Noon;

    private static string Wave(string destroyed, string source)
    {
        return "wave.retaliation." + destroyed + "." + source;
    }

    /// <summary>Gives a hit that destroys every portal of the packaged table.</summary>
    private static PortalHit Lethal(string portal)
    {
        return PortalDefenseTests.Hit(portal: portal, damage: 8000);
    }

    /// <summary>Settles one step in which these portals fall.</summary>
    private static RunPublication Felled(RunPublication root, long now, params string[] portals)
    {
        return PortalDefenseTests.Struck(root: root, now: now, hits: [.. portals.Select(selector: Lethal)]);
    }

    /// <summary>Brings a portal to 5 health and lets a real blow destroy it now.</summary>
    private static void Fell(FoundationSession session, string portal)
    {
        PortalBarrierTests.Hurt(session: session, portalId: portal, health: 5);
        PortalDefenseTests.Blow(session: session, portal: portal, id: "survivor-02");
        RunPublication root = CampSeamTests.Root(session: session);
        PortalDefenseTests.Portal(root: root, id: portal).DestroyedAt.ShouldBe(expected: root.ElapsedMilliseconds);
    }

    /// <summary>Lists the waves with the instants at which they started.</summary>
    private static (string id, long? started)[] Lanes(RunPublication root)
    {
        return [.. root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.StartedAt))];
    }

    private static RunSurvivor Body(RunPublication root, string id)
    {
        return root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id, right: id));
    }

    /// <summary>Checks that a wave sent its zombies with the weights and the quality of a stage.</summary>
    private static void Drawn(RunPublication root, string wave, int count, int stage)
    {
        ZombieRecord[] records = [.. root.Campaign.Zombies.Where(predicate: row => CampOrderTests.Same(
                left: row.WaveId, right: wave))];
        records.Length.ShouldBe(expected: count);
        foreach ((int index, ZombieRecord record) in records.Index())
        {
            _ = RegularWaveTests.Drawn(root: root, record: record, index: index, quality: "Q" + stage,
                    weights: root.Definitions.Campaign.Progression.Stages[stage].Weights);
        }
    }

    /// <summary>
    /// Reads the public world as the host has it and as a guest has it after the wire. Neither names a wave.
    /// </summary>
    private static void Silent(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        var guest = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = guest.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        foreach (string text in new[] { world.GetRawText(), received.ShouldNotBeNull().world.GetRawText() })
        {
            text.ShouldContain(expected: "CampEvents");
            foreach (string secret in new[] { "retaliation", "wave.", "trigger", "defenders" })
            {
                text.ShouldNotContain(expected: secret, customMessage: secret, caseSensitivity: Case.Insensitive);
            }
        }
    }
}
