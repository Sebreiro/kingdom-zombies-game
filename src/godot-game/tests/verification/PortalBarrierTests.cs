using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the portals as targets and as barriers: who can damage one, what falls with it, and that only its own way
/// opens, for good. Every place is a world place.
/// </summary>
[Trait("Tier", "1")]
public sealed class PortalBarrierTests
{
    /// <summary>
    /// One arrow of a warrior destroys the nearest portal. Health, time, flag and barrier change in one publication,
    /// the host and a guest still read the world, and the way is open for walking.
    /// </summary>
    [Fact]
    public void PortalTracer_ArrowDestroysPortal_OpensTheWay()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Hurt(session: session, portalId: Nearest, health: 10);
        Shoot(session: session, x: 95_000);
        CampOrderTests.Root(session: session).Combat.PortalHits.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 200);
        RunPublication root = CampOrderTests.Root(session: session);
        ProjectileImpact impact = root.Combat.Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.Damage, impact.Hit, impact.SourceId).ShouldBe(
                expected: (ProjectileKind.Portal, Nearest, 10m, null, Warrior));
        impact.At.ShouldBeLessThan(expected: 200);
        CampaignPortal portal = Portal(session: session, id: Nearest);
        (portal.Health, portal.DestroyedAt).ShouldBe(expected: (0m, 200L));
        Closed(session: session).ShouldBe(expected: _all.Remove(value: Nearest));
        root.World.SurvivorBarriers.Select(selector: barrier => barrier.Id).ShouldBe(
                expected: _all.Remove(value: Nearest));
        root.Combat.PortalHits.ShouldBeEmpty();
        root.Combat.Arrows.ShouldBeEmpty();
        CheckPublicEnd(session: session);
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampaignRootTests.Authored();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        Walk(session: session, id: Warrior, direction: 1, milliseconds: 4000);
        At(session: session, id: Warrior).ShouldBe(expected: 107_000);
        Put(session: session, id: Warrior, x: -95_000);
        Walk(session: session, id: Warrior, direction: -1, milliseconds: 4000);
        At(session: session, id: Warrior).ShouldBe(expected: -99_000);
    }

    /// <summary>A portal with health left keeps its barrier and has no destruction time.</summary>
    [Fact]
    public void PortalHit_LivingPortal_KeepsItClosed()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Shoot(session: session, x: 95_000);
        session.Step(elapsedMilliseconds: 200);
        CampaignPortal portal = Portal(session: session, id: Nearest);
        (portal.Health, portal.DestroyedAt).ShouldBe(expected: (2478m, null));
        Closed(session: session).ShouldBe(expected: _all);
        CampOrderTests.Root(session: session).World.SurvivorBarriers.Length.ShouldBe(expected: 6);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>A saved end at a portal needs a known portal, a friendly survivor and no hit on a body.</summary>
    [Fact]
    public void PortalImpact_ChangedSave_IsRefused()
    {
        FoundationSession session = CampaignRootTests.Authored();
        CampGuardTests.Hostile(session: session, id: "hostile-a", contactX: 200_000);
        Shoot(session: session, x: 95_000);
        session.Step(elapsedMilliseconds: 200);
        byte[] baseline = session.CaptureRunSnapshot();
        CampOrderTests.RoundTrip(session: session);
        foreach (Action<JsonObject> edit in new Action<JsonObject>[]
        {
            impact => impact["TargetId"] = "right.portal.4",
            impact => impact["SourceId"] = "hostile-a",
            impact => impact["SourceId"] = "nobody",
            impact => impact["SourceKind"] = (int)DamageSourceKind.Structure,
            impact => impact["Damage"] = -1,
            impact => impact["Damage"] = 10_001,
        })
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                    edit(obj: CampGuardTests.Impact(root: root)), problem: "RUN_SNAPSHOT_ARROW_IMPACT");
        }
    }

    /// <summary>
    /// Fists take 8 and a club 18 from the portal in front, up to the exact reach to the near face, from both sides.
    /// The club wears as on a body. An aim turns the warrior first, and somebody inside the box touches it.
    /// </summary>
    [Theory]
    [InlineData(99_000, 1, false, null, 8)]
    [InlineData(98_000, 1, false, null, 8)]
    [InlineData(97_999, 1, false, null, 0)]
    [InlineData(99_000, 1, true, null, 18)]
    [InlineData(97_600, 1, true, null, 18)]
    [InlineData(97_599, 1, true, null, 0)]
    [InlineData(99_000, 1, true, 90_000, 0)]
    [InlineData(99_000, -1, true, null, 0)]
    [InlineData(99_000, -1, true, 110_000, 18)]
    [InlineData(101_000, -1, false, null, 8)]
    [InlineData(102_400, -1, true, null, 18)]
    [InlineData(102_401, -1, true, null, 0)]
    [InlineData(101_000, 1, true, null, 0)]
    [InlineData(100_000, 1, true, null, 18)]
    [InlineData(100_000, -1, true, null, 18)]
    public void Melee_AtTheFace_DamagesThePortal(int x, int facing, bool club, int? aim, int damage)
    {
        FoundationSession session = CampaignRootTests.Authored();
        Put(session: session, id: Warrior, x: x, facing: facing);
        InventoryItem? weapon = club ? SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand",
                owner: Warrior) : null;
        CombatOutcome outcome = session.AttackUncontrolled(survivorId: Warrior, sequence: 1,
                aim: aim is { } side ? new CombatAim(x: side, y: 1000) : null);
        outcome.Status.ShouldBe(expected: CombatStatus.Accepted);
        outcome.Hits.ShouldBeEmpty();
        Portal(session: session, id: Nearest).Health.ShouldBe(expected: 2500 - damage);
        SurvivorsMeleeTests.Survivor(session: session, id: Warrior).Facing.ShouldBe(expected: aim is { } turned
                ? Math.Sign(value: turned - x) : facing);
        if (weapon is not null)
        {
            session.Inventory.Find(itemId: weapon.Id).ShouldNotBeNull().Condition.ShouldBe(
                    expected: weapon.Condition - (damage > 0 ? 1 : 0));
        }
    }

    /// <summary>
    /// A body in reach takes the strike before a portal. Two weapons choose for themselves: the longer one reaches the
    /// body, the shorter one only the portal.
    /// </summary>
    [Fact]
    public void Melee_BodyInReach_ComesFirst()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Put(session: session, id: Warrior, x: 98_000, facing: 1);
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand",
                owner: Warrior);
        CampGuardTests.Hostile(session: session, id: "hostile-a", contactX: 99_300);
        session.AttackUncontrolled(survivorId: Warrior, sequence: 1).Hits.ShouldHaveSingleItem().Damage.ShouldBe(
                expected: 18);
        Portal(session: session, id: Nearest).Health.ShouldBe(expected: 2500);
        session.Step(elapsedMilliseconds: 900);
        Put(session: session, id: Warrior, x: 98_000, facing: 1);
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand",
                owner: Warrior);
        session.AttackUncontrolled(survivorId: Warrior, sequence: 2).Hits.ShouldHaveSingleItem().Damage.ShouldBe(
                expected: 18);
        Portal(session: session, id: Nearest).Health.ShouldBe(expected: 2490);
        session.Inventory.Find(itemId: club.Id).ShouldNotBeNull().Condition.ShouldBe(expected: club.Condition - 2);
        session.Inventory.Find(itemId: knife.Id).ShouldNotBeNull().Condition.ShouldBe(
                expected: knife.Condition - 1);
    }

    /// <summary>A terrain blocker between a warrior and the face stops the strike.</summary>
    [Theory]
    [InlineData(98_500, 2500)]
    [InlineData(97_000, 2482)]
    public void Melee_BlockerBetween_StopsTheStrike(int blocker, int health)
    {
        FoundationSession session = CampaignRootTests.Authored();
        Put(session: session, id: Warrior, x: 98_000, facing: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: Warrior);
        RunWorld world = CampOrderTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: new RunWorld(origin: world.Origin,
                groundContactSubunits: world.GroundContactSubunits, mainBuilding: world.MainBuilding,
                ranges: world.Settings, defenses: world.Defenses, blockers: [new WorldBlocker(id: "rock",
                        minimum: new WorldPoint(x: blocker, y: 0), maximum: new WorldPoint(x: blocker + 100,
                                y: 2000))], hostiles: world.Hostiles, anchors: world.Anchors,
                survivorBarriers: world.SurvivorBarriers)).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: Warrior, sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Portal(session: session, id: Nearest).Health.ShouldBe(expected: health);
    }

    /// <summary>A player hurts a portal with fists, a club and a drawn bow.</summary>
    [Fact]
    public void Player_EveryAttack_DamagesThePortal()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Put(session: session, id: SurvivorsMeleeTests.Owner, x: 99_000, facing: 1);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Portal(session: session, id: Nearest).Health.ShouldBe(expected: 2492);
        FoundationSession club = CampaignRootTests.Authored();
        Put(session: club, id: SurvivorsMeleeTests.Owner, x: 99_000, facing: 1);
        _ = SurvivorsMeleeTests.Equip(session: club, id: "IT-04", slot: "right-hand");
        club.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Portal(session: club, id: Nearest).Health.ShouldBe(expected: 2482);
        FoundationSession bow = CampaignRootTests.Authored();
        Put(session: bow, id: SurvivorsMeleeTests.Owner, x: 90_000, facing: 1);
        _ = SurvivorsMeleeTests.Equip(session: bow, id: "IT-07", slot: "right-hand");
        _ = SurvivorsMeleeTests.Equip(session: bow, id: "IT-02", slot: "left-hand");
        BowShots.Loose(session: bow, aim: BowShots.Raised(session: bow, x: 100_000, y: 1600)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        bow.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Root(session: bow).Combat.Impacts.ShouldHaveSingleItem().SourceId.ShouldBe(
                expected: SurvivorsMeleeTests.Owner);
        Portal(session: bow, id: Nearest).Health.ShouldBe(expected: 2478);
    }

    /// <summary>
    /// The arrow of a stand-in and of a tower fly through a living portal, a zombie walks through it, and a zombie that
    /// strikes beside it hits nothing. The portal keeps its health.
    /// </summary>
    [Fact]
    public void Bystanders_NeverDamageAPortal()
    {
        FoundationSession session = CampaignRootTests.Authored();
        CampGuardTests.Hostile(session: session, id: "archer", contactX: 104_000, bow: true);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new CombatAim(x: 97_000, y: 1600)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 230);
        CampOrderTests.Root(session: session).Combat.Arrows.ShouldHaveSingleItem().At(now: 230).x.ShouldBeLessThan(
                expected: 99_000);
        FoundationSession tower = CampaignRootTests.Authored();
        CampGuardTests.Hostile(session: tower, id: "hostile-a", contactX: 104_000);
        RunPublication root = CampOrderTests.Root(session: tower);
        ProjectileArrow shot = RunProjectiles.LaunchFrom(combat: root.Combat, definitions: root.Definitions, now: 0,
                sourceId: "right.tower.2.guard.1", origin: (95_000, 3000), aim: new CombatAim(x: 104_000, y: 1000),
                damage: 14).ShouldNotBeNull();
        tower.Revisions.TryPublish(participants: root.Snapshot.Participants,
                combat: root.Combat.WithArrow(arrow: shot)).ShouldBeTrue();
        tower.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Root(session: tower).Combat.Impacts.ShouldHaveSingleItem().TargetId.ShouldBe(
                expected: "hostile-a");
        FoundationSession zombie = CampaignRootTests.Authored();
        string brute = ZombieArchetypeTests.Zombie(session: zombie, archetype: "brute",
                x: CampOrderTests.Relative(session: zombie, x: 103_000));
        zombie.AttackUncontrolled(survivorId: brute, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        zombie.Step(elapsedMilliseconds: 0);
        zombie.Step(elapsedMilliseconds: 2000);
        At(session: zombie, id: brute).ShouldBe(expected: 101_000);
        zombie.AttackUncontrolled(survivorId: brute, sequence: 2).Status.ShouldBe(expected: CombatStatus.Accepted);
        zombie.Step(elapsedMilliseconds: 4000);
        At(session: zombie, id: brute).ShouldBe(expected: 97_000);
        foreach (FoundationSession run in new[] { session, tower, zombie })
        {
            Portal(session: run, id: Nearest).Health.ShouldBe(expected: 2500);
            Closed(session: run).ShouldBe(expected: _all);
        }
    }

    /// <summary>
    /// E014: more blows and arrows on a destroyed portal, a second settlement of the moment and a step of 0 ms change
    /// neither portal, territory nor barriers.
    /// </summary>
    [Fact]
    public void Phase08_E014_FurtherHitsChangeNothing()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Destroy(session: session);
        string fallen = State(root: CampOrderTests.Root(session: session));
        session.Step(elapsedMilliseconds: 0);
        State(root: CampOrderTests.Root(session: session)).ShouldBe(expected: fallen);
        session.Step(elapsedMilliseconds: 1800);
        Put(session: session, id: "survivor-03", x: 99_000, facing: 1);
        session.AttackUncontrolled(survivorId: "survivor-03", sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        State(root: CampOrderTests.Root(session: session)).ShouldBe(expected: fallen);
        Shoot(session: session, x: 95_000, id: "survivor-04");
        session.Step(elapsedMilliseconds: 300);
        RunPublication root = CampOrderTests.Root(session: session);
        State(root: root).ShouldBe(expected: fallen);
        root.Combat.Impacts.ShouldBeEmpty();
        root.Combat.Arrows.ShouldHaveSingleItem();
        CampaignFrame frame = Settled(root: root, hits: [Hit(portal: Nearest, source: Warrior, damage: 50)]);
        State(campaign: frame.Campaign, candidate: frame.Candidate).ShouldBe(expected: fallen);
        FoundationSession living = CampaignRootTests.Authored();
        CampaignFrame first = Settled(root: CampOrderTests.Root(session: living),
                hits: [Hit(portal: Nearest, source: Warrior, damage: 5000)]);
        CampaignFrame second = RunCampaign.Settle(moment: new CampaignMoment(previous: first.Moment.Previous,
                interval: first.Moment.Interval, campaign: first.Campaign, candidate: With(bundle: first.Candidate,
                        hits: first.Moment.Candidate.Combat.PortalHits), loot: first.Loot));
        State(campaign: second.Campaign, candidate: second.Candidate).ShouldBe(expected: State(
                campaign: first.Campaign, candidate: first.Candidate));
        first.Campaign.Portals.Count(predicate: portal => portal.DestroyedAt == 0).ShouldBe(expected: 1);
    }

    /// <summary>
    /// E015: two arrows of one step destroy a portal once, at the end of the step, and the second one flies on. A blow
    /// between two steps counts with an arrow in flight. Two portals that fall in one moment open in one publication,
    /// and the order of the hits changes nothing. Unknown portals and hits without damage are ignored.
    /// </summary>
    [Fact]
    public void Phase08_E015_JointHitsDestroyOnce()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Hurt(session: session, portalId: Nearest, health: 40);
        Shoot(session: session, x: 95_000);
        Put(session: session, id: "survivor-03", x: 99_000, facing: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: "survivor-03");
        session.AttackUncontrolled(survivorId: "survivor-03", sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Portal(session: session, id: Nearest).Health.ShouldBe(expected: 22);
        Shoot(session: session, x: 94_000, id: "survivor-04");
        session.Step(elapsedMilliseconds: 250);
        RunPublication root = CampOrderTests.Root(session: session);
        root.Combat.Impacts.ShouldHaveSingleItem().Damage.ShouldBe(expected: 22);
        root.Combat.Arrows.ShouldHaveSingleItem().SourceId.ShouldBe(expected: "survivor-04");
        (Portal(session: session, id: Nearest).Health, Portal(session: session, id: Nearest).DestroyedAt)
                .ShouldBe(expected: (0m, 250L));
        FoundationSession pair = CampaignRootTests.Authored();
        pair.Step(elapsedMilliseconds: 1000);
        RunPublication before = CampOrderTests.Root(session: pair);
        ImmutableArray<PortalHit> hits =
        [
            Hit(portal: "left.portal.1", source: Warrior, damage: 1500), Hit(portal: Nearest, source: "survivor-03",
                    damage: 2000), Hit(portal: "left.portal.1", source: "survivor-03", damage: 1000),
            Hit(portal: Nearest, source: Warrior, damage: 700), Hit(portal: "right.portal.4", source: Warrior,
                    damage: 9000), Hit(portal: "right.portal.2", source: Warrior, damage: 0),
            Hit(portal: "right.portal.2", source: Warrior, damage: -5),
        ];
        pair.Revisions.TryPublish(participants: before.Snapshot.Participants, combat: With(
                bundle: RunCampPolicy.Of(root: before), hits: hits).Combat).ShouldBeTrue();
        RunPublication after = CampOrderTests.Root(session: pair);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.Campaign.Portals.Where(predicate: portal => portal.DestroyedAt == 1000).Select(
                selector: portal => portal.Id).ShouldBe(expected: ["left.portal.1", Nearest]);
        Closed(session: pair).ShouldBe(expected: _all.Remove(value: "left.portal.1").Remove(value: Nearest));
        Portal(session: pair, id: "right.portal.2").Health.ShouldBe(expected: 5000);
        foreach (ImmutableArray<PortalHit> order in new[] { hits, [.. hits.Reverse()] })
        {
            CampaignFrame frame = Settled(root: before, hits: order);
            State(campaign: frame.Campaign, candidate: frame.Candidate).ShouldBe(expected: State(root: after));
        }
    }

    /// <summary>A portal that falls takes its own waves with it, and the others keep theirs.</summary>
    [Fact]
    public void Destruction_DropsTheWavesOfThePortal()
    {
        RunPublication root = CampOrderTests.Root(session: CampaignRootTests.Authored());
        RunCampaign campaign = root.Campaign.WithWaves(waves: [Wave(portal: "left.portal.1", trigger: 1),
            Wave(portal: Nearest, trigger: 2)]);
        CampaignFrame frame = PortalDamage.Apply(frame: new CampaignFrame(moment: CampaignRootTests.Moment(root: root,
                duration: 0, campaign: campaign, candidate: With(bundle: RunCampPolicy.Of(root: root),
                        hits: [Hit(portal: Nearest, source: Warrior, damage: 2500)]))));
        frame.Campaign.Waves.Select(selector: wave => wave.SourceId).ShouldBe(expected: ["left.portal.1"]);
        frame.Candidate.Combat.PortalHits.ShouldHaveSingleItem();
        frame.Candidate.World.SurvivorBarriers.Select(selector: barrier => barrier.Id).ShouldBe(
                expected: _all.Remove(value: Nearest));
    }

    /// <summary>Sets the health of a living portal.</summary>
    internal static void Hurt(FoundationSession session, string portalId, decimal health)
    {
        CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Rows(root: root, name: "Portals")
                .Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row => CampOrderTests.Same(
                        left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: portalId))["Health"] = health);
    }

    private const string Nearest = "right.portal.1";
    private const string Warrior = "survivor-02";
    private static readonly ImmutableArray<string> _all =
    [
        "left.portal.1", "left.portal.2", "left.portal.3", "right.portal.1", "right.portal.2", "right.portal.3",
    ];

    /// <summary>Reads the last arrow end as the host shows it and as a guest shows it after the wire.</summary>
    private static void CheckPublicEnd(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        var guest = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = guest.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        foreach (JsonElement view in new[] { world, received.ShouldNotBeNull().world })
        {
            EquipmentProjectionImpact end = FoundationEquipmentProjection.Read(revision: 1, world: view).Impacts
                    .ShouldHaveSingleItem();
            (end.Kind, end.Target).ShouldBe(expected: ("Portal", Nearest));
        }
    }

    /// <summary>Lets one arrow of a warrior destroy the nearest right portal at the end of a step of 200 ms.</summary>
    private static void Destroy(FoundationSession session)
    {
        Hurt(session: session, portalId: Nearest, health: 10);
        Shoot(session: session, x: 95_000);
        session.Step(elapsedMilliseconds: 200);
        Portal(session: session, id: Nearest).DestroyedAt.ShouldBe(
                expected: CampOrderTests.Root(session: session).ElapsedMilliseconds);
    }

    private static PortalHit Hit(string portal, string source, decimal damage)
    {
        return new PortalHit(portalId: portal, sourceId: source, sourceKind: DamageSourceKind.Survivor,
                damage: damage, at: 0);
    }

    private static CampaignWave Wave(string portal, long trigger)
    {
        return new CampaignWave
        {
            Id = "wave.regular.2." + portal,
            Kind = WaveKind.Regular,
            SourceId = portal,
            Trigger = trigger,
            TriggeredAt = 0,
            ReadyAt = 0,
            StartedAt = null,
            Released = 0,
            Inputs = new WaveInputs
            {
                Stage = 0,
                Count = 1,
                WindowMs = 1000,
                Weights = [100, 0, 0, 0, 0, 0, 0],
                Quality = "Q0",
            },
        };
    }

    private static CampBundle With(CampBundle bundle, ImmutableArray<PortalHit> hits)
    {
        return new CampBundle(camp: bundle.Camp, population: bundle.Population, inventory: bundle.Inventory,
                world: bundle.World, combat: hits.Aggregate(seed: bundle.Combat, func: (combat, hit) =>
                        combat.WithPortalHit(hit: hit)));
    }

    private static CampaignFrame Settled(RunPublication root, ImmutableArray<PortalHit> hits)
    {
        return RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 0,
                candidate: With(bundle: RunCampPolicy.Of(root: root), hits: hits)));
    }

    /// <summary>Writes the portals, their territory rows and the barriers as one text.</summary>
    private static string State(RunPublication root)
    {
        return State(campaign: root.Campaign, candidate: RunCampPolicy.Of(root: root));
    }

    private static string State(RunCampaign campaign, CampBundle candidate)
    {
        return string.Join(separator: '\n', values: campaign.Portals.Select(selector: portal => portal.ToString())
                .Concat(second: candidate.Camp.Territory.Portals.Select(selector: portal => portal.ToString()))
                .Concat(second: candidate.World.SurvivorBarriers.Select(selector: barrier => barrier.ToString())));
    }

    private static CampaignPortal Portal(FoundationSession session, string id)
    {
        return CampOrderTests.Root(session: session).Campaign.Portals.Single(predicate: portal =>
                CampOrderTests.Same(left: portal.Id, right: id));
    }

    private static string[] Closed(FoundationSession session)
    {
        return [.. CampOrderTests.Root(session: session).Camp.Territory.Portals.Where(predicate: portal =>
                portal.Active).Select(selector: portal => portal.Id)];
    }

    private static decimal At(FoundationSession session, string id)
    {
        return CampSafetyTests.Position(session: session, id: id)
                + CampOrderTests.Root(session: session).World.Origin.X;
    }

    private static void Put(FoundationSession session, string id, decimal x, int? facing = null)
    {
        decimal origin = CampOrderTests.Root(session: session).World.Origin.X;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: id, x: x - origin);
            JsonObject row = CampSafetyTests.Survivor(root: root, id: id);
            row["Facing"] = facing ?? row["Facing"].ShouldNotBeNull().GetValue<int>();
        });
    }

    /// <summary>Lets a warrior shoot one arrow at the middle of the nearest right portal, 1.6 u high.</summary>
    private static void Shoot(FoundationSession session, decimal x, string id = Warrior, long sequence = 1)
    {
        Put(session: session, id: id, x: x);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id);
        RunWorld world = CampOrderTests.Root(session: session).World;
        session.AttackUncontrolled(survivorId: id, sequence: sequence, aim: new CombatAim(x: 100_000,
                y: world.Origin.Y + world.GroundContactSubunits + 1600)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>Lets a survivor without a player walk one way for one step.</summary>
    private static void Walk(FoundationSession session, string id, int direction, long milliseconds)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonArray intents = CampSafetyTests.People(root: root, name: "Intents");
            _ = intents.RemoveAll(match: row => CampOrderTests.Same(left: row.ShouldNotBeNull()["SurvivorId"]
                    .ShouldNotBeNull().GetValue<string>(), right: id));
            intents.Add(item: new JsonObject { ["SurvivorId"] = id, ["Direction"] = direction });
        });
        session.Step(elapsedMilliseconds: milliseconds);
    }
}
