using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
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
        Put(session: session, id: "hostile-a", x: 99_300);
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
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand",
                owner: "survivor-03");
        session.AttackUncontrolled(survivorId: "survivor-03", sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        session.Inventory.Find(itemId: club.Id).ShouldNotBeNull().Condition.ShouldBe(expected: club.Condition);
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

    /// <summary>
    /// E009: a walk, a sprint and a running jump end exactly on the near face, from the camp side and from the far
    /// side, on both sides of the camp.
    /// </summary>
    [Theory]
    [InlineData(1, "walk")]
    [InlineData(1, "sprint")]
    [InlineData(1, "jump")]
    [InlineData(-1, "walk")]
    [InlineData(-1, "sprint")]
    [InlineData(-1, "jump")]
    public void Phase08_E009_FacesStopBothSides(int side, string way)
    {
        FoundationSession session = CampSafetyTests.Camp();
        foreach ((int face, int direction) in new[] { (99_000 * side, side), (101_000 * side, -side) })
        {
            int start = face - (direction * (way is "jump" ? 1000 : 4000));
            Put(session: session, id: CampSafetyTests.Owner, x: start);
            Hold(session: session, direction: direction, sprint: way is not "walk", jump: way is "jump");
            bool high = false;
            for (int step = 0; step < 40; step++)
            {
                session.Step(elapsedMilliseconds: 50);
                decimal x = At(session: session, id: CampSafetyTests.Owner);
                (direction * (face - x)).ShouldBeGreaterThanOrEqualTo(expected: 0);
                high |= x == face && SurvivorsMeleeTests.Survivor(session: session).HeightSubunits > 0;
            }

            At(session: session, id: CampSafetyTests.Owner).ShouldBe(expected: face);
            high.ShouldBe(expected: way is "jump");
        }
    }

    /// <summary>
    /// E010: exactly on a face only the way back is free, and of two portals ahead the first one stops.
    /// </summary>
    [Theory]
    [InlineData(99_000, 1)]
    [InlineData(101_000, -1)]
    [InlineData(-99_000, -1)]
    [InlineData(-101_000, 1)]
    public void Phase08_E010_OnTheFaceOnlyAwayWorks(int face, int toward)
    {
        FoundationSession session = CampSafetyTests.Camp();
        Put(session: session, id: CampSafetyTests.Owner, x: face);
        Hold(session: session, direction: toward);
        session.Step(elapsedMilliseconds: 1000);
        At(session: session, id: CampSafetyTests.Owner).ShouldBe(expected: face);
        Hold(session: session, direction: -toward);
        session.Step(elapsedMilliseconds: 1000);
        At(session: session, id: CampSafetyTests.Owner).ShouldBe(expected: face - (toward * 3000));
        RunPublication root = CampOrderTests.Root(session: session);
        int side = Math.Sign(value: face);
        Moved(root: root, from: 0, direction: side, milliseconds: 600_000).ShouldBe(expected: 99_000 * side);
        Moved(root: root, from: 318_000 * side, direction: -side, milliseconds: 600_000).ShouldBe(
                expected: 281_000 * side);
        Moved(root: root, from: 275_000 * side, direction: -side, milliseconds: 600_000).ShouldBe(
                expected: 191_000 * side);
    }

    /// <summary>
    /// E011: six real destructions leave no barrier, and a player walks to both ends of the world. They come so soon
    /// after each other that the first zombies of the answer still stand behind their portals, and later no zombie has
    /// a record, so none ever stands in the way. A run that starts
    /// without portals has the same open way; there each portal has health 0 and the destruction time 0.
    /// </summary>
    [Fact]
    public void Phase08_E011_NoPortalNoBarrier()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampRecruitTests.Grow(session: session, count: 1, role: session.Definitions.InitialRole);
        foreach ((int index, string id) in _all.Index())
        {
            Fell(session: session, portalId: id, id: "survivor-0" + (index + 2));
            session.Step(elapsedMilliseconds: 16);
        }

        CampOrderTests.Seed(session: session, edit: root =>
                CampaignRootTests.Rows(root: root, name: "Zombies").Clear());

        FoundationSession fixture = CampSafetyTests.Camp(destroyedPortals: _all);
        CampOrderTests.Root(session: fixture).Campaign.Portals.ShouldAllBe(elementPredicate: portal =>
                portal.Health == 0 && portal.DestroyedAt == 0);
        foreach (FoundationSession open in new[] { session, fixture })
        {
            Closed(session: open).ShouldBeEmpty();
            CampOrderTests.Root(session: open).World.SurvivorBarriers.ShouldBeEmpty();
            Put(session: open, id: CampSafetyTests.Owner, x: 0);
            Hold(session: open, direction: 1);
            open.Step(elapsedMilliseconds: 110_000);
            At(session: open, id: CampSafetyTests.Owner).ShouldBe(expected: 320_000);
            Hold(session: open, direction: -1);
            open.Step(elapsedMilliseconds: 220_000);
            At(session: open, id: CampSafetyTests.Owner).ShouldBe(expected: -320_000);
        }
    }

    /// <summary>
    /// E012: one real destruction opens one way. The five other portals still stop a survivor from both sides, also
    /// after a restore, after a dawn and after more hits on the destroyed one. A blow at the end of the walk may push
    /// the player back from the face.
    /// </summary>
    [Fact]
    public void Phase08_E012_OnlyTheDestroyedPortalOpens()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CheckWays(root: CampOrderTests.Root(session: session), open: null);
        Fell(session: session, portalId: Nearest);
        string fallen = State(root: CampOrderTests.Root(session: session));
        CheckWays(root: CampOrderTests.Root(session: session), open: Nearest);
        CampOrderTests.RoundTrip(session: session);
        CheckWays(root: CampOrderTests.Root(session: session), open: Nearest);
        CampSafetyTests.StepTo(session: session, elapsed: 900_000);
        CampOrderTests.Root(session: session).Camp.Clock.Day.ShouldBe(expected: 2);
        CheckWays(root: CampOrderTests.Root(session: session), open: Nearest);
        Strike(session: session, portalId: Nearest, id: "survivor-03");
        CheckWays(root: CampOrderTests.Root(session: session), open: Nearest);
        State(root: CampOrderTests.Root(session: session)).ShouldBe(expected: fallen);
        Put(session: session, id: CampSafetyTests.Owner, x: 95_000);
        Hold(session: session, direction: 1);
        session.Step(elapsedMilliseconds: 40_000);
        decimal pushed = SurvivorsMeleeTests.Survivor(session: session, id: CampSafetyTests.Owner).LastHit?.Push ?? 0;
        (At(session: session, id: CampSafetyTests.Owner) + pushed).ShouldBe(expected: 189_000);
    }

    /// <summary>
    /// E013: one step of 900,000 ms, which is long enough to pass the portal many times, and 9,000 steps of 100 ms end
    /// exactly on the same face.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 99_000)]
    [InlineData(0, -1, -99_000)]
    [InlineData(150_000, -1, 101_000)]
    [InlineData(-150_000, 1, -101_000)]
    public void Phase08_E013_LongStepEndsOnTheFace(int from, int direction, int face)
    {
        RunPublication root = CampOrderTests.Root(session: CampSafetyTests.Camp());
        Moved(root: root, from: from, direction: direction, milliseconds: 900_000).ShouldBe(expected: face);
        Moved(root: root, from: from, direction: direction, milliseconds: 900_000, step: 100).ShouldBe(
                expected: face);
    }

    /// <summary>
    /// A portal that an arrow destroys 100 ms before the dawn stays open with the same time after the dawn, after a
    /// restore into another run and after one more arrow.
    /// </summary>
    [Fact]
    public void DestroyedPortal_AcrossDawnAndRestore_StaysOpen()
    {
        FoundationSession session = CampaignRootTests.Authored();
        session.Step(elapsedMilliseconds: 899_700);
        Destroy(session: session);
        string fallen = State(root: CampOrderTests.Root(session: session));
        Portal(session: session, id: Nearest).DestroyedAt.ShouldBe(expected: 899_900);
        CampSafetyTests.StepTo(session: session, elapsed: 900_000);
        CampOrderTests.Root(session: session).Camp.Clock.Day.ShouldBe(expected: 2);
        State(root: CampOrderTests.Root(session: session)).ShouldBe(expected: fallen);
        FoundationSession restored = CampaignRootTests.Authored();
        restored.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        State(root: CampOrderTests.Root(session: restored)).ShouldBe(expected: fallen);
        Shoot(session: restored, x: 95_000, id: "survivor-03");
        restored.Step(elapsedMilliseconds: 200);
        State(root: CampOrderTests.Root(session: restored)).ShouldBe(expected: fallen);
        CheckWays(root: CampOrderTests.Root(session: restored), open: Nearest);
    }

    /// <summary>
    /// The wall and the tower behind the first portal of a side need its destruction and their cleared trees. Either
    /// one alone leaves both locked, in both orders. Clearing adds no item and leaves the plants.
    /// </summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(1, false)]
    [InlineData(-1, true)]
    [InlineData(-1, false)]
    public void PairedSites_NeedPortalAndTrees(int side, bool portalFirst)
    {
        string name = side > 0 ? "right" : "left";
        FoundationSession session = CampaignRootTests.Authored();
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        session.Step(elapsedMilliseconds: 0);
        Pair(session: session, side: side).ShouldBe(expected: (CampActionStatus.TreesBlock,
                CampActionStatus.TreesBlock));
        if (portalFirst)
        {
            Fell(session: session, portalId: name + ".portal.1");
            Pair(session: session, side: side).ShouldBe(expected: (CampActionStatus.TreesBlock,
                    CampActionStatus.TreesBlock));
            Clear(session: session, id: name + ".clearing.2", x: 125_000 * side);
        }
        else
        {
            Clear(session: session, id: name + ".clearing.2", x: 125_000 * side);
            Pair(session: session, side: side).ShouldBe(expected: (CampActionStatus.PortalBlocks,
                    CampActionStatus.PortalBlocks));
            Fell(session: session, portalId: name + ".portal.1");
        }

        Pair(session: session, side: side).ShouldBe(expected: (CampActionStatus.Accepted,
                CampActionStatus.Accepted));
        CampClearingTests.BuildStatus(session: session, site: name + ".wall.4", contactX: 245_000 * side)
                .ShouldBe(expected: CampActionStatus.TreesBlock);
    }

    /// <summary>
    /// A gatherer beyond a living portal has no way to the plants and stays. When the portal falls the route is open
    /// and the gatherer walks through.
    /// </summary>
    [Fact]
    public void NpcRoute_AfterDestruction_Passes()
    {
        FoundationSession session = CampSafetyTests.Camp();
        session.Step(elapsedMilliseconds: 0);
        CampGatherTests.Gatherer(session: session, survivorId: Warrior, x: 110_000);
        session.Step(elapsedMilliseconds: 5000);
        At(session: session, id: Warrior).ShouldBe(expected: 110_000);
        RunCampTerritory.Passable(world: CampOrderTests.Root(session: session).World, fromX: 90_000, toX: 110_000)
                .ShouldBeFalse();
        Fell(session: session, portalId: Nearest, id: "survivor-03");
        RunCampTerritory.Passable(world: CampOrderTests.Root(session: session).World, fromX: 90_000, toX: 110_000)
                .ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: CampActivityKind.Gathering);
        session.Step(elapsedMilliseconds: 5000);
        At(session: session, id: Warrior).ShouldBe(expected: 95_000);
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

    /// <summary>Lets a survivor without a player strike once at the camp side face of a portal.</summary>
    private static void Strike(FoundationSession session, string portalId, string id)
    {
        long x = CampOrderTests.Root(session: session).Camp.Territory.Portals.Single(predicate: portal =>
                CampOrderTests.Same(left: portal.Id, right: portalId)).X;
        int side = Math.Sign(value: x);
        Put(session: session, id: id, x: x - (side * 1000), facing: side);
        session.AttackUncontrolled(survivorId: id, sequence: CampOrderTests.Root(session: session).Snapshot.Revision
                + 1).Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>Brings a portal to 5 health and lets a real blow destroy it now.</summary>
    private static void Fell(FoundationSession session, string portalId, string id = Warrior)
    {
        Hurt(session: session, portalId: portalId, health: 5);
        Strike(session: session, portalId: portalId, id: id);
        Portal(session: session, id: portalId).DestroyedAt.ShouldBe(
                expected: CampOrderTests.Root(session: session).ElapsedMilliseconds);
    }

    /// <summary>Walks over every portal from both sides and checks where the walk ends.</summary>
    private static void CheckWays(RunPublication root, string? open)
    {
        foreach (TerritoryPortal portal in root.Camp.Territory.Portals)
        {
            bool free = CampOrderTests.Same(left: portal.Id, right: open);
            foreach (int direction in new[] { 1, -1 })
            {
                Moved(root: root, from: portal.X - (2000 * direction), direction: direction, milliseconds: 1000)
                        .ShouldBe(expected: portal.X + ((free ? 1000 : -1000) * direction), customMessage: portal.Id);
            }
        }
    }

    /// <summary>Walks a survivor over the world of a root and gets its last world place.</summary>
    private static decimal Moved(RunPublication root, decimal from, int direction, long milliseconds,
            long? step = null)
    {
        var walker = new RunSurvivor(id: "walker", positionSubunits: 0, facing: 1, health: 100, stamina: 100,
                role: "unassigned")
        {
            PositionSubunitsExact = from - root.World.Origin.X,
        };
        long length = step ?? milliseconds;
        for (long at = 0; at < milliseconds; at += length)
        {
            walker = RunLocomotion.Advance(survivor: walker, definitions: root.Definitions,
                    inventory: root.Inventory, world: root.World,
                    intent: new FoundationHeldIntent(sequence: 1, direction: direction), generation: 0, previous: at,
                    current: at + length);
        }

        return walker.PositionSubunitsExact + root.World.Origin.X;
    }

    private static void Hold(FoundationSession session, int direction, bool sprint = false, bool jump = false)
    {
        session.TryAcceptMotion(controller: CampSafetyTests.Control(),
                sequence: CampOrderTests.Root(session: session).Snapshot.Revision + 1, input: new LocomotionInput(
                        left: direction < 0, right: direction > 0, sprint: sprint, jump: jump)).accepted.ShouldBeTrue();
    }

    /// <summary>Reads what a player beside the third wall and the third tower of a side can build.</summary>
    private static (CampActionStatus wall, CampActionStatus tower) Pair(FoundationSession session, int side)
    {
        string name = side > 0 ? "right" : "left";
        return (CampClearingTests.BuildStatus(session: session, site: name + ".wall.3", contactX: 155_000 * side),
                CampClearingTests.BuildStatus(session: session, site: name + ".tower.3", contactX: 151_000 * side));
    }

    /// <summary>Completes the paid clearing by real work; the items and the plants stay as they were.</summary>
    private static void Clear(FoundationSession session, string id, long x)
    {
        CampClearingTests.SeedOrder(session: session, id: id, paid: 25, workTotal: 45, workDone: 0, tier: 2);
        string goods = Goods(session: session);
        CampClearingTests.Finish(session: session, clearings: [(id, x)]);
        CampClearingTests.Clearing(session: session, id: id).Cleared.ShouldBeTrue();
        Goods(session: session).ShouldBe(expected: goods);
    }

    /// <summary>Writes how many of each item the run has, and the public plants.</summary>
    private static string Goods(FoundationSession session)
    {
        return string.Join(separator: ';', values: session.Inventory.Items.GroupBy(keySelector: item =>
                item.DefinitionId, comparer: StringComparer.Ordinal).OrderBy(keySelector: group => group.Key,
                        comparer: StringComparer.Ordinal).Select(selector: group => FormattableString.Invariant(
                                formattable: $"{group.Key}={group.Sum(selector: item => item.Quantity)}")))
                + session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Plants").GetRawText();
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
