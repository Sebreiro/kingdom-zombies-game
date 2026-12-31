using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves launch, first contact and ammo ownership in the host authority.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsBowTests
{
    /// <summary>A friendly arrow passes the allies and camp defense and stops at the first overlapping enemy.</summary>
    [Fact]
    public void Phase06_E087_ArrowPassesAlliesAndStopsAtTheFirstOverlappingEnemy()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: World(defenses: [Wall(x: -6500)]));
        SurvivorsMeleeTests.Enemy(session: session, id: "first", x: -5000);
        SurvivorsMeleeTests.Enemy(session: session, id: "adjacent", x: -4900);
        _ = ArmBow(session: session);
        Loose(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 200);
        ProjectileImpact impact = Combat(session: session).Impacts.Single();
        (impact.Kind, impact.TargetId, impact.Damage, impact.At)
                .ShouldBe(expected: (ProjectileKind.Survivor, "first", 22m, BowShots.FullDraw + 110m));
        Combat(session: session).Arrows.ShouldBeEmpty();
        SurvivorsMeleeTests.Survivor(session: session, id: "first").Health.ShouldBe(expected: 78);
        SurvivorsMeleeTests.Survivor(session: session, id: "adjacent").Health.ShouldBe(expected: 100);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").Health.ShouldBe(expected: 100);
        Defense(session: session).Health.ShouldBe(expected: 100);
    }

    /// <summary>The ready-hand count, sufficient stamina and the exact cooldown gate the real release.</summary>
    [Fact]
    public void Phase06_E088_QuietEmptyAndExactBowBoundariesUseTheOppositeHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        InventoryItem reserve = CarryReserve(session: session);
        var firstAim = new CombatAim(x: 500, y: 25);
        var nextAim = new CombatAim(x: 500, y: 40);
        CheckReadback(session: session, aim: firstAim, bow: bow, ready: 0);
        CheckReadback(session: session, aim: nextAim, bow: bow, ready: 0);
        Fire(session: session, aim: nextAim).Status.ShouldBe(expected: CombatStatus.EmptyAmmo);
        InventoryItem ammo = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand",
                quantity: 2);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 100, stamina: 5.999m).ShouldBeTrue();
        Fire(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.InsufficientStamina);
        session.Inventory.Find(itemId: ammo.Id).ShouldBeSameAs(expected: ammo);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 100, stamina: 6).ShouldBeTrue();
        Fire(session: session, sequence: 3).ArrowId.ShouldBe(expected: 1);
        SurvivorsMeleeTests.Survivor(session: session).Stamina.ShouldBe(expected: 0);
        CheckReadback(session: session, aim: nextAim, bow: bow, ready: 1);
        session.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 159);
        session.Step(elapsedMilliseconds: 1199);
        Fire(session: session, sequence: 4).Status.ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 1);
        Fire(session: session, sequence: 4).Status.ShouldBe(expected: CombatStatus.Cooldown);
        Fire(session: session, sequence: 5).ArrowId.ShouldBe(expected: 2);
        CheckReadback(session: session, aim: nextAim, bow: bow, ready: 0);
        session.Inventory.Find(itemId: ammo.Id).ShouldBeNull();
        session.Inventory.Find(itemId: reserve.Id).ShouldBeSameAs(expected: reserve);
        CheckBrokenAndIncompatible();
    }

    /// <summary>Competing releases publish one shot and one version of the real ammo and durability.</summary>
    [Fact]
    public async Task Phase06_E089_ConcurrentBowRequestsCommitOneRelease()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        (InventoryItem bow, InventoryItem ammo) = ArmBow(session: session, count: 2);
        long revision = session.Snapshot.Revision;
        Task<CombatOutcome> first = Task.Run(function: () => Fire(session: session),
                cancellationToken: TestContext.Current.CancellationToken);
        Task<CombatOutcome> second = Task.Run(function: () => Fire(session: session),
                cancellationToken: TestContext.Current.CancellationToken);
        CombatOutcome[] results = await Task.WhenAll(tasks: [first, second]);
        results.Count(predicate: result => result.Replayed).ShouldBe(expected: 1);
        results.Count(predicate: result => result.ArrowId == 1).ShouldBe(expected: 1);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        session.Inventory.Find(itemId: ammo.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
        session.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 159);
        Combat(session: session).Arrows.Single().Id.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A steep shot is still in empty air at the end of its lifetime, expires exactly then and leaves fired
    /// ammunition spent.
    /// </summary>
    [Fact]
    public void Phase06_E090_AnExpiredArrowNeverCreatesLootOrRefillsTheHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        (InventoryItem bow, InventoryItem ammo) = ArmBow(session: session);
        Loose(session: session, aim: new CombatAim(x: -1000, y: Level + 24000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 3999);
        ProjectileArrow arrow = Combat(session: session).Arrows.Single();
        (decimal x, decimal y) last = arrow.At(now: arrow.ExpiresAt);
        (Math.Round(d: last.x, decimals: 9), Math.Round(d: last.y, decimals: 9)).ShouldBe(
                expected: (-8000m + 7 * 4000, 1600m + 24 * 4000 - 0.0056m * 4000 * 4000));
        (arrow.ExpiresAt - arrow.LaunchedAt).ShouldBe(expected: 4000);
        session.Step(elapsedMilliseconds: 1);
        Combat(session: session).Arrows.ShouldBeEmpty();
        Combat(session: session).Impacts.ShouldBeEmpty();
        session.Inventory.Find(itemId: ammo.Id).ShouldBeNull();
        session.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 159);
        session.Inventory.Items.Any(predicate: item => item.Location is Ground).ShouldBeFalse();
        CheckLifetimeEndpoint();
    }

    /// <summary>Launch and impacts are irrevocable when the shooter dies before the arrow arrives.</summary>
    [Fact]
    public void Phase06_E091_APreviouslyFiredArrowSurvivesShooterDeath()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        (InventoryItem bow, InventoryItem ammo) = ArmBow(session: session);
        SurvivorsMeleeTests.Enemy(session: session, id: "target", x: -2500);
        session.TryAddHostile(id: "killer", position: -8500, facing: 1, health: 100).ShouldBeTrue();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "left-hand", owner: "killer");
        Loose(session: session).ArrowId.ShouldBe(expected: 1);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 5, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        Fire(session: session).Status.ShouldBe(expected: CombatStatus.AccessLost);
        session.Step(elapsedMilliseconds: 300);
        ProjectileImpact impact = Combat(session: session).Impacts.Single();
        (impact.ArrowId, impact.TargetId, impact.Damage).ShouldBe(expected: (1L, "target", 22m));
        session.Step(elapsedMilliseconds: 300);
        SurvivorsMeleeTests.Survivor(session: session, id: "target").Health.ShouldBe(expected: 78);
        session.Inventory.Find(itemId: ammo.Id).ShouldBeNull();
        session.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 159);
    }

    /// <summary>Hostile arrows strike a live defense first and can pass it only after it breaks.</summary>
    [Fact]
    public void Phase06_E092_HostileDefenseTerrainAndSurvivorContactsHaveStableOrder()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: World(defenses: [Wall(x: -5600, health: 30)]));
        StartEnemyBow(session: session, arrows: 3);
        EnemyFire(session: session, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 1200);
        ProjectileImpact first = Combat(session: session).Impacts.Single();
        (first.Kind, first.Damage, first.At).ShouldBe(expected: (ProjectileKind.Defense, 22m, WallContact));
        Defense(session: session).Health.ShouldBe(expected: 8);
        EnemyFire(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 1200);
        Defense(session: session).Living.ShouldBeFalse();
        Combat(session: session).Impacts.Single().Damage.ShouldBe(expected: 8);
        EnemyFire(session: session, sequence: 3).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 300);
        Combat(session: session).Impacts.Single().TargetId.ShouldBe(expected: SurvivorsMeleeTests.Owner);
        SurvivorsMeleeTests.Survivor(session: session).Health.ShouldBe(expected: 78);
        CheckTerrainTie();
        CheckActorTie();
    }

    /// <summary>Invalid aim leaves inventory unchanged and fractional aim yields equivalent swept contact.</summary>
    [Fact]
    public void Phase06_E093_AimBoundsAndFractionalSweepStayPrecise()
    {
        FoundationSession whole = SurvivorsMeleeTests.Start();
        FoundationSession split = SurvivorsMeleeTests.Start();
        _ = ArmBow(session: whole);
        _ = ArmBow(session: split);
        SurvivorsMeleeTests.Enemy(session: whole, id: "target", x: -3000.125m);
        SurvivorsMeleeTests.Enemy(session: split, id: "target", x: -3000.125m);
        FoundationSnapshot before = whole.Snapshot;
        long sequence = 0;
        double[] invalid = [double.NaN, double.PositiveInfinity, -1_000_000_000.25, -8000];
        foreach (double x in invalid)
        {
            Fire(session: whole, sequence: ++sequence, aim: new CombatAim(x: x, y: Level)).Status
                    .ShouldBe(expected: CombatStatus.InvalidAim);
        }

        whole.Snapshot.ShouldBeSameAs(expected: before);
        var aim = new CombatAim(x: -1000.25, y: 0.125);
        Loose(session: whole, sequence: ++sequence, aim: aim).Status.ShouldBe(expected: CombatStatus.Accepted);
        Loose(session: split, aim: aim).Status.ShouldBe(expected: CombatStatus.Accepted);
        Combat(session: whole).Arrows.Single().Aim.ShouldBeSameAs(expected: aim);
        whole.Step(elapsedMilliseconds: 200);
        split.Step(elapsedMilliseconds: 100);
        Combat(session: split).Impacts.ShouldBeEmpty();
        split.Step(elapsedMilliseconds: 100);
        ProjectileImpact wholeHit = Combat(session: whole).Impacts.Single();
        ProjectileImpact splitHit = Combat(session: split).Impacts.Single();
        wholeHit.TargetId.ShouldBe(expected: splitHit.TargetId);
        wholeHit.Damage.ShouldBe(expected: splitHit.Damage);
        Math.Abs(value: wholeHit.At - splitHit.At).ShouldBeLessThan(expected: 0.000001m);
    }

    /// <summary>
    /// A character arrow leaves from the release point: the feet contact of the shooter raised by 1 600 subunits,
    /// with the jump height added. A shot aimed at that height leaves level.
    /// </summary>
    [Fact]
    public void Release_CharacterArrow_StartsAtTheReleaseHeightAboveTheFeet()
    {
        RunProjectiles.ReleaseHeightSubunits.ShouldBe(expected: 1600);
        FoundationSession session = SurvivorsMeleeTests.Start(world: World());
        _ = ArmBow(session: session, count: 2);
        Loose(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow level = Combat(session: session).Arrows.Single();
        level.Position.ShouldBe(expected: (-8000m, 1600m));
        level.Velocity.ShouldBe(expected: (25m, 0m));
        ItemActionController controller = SurvivorsMeleeTests.Control();
        session.Step(elapsedMilliseconds: 1200);
        session.TryAcceptMotion(controller: controller, sequence: 1, input: new LocomotionInput(jump: true))
                .accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 400);
        RunSurvivor jumper = SurvivorsMeleeTests.Survivor(session: session);
        jumper.HeightSubunits.ShouldBe(expected: 1500);
        Fire(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow raised = Combat(session: session).Arrows.Single(predicate: arrow => arrow.Id == 2);
        raised.Position.ShouldBe(expected: (-8000m, 3100m));
        raised.Position.ShouldBe(expected: RunProjectiles.Release(world: World(), shooter: jumper));
    }

    /// <summary>
    /// The arrow hit box of a character is its body: 2 000 subunits tall from the feet and 250 either side. An arrow
    /// that arrives at the release height hits a standing target, an arrow that enters just under the top hits, and an
    /// arrow that passes above the top misses and falls to the ground behind it.
    /// </summary>
    [Theory]
    [InlineData(1600, true)]
    [InlineData(1990, true)]
    [InlineData(2010, false)]
    public void HitBox_StandingTarget_IsTheBodyHeight(double height, bool hits)
    {
        (RunTrajectoryContact.HeightSubunits, RunTrajectoryContact.HalfWidthSubunits).ShouldBe(expected: (2000, 250));
        FoundationSession session = SurvivorsMeleeTests.Start(world: World());
        SurvivorsMeleeTests.Enemy(session: session, id: "target", x: -5000);
        _ = ArmBow(session: session);
        Loose(session: session, aim: BowShots.Raised(session: session, x: -5250, y: (decimal)height)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow arrow = Combat(session: session).Arrows.Single();
        arrow.At(now: arrow.LaunchedAt + 2750 / arrow.Velocity.x).y.ShouldBe(expected: (decimal)height,
                tolerance: 0.000001m);
        session.Step(elapsedMilliseconds: 2000);
        ProjectileImpact impact = Combat(session: session).Impacts.Single();
        (impact.Kind, impact.TargetId).ShouldBe(expected: hits ? (ProjectileKind.Survivor, "target")
                : (ProjectileKind.Terrain, RunProjectiles.GroundId));
        SurvivorsMeleeTests.Survivor(session: session, id: "target").Health.ShouldBe(expected: hits ? 78 : 100);
    }

    /// <summary>
    /// A low crossing during a jump and at landing is independent of tick boundaries. Both arrows leave from the
    /// release height and aim at the ground point of the jumper. The close archer shoots steeply, so that arrow
    /// passes under the feet early in the jump and ends in the ground. The arrow of the far archer comes in low: the
    /// falling feet meet it 46.853 subunits above the ground, 6.296633 ms before the landing at 1 800 ms.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void JumpAndLanding_SplitHostSteps_FollowSameTrajectory(bool landsOnArrow)
    {
        FoundationSession whole = JumpWithArrow(landsOnArrow: landsOnArrow);
        FoundationSession split = JumpWithArrow(landsOnArrow: landsOnArrow);
        long finish = landsOnArrow ? 850 : long.MaxValue - 1000;
        long middle = landsOnArrow ? 400 : 100;
        whole.Step(elapsedMilliseconds: finish);
        split.Step(elapsedMilliseconds: middle);
        Combat(session: split).Impacts.ShouldBeEmpty();
        split.Step(elapsedMilliseconds: finish - middle);
        Combat(session: whole).Arrows.ShouldBeEmpty();
        Combat(session: split).Arrows.ShouldBeEmpty();
        Combat(session: whole).Impacts.ShouldBe(expected: Combat(session: split).Impacts);
        SurvivorsMeleeTests.Survivor(session: split).Health.ShouldBe(expected: landsOnArrow ? 78 : 100);
        SurvivorsMeleeTests.Survivor(session: whole).Health.ShouldBe(expected:
                SurvivorsMeleeTests.Survivor(session: split).Health);
        ProjectileImpact hit = Combat(session: whole).Impacts.Single();
        (hit.TargetId, hit.At).ShouldBe(expected: landsOnArrow ? (SurvivorsMeleeTests.Owner, LandingContact)
                : (RunProjectiles.GroundId, GroundContact));
    }

    /// <summary>
    /// A moving victim leaves the corpse at the same impact position in either step grouping. The victim dies in
    /// the air just before landing, so the corpse keeps the height of that moment, rounded to 47 subunits.
    /// </summary>
    [Fact]
    public void LethalFlight_SplitHostSteps_LeavesCorpseAtCommittedImpact()
    {
        FoundationSession whole = JumpWithArrow(landsOnArrow: true, lethal: true);
        FoundationSession split = JumpWithArrow(landsOnArrow: true, lethal: true);
        whole.Step(elapsedMilliseconds: 850);
        split.Step(elapsedMilliseconds: 400);
        split.Step(elapsedMilliseconds: 400);
        ProjectileImpact first = Combat(session: whole).Impacts.Single();
        Combat(session: split).Impacts.Single().ShouldBe(expected: first);
        split.Step(elapsedMilliseconds: 50);
        LootDeath corpse = SurvivorsDeathTests.Loot(session: whole).Deaths[SurvivorsMeleeTests.Owner];
        SurvivorsDeathTests.Loot(session: split).Deaths[SurvivorsMeleeTests.Owner].ShouldBe(expected: corpse);
        (corpse.Contact.X, corpse.Contact.Y, corpse.At).ShouldBe(expected: (-3214L, 47L, LandingContact));
    }

    /// <summary>Recovery and lethal damage occur at their actual positions on the run clock.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ArrowImpact_AlreadyRestingSurvivor_AppliesAtSubtick(bool lethal)
    {
        FoundationSession whole = RestingUnderArrow(health: lethal ? 21 : 99.95m);
        FoundationSession split = RestingUnderArrow(health: lethal ? 21 : 99.95m);
        whole.Step(elapsedMilliseconds: 1000);
        split.Step(elapsedMilliseconds: 101);
        ProjectileImpact impact = Combat(session: whole).Impacts.Single();
        impact.ShouldBe(expected: Combat(session: split).Impacts.Single());
        impact.At.ShouldBe(expected: 6200);
        DamageHit hit = impact.Hit.ShouldNotBeNull();
        hit.HealthBefore.ShouldBe(expected: lethal ? 21.2m : 100m);
        hit.Lethal.ShouldBe(expected: lethal);
        split.Step(elapsedMilliseconds: 899);
        SurvivorsMeleeTests.Survivor(session: whole).Health.ShouldBe(expected: lethal ? 0 : 79.8m);
        SurvivorsMeleeTests.Survivor(session: split).Health.ShouldBe(expected: lethal ? 0 : 79.8m);
        Combat(session: whole).Arrows.ShouldBeEmpty();
        Combat(session: split).Arrows.ShouldBeEmpty();
        SurvivorsDeathTests.Loot(session: whole).Deaths.Count.ShouldBe(expected: lethal ? 1 : 0);
        SurvivorsDeathTests.Loot(session: split).Deaths.Count.ShouldBe(expected: lethal ? 1 : 0);
    }

    /// <summary>
    /// A guest sends the wildest aims that a changed client can send. Each one is refused as invalid or gives an arrow
    /// that flies and ends. The run goes on for everybody, and it saves and loads with the arrow in the air.
    /// </summary>
    [Theory]
    [InlineData("-8000.0000000001", "1000000000", "Accepted")]
    [InlineData("-7999.9999999999", "1000000000", "Accepted")]
    [InlineData("-8000.0000000001", "-1000000000", "Accepted")]
    [InlineData("-8000.0000000001", "1600.0000000001", "Accepted")]
    [InlineData("-8000", "1000000000", "Accepted")]
    [InlineData("-8000", "-1000000000", "Accepted")]
    [InlineData("-8000", "1600.0000000001", "Accepted")]
    [InlineData("1000000000", "1600.0000000001", "Accepted")]
    [InlineData("-1000000000", "1000000000", "Accepted")]
    [InlineData("-8000", "1600", "InvalidAim")]
    [InlineData("1000000000.1", "1600", "InvalidAim")]
    [InlineData("0", "-1e300", "InvalidAim")]
    [InlineData("1e999", "1600", "InvalidAim")]
    [InlineData("\"NaN\"", "1600", "InvalidAction")]
    [InlineData("0", "\"-Infinity\"", "InvalidAction")]
    public void Attack_WildAimOfAGuest_NeverStopsTheRun(string x, string y, string status)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string shooter = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: shooter, x: -8000));
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: shooter);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: shooter);
        session.Step(elapsedMilliseconds: 16);
        using var request = JsonDocument.Parse(json: "{\"AimX\":" + x + ",\"AimY\":" + y + "}");
        session.DispatchRunAction(identity: ("combat", "guest", "guest-player"),
                key: (shooter, guest.Generation, 1), kind: "attack", request: request.RootElement).status
                .ShouldBe(expected: status);
        Combat(session: session).Arrows.Length.ShouldBe(expected: status is "Accepted" ? 1 : 0);
        session.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        long now = 16;
        foreach (long step in new long[] { 1, 15, 16, 1000, 20_000 })
        {
            session.Step(elapsedMilliseconds: step);
            now += step;
            session.Snapshot.Participants[0].Actor.ElapsedMilliseconds.ShouldBe(expected: now);
        }

        Combat(session: session).Arrows.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A save with a projectile that hardly moves or hardly falls, or that is as fast as a save allows, loads and goes
    /// on until the projectile ends.
    /// </summary>
    [Fact]
    public void Restore_WildProjectile_NeverStopsTheRun()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "near", x: -5000);
        _ = ArmBow(session: session);
        Loose(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        byte[] flying = session.CaptureRunSnapshot();
        decimal[] speeds = [0, 1e-28m, -1e-28m, 1e-15m, 25, -1_000_000_000, 1_000_000_000];
        foreach (decimal across in speeds)
        {
            foreach (decimal up in speeds.Where(predicate: up => up != 0 || across != 0))
            {
                foreach (decimal gravity in new[] { 0, 1e-28m, 0.0112m, 1 })
                {
                    session.TryRestoreRunSnapshot(data: flying, error: out string? error).ShouldBeTrue(
                            customMessage: error);
                    CampOrderTests.Seed(session: session, edit: root =>
                    {
                        JsonObject arrow = root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull()[0]
                                .ShouldNotBeNull().AsObject();
                        arrow["Velocity"] = new JsonObject { ["X"] = across, ["Y"] = up };
                        arrow["Gravity"] = gravity;
                    });
                    session.Step(elapsedMilliseconds: 16);
                    session.Step(elapsedMilliseconds: 60_000);
                    Combat(session: session).Arrows.ShouldBeEmpty();
                }
            }
        }
    }

    /// <summary>The aim height of a level shot from flat ground: the release height above the feet.</summary>
    private const double Level = SurvivorsMeleeTests.LevelAim;

    /// <summary>
    /// The time when an arrow shot at the release height of a point 8 u away has covered the first 3.35 u: 3 350
    /// divided by 25·cos θ, where the arc of θ is level with the point again, sin 2θ = 0.0112·8000/25².
    /// </summary>
    private const decimal WallContact = 134.347381m;

    /// <summary>
    /// The time when the falling feet of a jump begun at 1 000 ms meet an arrow that left 19.925 u away at that
    /// moment from the release height along the arc to the landing point. With τ = t − 1000 and the launch speed u
    /// upward, solve 7.5·τ − 0.009375·τ² = 1600 + u·τ − 0.0056·τ².
    /// </summary>
    private const decimal LandingContact = 1793.703367m;

    /// <summary>The time when an arrow shot at 1 000 ms from 1.6 u down to a point 2.5 u away lands.</summary>
    private const decimal GroundContact = 1117.099428m;

    private static FoundationSession RestingUnderArrow(decimal health)
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: World());
        StartEnemyBow(session: session, arrows: 1, position: 21050);
        session.Step(elapsedMilliseconds: 5000);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new CombatAim(x: -7750, y: 1936)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        (decimal across, decimal up) = Combat(session: session).Arrows.Single().Velocity;
        (Math.Round(d: across, decimals: 9), Math.Round(d: up, decimals: 9)).ShouldBe(expected: (-24m, 7m));
        session.Step(elapsedMilliseconds: 1100);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: health, stamina: 100).ShouldBeTrue();
        SurvivorsMeleeTests.Survivor(session: session).RestStartedAt.ShouldBe(expected: 0);
        return session;
    }

    private static FoundationSession JumpWithArrow(bool landsOnArrow, bool lethal = false)
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: World());
        ItemActionController controller = SurvivorsMeleeTests.Control();
        session.TryAcceptMotion(controller: controller, sequence: 1, input: new LocomotionInput(right: true))
                .accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        session.TryAcceptMotion(controller: controller, sequence: 2, input: new LocomotionInput(right: lethal,
                jump: true))
                .accepted.ShouldBeTrue();
        if (lethal)
        {
            session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 1, stamina: 100).ShouldBeTrue();
        }

        StartEnemyBow(session: session, arrows: 1, position: lethal ? 16725 : landsOnArrow ? 14925 : -7500);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new CombatAim(
                x: lethal ? -3200 : -5000, y: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
        return session;
    }

    private static void CheckLifetimeEndpoint()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "endpoint", x: -8000 + 4000 * 200m / 17 + 249.999999m);
        _ = ArmBow(session: session);
        Loose(session: session, aim: new CombatAim(x: 0, y: Level + 15000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 4000);
        ProjectileImpact impact = Combat(session: session).Impacts.Single();
        (impact.At, impact.TargetId).ShouldBe(expected: (BowShots.FullDraw + 4000m, "endpoint"));
    }

    private static void CheckBrokenAndIncompatible()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand",
                condition: 0);
        InventoryItem weapon = session.Inventory.Items.First(predicate: item => item.DefinitionId is "IT-04");
        ItemPath path = session.Inventory.PathTo(itemId: weapon.Id).ShouldNotBeNull();
        var left = new Equipment(survivorId: SurvivorsMeleeTests.Owner, slot: "left-hand");
        session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Move(inventory: inventory,
                expected: path, destination: left)).ShouldBeFalse();
        InventoryItem ammo = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand");
        Fire(session: session).Status.ShouldBe(expected: CombatStatus.BrokenWeapon);
        session.Inventory.Find(itemId: ammo.Id).ShouldBeSameAs(expected: ammo);
        session.Inventory.Find(itemId: bow.Id).ShouldBeSameAs(expected: bow);
    }

    private static void CheckTerrainTie()
    {
        var terrain = new WorldBlocker(id: "terrain", minimum: new WorldPoint(x: -5350, y: 0),
                maximum: new WorldPoint(x: -5350, y: 2000));
        FoundationSession session = SurvivorsMeleeTests.Start(world: World(defenses: [Wall(x: -5600)],
                blockers: [terrain]));
        StartEnemyBow(session: session, arrows: 1);
        EnemyFire(session: session, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 300);
        Combat(session: session).Impacts.Single().Kind.ShouldBe(expected: ProjectileKind.Terrain);
        Defense(session: session).Health.ShouldBe(expected: 100);
        SurvivorsMeleeTests.Survivor(session: session).Health.ShouldBe(expected: 100);
    }

    private static void CheckActorTie()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "zebra", x: -5000);
        SurvivorsMeleeTests.Enemy(session: session, id: "alpha", x: -5000);
        _ = ArmBow(session: session);
        Loose(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 200);
        Combat(session: session).Impacts.Single().TargetId.ShouldBe(expected: "alpha");
        SurvivorsMeleeTests.Survivor(session: session, id: "zebra").Health.ShouldBe(expected: 100);
    }

    private static CombatOutcome Fire(FoundationSession session, long sequence = 1, CombatAim? aim = null)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                aim: aim ?? new CombatAim(x: 10000, y: Level));
    }

    private static CombatOutcome Loose(FoundationSession session, long sequence = 1, CombatAim? aim = null)
    {
        return BowShots.Loose(session: session, sequence: sequence, aim: aim ?? new CombatAim(x: 10000, y: Level));
    }

    private static (InventoryItem bow, InventoryItem ammo) ArmBow(FoundationSession session, int count = 1)
    {
        return (SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand"),
                SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", quantity: count));
    }

    private static InventoryItem CarryReserve(FoundationSession session)
    {
        InventoryItem arrows = session.Inventory.Items.First(predicate: item => item.DefinitionId is "IT-02");
        InventoryItem shirt = session.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner,
                slot: "torso-clothing").ShouldNotBeNull();
        ItemPath path = session.Inventory.PathTo(itemId: arrows.Id).ShouldNotBeNull();
        ContainerCell storage = RunItemTransfer.Container(definition:
                session.Definitions.Items[arrows.DefinitionId], containerId: shirt.Id, x: 0, y: 0, rotated: true);
        session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Move(inventory: inventory,
                expected: path, destination: storage)).ShouldBeTrue();
        return session.Inventory.Find(itemId: arrows.Id).ShouldNotBeNull();
    }

    private static void CheckReadback(FoundationSession session, CombatAim aim, InventoryItem bow, int ready)
    {
        CombatBowView view = session.ReadBow(controller: SurvivorsMeleeTests.Control(), aim: aim).ShouldNotBeNull();
        (view.BowId, view.ReadyArrows, view.Usable).ShouldBe(expected: (bow.Id, ready, true));
        view.Aim.ShouldBeSameAs(expected: aim);
    }

    private static void StartEnemyBow(FoundationSession session, int arrows, decimal position = -2000)
    {
        SurvivorsMeleeTests.Enemy(session: session, id: "archer", x: position);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: "archer");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: "archer",
                quantity: arrows);
    }

    private static CombatOutcome EnemyFire(FoundationSession session, long sequence)
    {
        return session.AttackUncontrolled(survivorId: "archer", sequence: sequence,
                aim: new CombatAim(x: -10000, y: Level));
    }

    private static CombatState Combat(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: current => current?.Combat).ShouldNotBeNull();
    }

    private static WorldDefense Defense(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: current => current?.World.Defenses.Single())
                .ShouldNotBeNull();
    }

    private static RunWorld World(WorldDefense[]? defenses = null, WorldBlocker[]? blockers = null)
    {
        return new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: defenses ?? [], blockers: blockers ?? [],
                hostiles: [], anchors: []);
    }

    private static WorldDefense Wall(long x, decimal health = 100)
    {
        return new WorldDefense(id: "wall", contact: new WorldPoint(x: x, y: 0),
                completed: true, living: true, isWall: true, health: health);
    }
}
