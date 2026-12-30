using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the answer of a damaged portal: defenders from this portal after the silent delay, with the strength of the
/// hit, and not again before the cooldown is over.
/// </summary>
[Trait("Tier", "1")]
public sealed class PortalDefenseTests
{
    /// <summary>
    /// A player shoots the nearest portal on day 1 and gets six defenders after two seconds. Later one arrow destroys
    /// the portal, and in the same publication both nearest living portals send their first zombie. A restore at any
    /// point changes nothing. The short states of a fight, which a restore ends, end in every run before the last one.
    /// </summary>
    [Fact]
    public void PortalDefense_Tracer_HitThenDestruction()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Put(session: session, id: SurvivorsMeleeTests.Owner, x: 90_000, facing: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand");
        BowShots.Loose(session: session, aim: BowShots.Raised(session: session, x: 100_000, y: 1600)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = CampSeamTests.Root(session: session);
        long hit = root.ElapsedMilliseconds;
        CampaignPortal portal = Portal(root: root, id: Nearest);
        (portal.Health, portal.LastDefenseAt, portal.Defenses).ShouldBe(expected: (2478m, hit, 1));
        CampaignWave wave = root.Campaign.Waves.ShouldHaveSingleItem();
        (wave.Id, wave.Kind, wave.TriggeredAt, wave.ReadyAt, wave.StartedAt).ShouldBe(expected:
                (Defense(portal: Nearest), WaveKind.Defense, hit, hit + 2000, null));
        (wave.Inputs.Stage, wave.Inputs.Count, wave.Inputs.WindowMs, wave.Inputs.Quality).ShouldBe(
                expected: (0, 6, 10_000, "Q0"));
        root.Campaign.Zombies.ShouldBeEmpty();
        FoundationSession[] runs = [session, Restored(session: session)];
        Each(runs: runs, milliseconds: 2000);
        ZombieRecord first = CampSeamTests.Root(session: session).Campaign.Zombies.ShouldHaveSingleItem();
        (first.WaveId, first.SourceId).ShouldBe(expected: (Defense(portal: Nearest), Nearest));
        Place(root: CampSeamTests.Root(session: session), id: first.Id).ShouldBe(expected: 102_000);
        Each(runs: runs, milliseconds: 3000);
        runs = [.. runs, Restored(session: session)];
        Each(runs: runs, milliseconds: 7000);
        root = CampSeamTests.Root(session: session);
        Sent(root: root, wave: Defense(portal: Nearest)).ShouldBe(expected: 6);
        root.Campaign.Waves.ShouldBeEmpty();

        foreach (FoundationSession run in runs)
        {
            run.Step(elapsedMilliseconds: 20_000);
            PortalBarrierTests.Hurt(session: run, portalId: Nearest, health: 10);
            Put(session: run, id: "survivor-02", x: 115_000, facing: -1);
            Shoot(session: run, id: "survivor-02", aim: 100_000);
            run.Step(elapsedMilliseconds: 1000);
        }

        root = CampSeamTests.Root(session: session);
        long fall = root.ElapsedMilliseconds;
        Portal(root: root, id: Nearest).DestroyedAt.ShouldBe(expected: fall);
        root.Campaign.Waves.Select(selector: row => (row.Id, row.TriggeredAt, row.StartedAt)).ShouldBe(expected:
        [
            ("wave.retaliation.right.portal.1.left.portal.1", fall, fall),
            ("wave.retaliation.right.portal.1.right.portal.2", fall, fall),
        ]);
        root.Campaign.Zombies.Skip(count: 6).Select(selector: row => (row.SourceId, Place(root: root, id: row.Id)))
                .ShouldBe(expected: [("left.portal.1", -102_000), ("right.portal.2", 192_000)]);
        foreach (FoundationSession run in runs)
        {
            FightDriver.Calm(session: run);
        }

        runs = [.. runs, Restored(session: session)];
        Each(runs: runs, milliseconds: 15_000);
        CampSeamTests.Root(session: session).Campaign.Zombies.Length.ShouldBe(expected: 10);
    }

    /// <summary>
    /// E065: a blow of 8 damage gives one wave that is ready 2,000 ms later. Nobody comes one millisecond before. The
    /// six defenders come up to 8,333 ms later, and the portal is busy for the whole window of 10,000 ms. The smallest
    /// damage above 0 is enough.
    /// </summary>
    [Fact]
    public void Phase08_E065_Defenders_ComeAfterTheDelay()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 1000);
        Blow(session: session, portal: Nearest, id: "survivor-02");
        RunPublication root = CampSeamTests.Root(session: session);
        Portal(root: root, id: Nearest).Health.ShouldBe(expected: 2492);
        CampaignWave wave = root.Campaign.Waves.ShouldHaveSingleItem();
        (wave.Id, wave.TriggeredAt, wave.ReadyAt, wave.StartedAt).ShouldBe(expected:
                (Defense(portal: Nearest), 1000, 3000, null));
        ReleaseQueueTests.Times(root: root, duration: 20_000).ShouldBe(expected: _spawns.Select(selector: at =>
                (at, Defense(portal: Nearest))));
        foreach ((long at, int sent, int waves) in new (long, int, int)[]
        {
            (1999, 0, 1), (2000, 1, 1), (10_332, 5, 1), (10_333, 6, 1), (11_999, 6, 1), (12_000, 6, 0),
        })
        {
            CampSafetyTests.StepTo(session: session, elapsed: 1000 + at);
            root = CampSeamTests.Root(session: session);
            (root.Campaign.Zombies.Length, root.Campaign.Waves.Length).ShouldBe(expected: (sent, waves));
        }

        RunPublication slight = Struck(root: ReleaseQueueTests.Start(at: Noon), now: Noon,
                hits: Hit(portal: Nearest, damage: 0.001m));
        slight.Campaign.Waves.ShouldHaveSingleItem().ReadyAt.ShouldBe(expected: Noon + 2000);
    }

    /// <summary>
    /// E066: a second blow 29,999 ms after the trigger costs health and nothing else. A blow at 30,000 ms gives the
    /// second wave of this portal.
    /// </summary>
    [Fact]
    public void Phase08_E066_Cooldown_EndsAfterThirtySeconds()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 1000);
        Blow(session: session, portal: Nearest, id: "survivor-02");
        CampSafetyTests.StepTo(session: session, elapsed: 30_999);
        Blow(session: session, portal: Nearest, id: "survivor-03");
        RunPublication root = CampSeamTests.Root(session: session);
        CampaignPortal portal = Portal(root: root, id: Nearest);
        (portal.Health, portal.LastDefenseAt, portal.Defenses).ShouldBe(expected: (2484m, 1000L, 1));
        root.Campaign.Waves.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1);
        CampSeamTests.Root(session: session).Campaign.Waves.ShouldBeEmpty();
        Blow(session: session, portal: Nearest, id: "survivor-04");
        root = CampSeamTests.Root(session: session);
        portal = Portal(root: root, id: Nearest);
        (portal.Health, portal.LastDefenseAt, portal.Defenses).ShouldBe(expected: (2476m, 31_000L, 2));
        CampaignWave wave = root.Campaign.Waves.ShouldHaveSingleItem();
        (wave.Id, wave.ReadyAt).ShouldBe(expected: (Defense(portal: Nearest, number: 2), 33_000));
    }

    /// <summary>
    /// E067: people beside the portal, a blow out of reach and a shot to the other side call nobody. Hits without
    /// damage, on an unknown portal and on a destroyed one keep the whole campaign. A hit that destroys the portal
    /// gives it no defenders.
    /// </summary>
    [Fact]
    public void Phase08_E067_WithoutDamage_NobodyComes()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Put(session: session, id: "survivor-02", x: 99_000, facing: 1);
        Put(session: session, id: "survivor-03", x: 97_999, facing: 1);
        session.AttackUncontrolled(survivorId: "survivor-03", sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Put(session: session, id: "survivor-04", x: 95_000, facing: -1);
        Shoot(session: session, id: "survivor-04", aim: 85_000);
        session.Step(elapsedMilliseconds: 5000);
        RunPublication root = CampSeamTests.Root(session: session);
        root.Combat.Arrows.ShouldBeEmpty();
        root.Campaign.Portals.ShouldAllBe(elementPredicate: portal => portal.LastDefenseAt == null
                && portal.Defenses == 0);
        (root.Campaign.Waves.Length, root.Campaign.Zombies.Length).ShouldBe(expected: (0, 0));

        RunPublication start = ReleaseQueueTests.Start(at: Noon, destroyed: ["left.portal.1"]);
        CampaignMoment harmless = Moment(root: start, now: Noon, hits:
        [
            Hit(portal: Nearest, damage: 0), Hit(portal: Nearest, damage: -5), Hit(portal: "right.portal.4"),
            Hit(portal: ""), Hit(portal: "left.portal.1"),
        ]);
        RunCampaign.Settle(moment: harmless).Campaign.ShouldBeSameAs(expected: start.Campaign);

        RunPublication fallen = Struck(root: start, now: Noon, Hit(portal: Nearest, damage: 2000),
                Hit(portal: Nearest, damage: 500));
        CampaignPortal ruin = Portal(root: fallen, id: Nearest);
        (ruin.DestroyedAt, ruin.LastDefenseAt, ruin.Defenses).ShouldBe(expected: (Noon, null, 0));
        fallen.Campaign.Waves.ShouldAllBe(elementPredicate: wave => wave.Kind == WaveKind.Retaliation);
    }

    /// <summary>
    /// E068: a portal that falls one millisecond before the end of the delay sends nobody, and one that falls after
    /// three of six keeps only these three. No other portal sends the rest. Forty living defenders of the portal hold
    /// the next six not back.
    /// </summary>
    [Fact]
    public void Phase08_E068_LostPortal_SendsNoMore()
    {
        RunPublication hit = Struck(root: ReleaseQueueTests.Start(at: Noon), now: Noon, hits: Hit(portal: Nearest));
        foreach ((long at, int sent) in new[] { (1999L, 0), (6000L, 3) })
        {
            RunPublication before = ReleaseQueueTests.Settle(root: hit, now: Noon + at - 1);
            Sent(root: before, wave: Defense(portal: Nearest)).ShouldBe(expected: sent);
            RunPublication after = Struck(root: before, now: Noon + at, hits: Hit(portal: Nearest, damage: 2500));
            after.Campaign.Waves.ShouldAllBe(elementPredicate: wave => wave.Kind == WaveKind.Retaliation);
            after = ReleaseQueueTests.Settle(root: after, now: Noon + 70_000);
            Sent(root: after, wave: Defense(portal: Nearest)).ShouldBe(expected: sent);
            after.Campaign.Zombies.Count(predicate: row => row.WaveId.StartsWith(value: "wave.retaliation.",
                    comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 12);
            after.Campaign.Zombies.Length.ShouldBe(expected: sent + 12);
        }

        RunPublication crowd = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Queued(waves:
                [ReleaseQueueTests.Wave(kind: WaveKind.Defense, trigger: 1, count: 40, window: 1, number: 7)]),
                now: Noon + 1);
        crowd.Population.Survivors.Count(predicate: row => row.Hostile && row.Health > 0).ShouldBe(expected: 40);
        crowd.Campaign.Zombies.ShouldAllBe(elementPredicate: row => row.SourceId == Nearest);
        crowd = Struck(root: crowd, now: Noon + 100, hits: Hit(portal: Nearest));
        crowd.Campaign.Waves.ShouldHaveSingleItem().Inputs.Count.ShouldBe(expected: 6);
        ReleaseQueueTests.Times(root: crowd, duration: 20_000).Select(selector: row => row.at).ShouldBe(
                expected: _spawns);
    }

    /// <summary>
    /// E069: a damaged portal answers itself, also while nearer ones live, with its own number of defenders and the
    /// higher of the present stage and its own lowest one.
    /// </summary>
    [Theory]
    [InlineData(1, 1, 2500, 6, 0)]
    [InlineData(1, 2, 5000, 10, 1)]
    [InlineData(1, 3, 8000, 14, 2)]
    [InlineData(4, 1, 2500, 6, 1)]
    [InlineData(4, 3, 8000, 14, 2)]
    [InlineData(7, 1, 2500, 6, 2)]
    [InlineData(7, 2, 5000, 10, 2)]
    [InlineData(13, 3, 8000, 14, 4)]
    public void Phase08_E069_EachPortal_SendsItsOwnDefenders(int day, int rank, int health, int count, int stage)
    {
        long now = ((day - 1) * 900_000L) + 1000;
        foreach (string portal in new[] { "left.portal." + rank, "right.portal." + rank })
        {
            RunPublication root = ReleaseQueueTests.Start(at: now);
            Portal(root: root, id: portal).Health.ShouldBe(expected: health);
            root = Struck(root: root, now: now, hits: Hit(portal: portal));
            CampaignWave wave = root.Campaign.Waves.ShouldHaveSingleItem();
            (wave.Id, wave.SourceId).ShouldBe(expected: (Defense(portal: portal), portal));
            Strength(wave: wave).ShouldBe(expected: (stage, count, 10_000, "Q" + stage));
            wave.Inputs.Weights.ShouldBe(expected: Weights[stage]);
            root = ReleaseQueueTests.Settle(root: root, now: now + 11_999);
            root.Campaign.Zombies.Length.ShouldBe(expected: count);
            root.Campaign.Zombies.ShouldAllBe(elementPredicate: row => row.SourceId == portal);
            foreach ((int index, ZombieRecord record) in root.Campaign.Zombies.Index())
            {
                _ = RegularWaveTests.Drawn(root: root, record: record, index: index, quality: "Q" + stage,
                        weights: root.Definitions.Campaign.Progression.Stages[stage].Weights);
            }
        }
    }

    /// <summary>
    /// E070: more blows at the same millisecond, blows during the delay and the cooldown, a second settlement of the
    /// moment and a restore add no wave and do not move the time of the last defense.
    /// </summary>
    [Fact]
    public void Phase08_E070_MoreHits_AddNoWave()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 1000);
        foreach (long at in new long[] { 1000, 2000, 2900, 28_000 })
        {
            CampSafetyTests.StepTo(session: session, elapsed: at);
            foreach (string id in CampOrderTests.Crew)
            {
                Blow(session: session, portal: Nearest, id: id);
            }

            session = Restored(session: session);
        }

        RunPublication root = CampSeamTests.Root(session: session);
        CampaignPortal portal = Portal(root: root, id: Nearest);
        (portal.Health, portal.LastDefenseAt, portal.Defenses).ShouldBe(expected: (2500m - 96, 1000L, 1));
        (root.Campaign.Waves.Length, root.Campaign.NextTrigger, root.Campaign.LastZombie).ShouldBe(
                expected: (0, 2, 6));

        RunPublication start = ReleaseQueueTests.Start(at: Noon);
        RunPublication once = Struck(root: start, now: Noon, hits: Hit(portal: Nearest));
        RunPublication many = Struck(root: start, now: Noon, hits: [.. Enumerable.Repeat(element:
                Hit(portal: Nearest), count: 11)]);
        Sketch(root: many).ShouldBe(expected: Sketch(root: once));
        CampaignMoment moment = Moment(root: start, now: Noon, hits: Hit(portal: Nearest));
        CampaignFrame again = RunCampaign.Settle(moment: new CampaignMoment(previous: moment.Previous,
                interval: moment.Interval, campaign: once.Campaign, candidate: moment.Candidate, loot: moment.Loot));
        again.Campaign.Waves.ShouldBe(expected: once.Campaign.Waves);
        again.Campaign.NextTrigger.ShouldBe(expected: 2);
        RunPublication restored = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: once));
        ReleaseQueueTests.Same(first: Struck(root: restored, now: Noon, hits: Hit(portal: Nearest)),
                second: Struck(root: once, now: Noon, hits: Hit(portal: Nearest)));
        Sketch(root: Struck(root: restored, now: Noon, hits: Hit(portal: Nearest))).ShouldBe(
                expected: Sketch(root: once));
    }

    /// <summary>
    /// E071: two attackers of one moment give one wave. Two portals that are hit in one moment give one wave each, and
    /// the trigger numbers follow the portal IDs, not the order of the hits.
    /// </summary>
    [Fact]
    public void Phase08_E071_JointHits_GiveOneWavePerPortal()
    {
        RunPublication start = ReleaseQueueTests.Start(at: Noon);
        PortalHit[] hits =
        [
            Hit(portal: Nearest), Hit(portal: "left.portal.3"), Hit(portal: Nearest, source: "survivor-03"),
        ];
        foreach (PortalHit[] order in new[] { hits, [.. hits.Reverse()] })
        {
            RunPublication root = Struck(root: start, now: Noon + 16, hits: order);
            root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Trigger, wave.ReadyAt)).ShouldBe(expected:
            [
                (Defense(portal: "left.portal.3"), 1, Noon + 2016), (Defense(portal: Nearest), 2, Noon + 2016),
            ]);
            root.Campaign.NextTrigger.ShouldBe(expected: 3);
            Portal(root: root, id: Nearest).Health.ShouldBe(expected: 2484);
        }

        Struck(root: start, now: Noon, Hit(portal: Nearest), Hit(portal: Nearest, source: "survivor-03"))
                .Campaign.Waves.ShouldHaveSingleItem();
    }

    /// <summary>
    /// One step over the whole defense, steps of 1 ms around two spawns and a restore in the middle give the same
    /// waves, zombies, belongings and numbers.
    /// </summary>
    [Fact]
    public void Defense_OneStepOrMany_GivesTheSameSpawns()
    {
        RunPublication start = Struck(root: ReleaseQueueTests.Start(at: Noon), now: Noon, hits: Hit(portal: Nearest));
        RunPublication whole = ReleaseQueueTests.Settle(root: start, now: Noon + 12_000);
        Sent(root: whole, wave: Defense(portal: Nearest)).ShouldBe(expected: 6);
        RunPublication split = start;
        foreach (long at in Enumerable.Range(start: 1990, count: 20).Concat(second: Enumerable.Range(start: 3656,
                count: 20)).Append(element: 5000).Append(element: 12_000))
        {
            split = ReleaseQueueTests.Settle(root: split, now: Noon + at);
            split = at is 5000 ? ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: split)) : split;
        }

        ReleaseQueueTests.Same(first: split, second: whole);
    }

    /// <summary>
    /// The first day and the first night give defenders like any other time. In night 2 the regular wave of the portal
    /// ends its window first, and then the defenders come.
    /// </summary>
    [Fact]
    public void Defense_DuringGraceAndNight_Works()
    {
        foreach (long at in new[] { 100_000L, 700_000L })
        {
            RunPublication root = Struck(root: ReleaseQueueTests.Start(at: at), now: at, hits: Hit(portal: Nearest));
            ReleaseQueueTests.Times(root: root, duration: 20_000).Select(selector: row => row.at).ShouldBe(
                    expected: _spawns);
        }

        const long Dusk = RegularWaveTests.Dusk;
        RunPublication night = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 1),
                now: Dusk + 30_000);
        night = Struck(root: night, now: Dusk + 30_000, hits: Hit(portal: Nearest));
        ReleaseQueueTests.Times(root: night, duration: 100_000).Where(predicate: row =>
                row.wave is not RegularWaveTests.Left).ShouldBe(expected:
                [
                    (15_000, RegularWaveTests.Right), (30_000, RegularWaveTests.Right),
                    (45_000, RegularWaveTests.Right),
                    .. _spawns.Select(selector: at => (at + 58_000, Defense(portal: Nearest))),
                ]);
    }

    /// <summary>The variant weights of the five stages as the specification gives them.</summary>
    internal static ImmutableArray<ImmutableArray<int>> Weights { get; } =
    [
        [75, 20, 0, 0, 0, 5, 0], [55, 20, 5, 5, 5, 8, 2], [35, 20, 12, 10, 8, 10, 5], [25, 20, 15, 15, 10, 10, 5],
        [20, 15, 20, 20, 10, 10, 5],
    ];

    /// <summary>Gives one hit of a survivor.</summary>
    internal static PortalHit Hit(string portal, decimal damage = 8, string source = "survivor-02")
    {
        return new PortalHit(portalId: portal, sourceId: source, sourceKind: DamageSourceKind.Survivor,
                damage: damage, at: 0);
    }

    /// <summary>Builds the moment of a step by hand, with these hits in its combat state.</summary>
    internal static CampaignMoment Moment(RunPublication root, long now, params PortalHit[] hits)
    {
        CampaignMoment moment = ReleaseQueueTests.MomentOf(root: root, now: now);
        return new CampaignMoment(previous: moment.Previous, interval: moment.Interval, campaign: moment.Campaign,
                candidate: new CampBundle(camp: moment.Candidate.Camp,
                        population: moment.Candidate.Population, inventory: moment.Candidate.Inventory,
                        world: moment.Candidate.World, combat: hits.Aggregate(seed: moment.Candidate.Combat,
                                func: (combat, hit) => combat.WithPortalHit(hit: hit))), loot: moment.Loot);
    }

    /// <summary>Settles one step by hand, with these hits, and gives the next root.</summary>
    internal static RunPublication Struck(RunPublication root, long now, params PortalHit[] hits)
    {
        return ReleaseQueueTests.Publish(root: root, frame: RunCampaign.Settle(moment: Moment(root: root, now: now,
                hits: hits)), now: now);
    }

    /// <summary>
    /// Lets a survivor without a player strike the camp side of a portal once with fists. Then it is at the main
    /// building again, so no zombie stands between the next one and the portal.
    /// </summary>
    internal static void Blow(FoundationSession session, string portal, string id)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        long x = root.Camp.Territory.Portals.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                right: portal)).X;
        int side = Math.Sign(value: x);
        Put(session: session, id: id, x: x - (side * 1000), facing: side);
        session.AttackUncontrolled(survivorId: id, sequence: root.Snapshot.Revision + 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Put(session: session, id: id, x: root.World.MainBuilding.X, facing: side);
    }

    internal static CampaignPortal Portal(RunPublication root, string id)
    {
        return root.Campaign.Portals.Single(predicate: portal => CampOrderTests.Same(left: portal.Id, right: id));
    }

    /// <summary>Counts the zombies that a wave sent.</summary>
    internal static int Sent(RunPublication root, string wave)
    {
        return root.Campaign.Zombies.Count(predicate: row => CampOrderTests.Same(left: row.WaveId, right: wave));
    }

    /// <summary>Gets stage, count, window and quality of a wave.</summary>
    internal static (int stage, int count, long window, string quality) Strength(CampaignWave wave)
    {
        return (wave.Inputs.Stage, wave.Inputs.Count, wave.Inputs.WindowMs, wave.Inputs.Quality);
    }

    /// <summary>Loads the snapshot of a session into a new one, which must give the same bytes again.</summary>
    internal static FoundationSession Restored(FoundationSession session)
    {
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampSeamTests.Load(data: captured);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        return restored;
    }

    internal static string Defense(string portal, int number = 1)
    {
        return FormattableString.Invariant(formattable: $"wave.defense.{portal}.{number}");
    }

    private const string Nearest = "right.portal.1";
    private const long Noon = ReleaseQueueTests.Noon;

    /// <summary>The times of six defenders after the hit.</summary>
    private static readonly ImmutableArray<long> _spawns = [2000, 3666, 5333, 7000, 8666, 10_333];

    /// <summary>Steps every run and asserts that they still have the same state.</summary>
    private static void Each(IEnumerable<FoundationSession> runs, long milliseconds)
    {
        byte[]? first = null;
        foreach (FoundationSession run in runs)
        {
            run.Step(elapsedMilliseconds: milliseconds);
            byte[] captured = run.CaptureRunSnapshot();
            first ??= captured;
            captured.ShouldBe(expected: first);
        }
    }

    /// <summary>Writes the waves, the defense history and the next trigger without the portal health.</summary>
    private static string Sketch(RunPublication root)
    {
        return string.Join(separator: ';', values: root.Campaign.Waves.Select(selector: wave => FormattableString
                .Invariant(formattable: $"{wave.Id} {wave.Trigger} {wave.TriggeredAt} {wave.ReadyAt} {wave.Released}"))
                .Concat(second: root.Campaign.Portals.Select(selector: portal => FormattableString.Invariant(
                        formattable: $"{portal.Id} {portal.LastDefenseAt} {portal.Defenses}")))
                .Append(element: FormattableString.Invariant(formattable: $"{root.Campaign.NextTrigger}")));
    }

    private static decimal Place(RunPublication root, string id)
    {
        return root.World.Origin.X + root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(
                left: row.Id, right: id)).PositionSubunitsExact;
    }

    private static void Put(FoundationSession session, string id, decimal x, int facing)
    {
        decimal origin = CampSeamTests.Root(session: session).World.Origin.X;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: id, x: x - origin);
            JsonObject row = CampSafetyTests.Survivor(root: root, id: id);
            row["Facing"] = facing;
        });
    }

    /// <summary>Lets a survivor without a player shoot one arrow at a point 1.6 u above the ground.</summary>
    private static void Shoot(FoundationSession session, string id, decimal aim)
    {
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id);
        RunPublication root = CampSeamTests.Root(session: session);
        session.AttackUncontrolled(survivorId: id, sequence: root.Snapshot.Revision + 1, aim: new CombatAim(
                x: (double)aim, y: root.World.Origin.Y + root.World.GroundContactSubunits + 1600)).Status.ShouldBe(
                        expected: CombatStatus.Accepted);
    }
}
