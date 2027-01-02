using System;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a blow does to the stance of the body that it hits: the push and where it ends, the stagger, the fall,
/// and the record of the hit.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightImpactTests
{
    /// <summary>
    /// A weapon with more force than the weight 2 of its target pushes it 0.4 u and delays it 0.15 s for each point.
    /// Fists, a knife, a hammer and a machete do neither. The record of the hit names the weapon and the side, and the
    /// contact of the hostile in the world goes with it.
    /// </summary>
    [Theory]
    [InlineData(null, 0, 0)]
    [InlineData("IT-03", 0, 0)]
    [InlineData("IT-25", 0, 0)]
    [InlineData("IT-05", 0, 0)]
    [InlineData("IT-04", 400, 150)]
    [InlineData("IT-26", 400, 150)]
    [InlineData("IT-06", 800, 300)]
    public void Blow_ForceAboveWeight_PushesAndStaggers(string? weapon, int push, int stagger)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 1000);
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        if (weapon is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand");
        }

        Attack(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor hit = Body(session: session, id: Enemy);
        hit.Health.ShouldBeLessThan(expected: 100);
        hit.PositionSubunitsExact.ShouldBe(expected: -7500 + push);
        hit.StaggerUntil.ShouldBe(expected: stagger == 0 ? null : 1000 + stagger);
        (hit.DownAt, hit.ActsAt).ShouldBe(expected: (null, null));
        hit.LastHit.ShouldBe(expected: new BodyHit(at: 1000, by: weapon ?? RunImpact.Fists, side: -1,
                effect: stagger == 0 ? HitEffect.None : HitEffect.Stagger, push: push));
        CampOrderTests.Root(session: session).World.Hostiles.Single().Contact.ShouldBe(
                expected: CampOrderTests.Root(session: session).World.ActorContact(survivor: hit));
        SurvivorsMeleeTests.Survivor(session: session).LastHit.ShouldBeNull();
    }

    /// <summary>
    /// The weight of the kind counts: the same bat throws a runner down, pushes a shambler and an armored zombie and
    /// does not move a brute and a bloater.
    /// </summary>
    [Theory]
    [InlineData("runner", 1200, HitEffect.Down)]
    [InlineData("shambler", 800, HitEffect.Stagger)]
    [InlineData("armored", 400, HitEffect.Stagger)]
    [InlineData("bloater", 0, HitEffect.None)]
    [InlineData("brute", 0, HitEffect.None)]
    public void Blow_OnEveryKind_FollowsItsWeight(string kind, int push, object effect)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        BodyHit hit = Body(session: session, id: zombie).LastHit.ShouldNotBeNull();
        (hit.Effect, hit.Push, hit.By, hit.Side).ShouldBe(expected: ((HitEffect)effect, push, "IT-06", -1));
        SpitAndAcidTests.Standing(session: session, id: zombie).ShouldBe(expected: 20_500 + push);
    }

    /// <summary>
    /// The fists of a brute throw a person down in the step in which the blow lands, and the player on the published
    /// snapshot stands where the push put the person. The fists of an armored zombie do nothing, because its force is
    /// only the weight.
    /// </summary>
    [Theory]
    [InlineData("brute", 700, 1200, HitEffect.Down)]
    [InlineData("armored", 500, 0, HitEffect.None)]
    public void ZombieFists_HaveTheForceOfTheKind(string kind, int windUp, int push, object effect)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        _ = SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: windUp);
        RunSurvivor person = Body(session: session, id: Person);
        person.Health.ShouldBeLessThan(expected: 100);
        person.PositionSubunitsExact.ShouldBe(expected: SpitAndAcidTests.Local(at: 20_000) - push);
        person.LastHit.ShouldBe(expected: new BodyHit(at: 16 + windUp, by: RunImpact.Fists, side: 1,
                effect: (HitEffect)effect, push: push));
        person.ActsAt.ShouldBe(expected: push == 0 ? null : 1416 + windUp);
        person.DownAt.ShouldBe(expected: push == 0 ? null : 16 + windUp);
        Actor(session: session).ShouldBe(expected: person.PositionSubunits);
    }

    /// <summary>
    /// The weapon factor of a kind acts on the force of a held weapon: a club of force 3 has 4.05 in the hands of a
    /// brute and 2.7 in those of a runner.
    /// </summary>
    [Theory]
    [InlineData("brute", 820)]
    [InlineData("runner", 280)]
    [InlineData("shambler", 400)]
    public void ZombieWeapon_HasTheFactorOfTheKind(string kind, int push)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: zombie);
        session.AttackUncontrolled(survivorId: zombie, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor person = Body(session: session, id: Person);
        person.LastHit.ShouldNotBeNull().Push.ShouldBe(expected: push);
        person.StaggerUntil.ShouldBe(expected: push * 150m / 400);
        Actor(session: session).ShouldBe(expected: person.PositionSubunits);
    }

    /// <summary>
    /// Two bats in one attack push twice, but both hit first: the first push does not carry the target out of reach of
    /// the second hand. The record holds one hit with the whole way, and the stagger is that of one blow.
    /// </summary>
    [Fact]
    public void Blow_OfBothHands_AddsThePushes()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -6500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Hits.Length.ShouldBe(expected: 2);
        RunSurvivor hit = Body(session: session, id: Enemy);
        hit.PositionSubunitsExact.ShouldBe(expected: -4900);
        hit.StaggerUntil.ShouldBe(expected: 300);
        hit.LastHit.ShouldBe(expected: new BodyHit(at: 0, by: "IT-06", side: -1, effect: HitEffect.Stagger,
                push: 1600));
    }

    /// <summary>A push ends at the end of the map, and the record says how far it really went.</summary>
    [Fact]
    public void Push_AtTheEndOfTheMap_Stops()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: RunWorld.TravelLimitSubunits - 100);
        FightDriver.Change(session: session, id: Person, edit: row => row with
        {
            PositionSubunitsExact = RunWorld.TravelLimitSubunits - 600,
        });
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Hits.ShouldHaveSingleItem();
        RunSurvivor hit = Body(session: session, id: Enemy);
        hit.PositionSubunitsExact.ShouldBe(expected: RunWorld.TravelLimitSubunits);
        hit.LastHit.ShouldNotBeNull().Push.ShouldBe(expected: 100);
        hit.StaggerUntil.ShouldBe(expected: 300);
    }

    /// <summary>A living portal stops the push of a person at its face. A zombie goes through it.</summary>
    [Fact]
    public void Push_AtALivingPortal_StopsPeopleOnly()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 98_700);
        string brute = SpitAndAcidTests.Add(session: session, archetype: "brute", at: 98_200);
        FightDriver.Change(session: session, id: brute, edit: row => row with { Facing = 1 });
        session.AttackUncontrolled(survivorId: brute, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        SpitAndAcidTests.Standing(session: session, id: Person).ShouldBe(expected: 99_000);
        Body(session: session, id: Person).LastHit.ShouldNotBeNull().Push.ShouldBe(expected: 300);

        FoundationSession other = SpitAndAcidTests.Field(person: 98_200);
        string runner = SpitAndAcidTests.Add(session: other, archetype: "runner", at: 98_700);
        _ = SurvivorsMeleeTests.Equip(session: other, id: "IT-06", slot: "right-hand");
        Attack(session: other).Status.ShouldBe(expected: CombatStatus.Accepted);
        SpitAndAcidTests.Standing(session: other, id: runner).ShouldBe(expected: 99_900);
    }

    /// <summary>A completed wall stops the push of a zombie at its face.</summary>
    [Fact]
    public void Push_AtACompletedWall_StopsAZombie()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        decimal face = SpitAndAcidTests.Face(session: session);
        string runner = SpitAndAcidTests.Add(session: session, archetype: "runner", at: face + 200);
        SpitAndAcidTests.Place(session: session, id: Person, at: face + 700);
        FightDriver.Change(session: session, id: Person, edit: row => row with { Facing = -1 });
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        SpitAndAcidTests.Standing(session: session, id: runner).ShouldBe(expected: face);
        BodyHit hit = Body(session: session, id: runner).LastHit.ShouldNotBeNull();
        (hit.Side, hit.Push, hit.Effect).ShouldBe(expected: (1, 200, HitEffect.Down));
    }

    /// <summary>A body on the very place of the attacker is pushed the way that the attacker looks.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Push_FromTheSamePlace_FollowsTheLook(int facing)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -8000);
        FightDriver.Change(session: session, id: Person, edit: row => row with { Facing = facing });
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Hits.ShouldHaveSingleItem();
        Body(session: session, id: Enemy).PositionSubunitsExact.ShouldBe(expected: -8000 + (facing * 800));
        Body(session: session, id: Enemy).LastHit.ShouldNotBeNull().Side.ShouldBe(expected: -facing);
    }

    /// <summary>A new stagger never ends before the one that the body already has.</summary>
    [Theory]
    [InlineData(1000, 1000)]
    [InlineData(100, 300)]
    public void Stagger_KeepsTheLaterEnd(int first, int end)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        FightDriver.Stagger(session: session, id: Enemy, milliseconds: first);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Hits.ShouldHaveSingleItem();
        Body(session: session, id: Enemy).StaggerUntil.ShouldBe(expected: end);
    }

    /// <summary>
    /// With less than 10 stamina even fists throw a person or a hostile down, without a push. With 10 they do not.
    /// </summary>
    [Theory]
    [InlineData(9.9, true)]
    [InlineData(10, false)]
    public void Blow_OnASpentBody_ThrowsItDown(double stamina, bool down)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        FightDriver.Change(session: session, id: Person, edit: row => row with { Stamina = (decimal)stamina });

        session.AttackUncontrolled(survivorId: Enemy, sequence: 1).Hits.ShouldHaveSingleItem();
        RunSurvivor person = Body(session: session, id: Person);
        (person.ActsAt, person.PositionSubunitsExact).ShouldBe(expected: (down ? 1400 : null, -8000m));
        person.LastHit.ShouldNotBeNull().Effect.ShouldBe(expected: down ? HitEffect.Down : HitEffect.None);
        FightDriver.Calm(session: session);
        FightDriver.Change(session: session, id: Enemy, edit: row => row with { Stamina = (decimal)stamina });
        Attack(session: session).Hits.ShouldHaveSingleItem();
        Body(session: session, id: Enemy).ActsAt.ShouldBe(expected: down ? 1400 : null);
    }

    /// <summary>
    /// A body that lies, gets up or stands since less than 1.5 s takes the damage and the record of a blow, but no
    /// push, stagger or second fall. After that a blow acts again.
    /// </summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(1399, false)]
    [InlineData(1400, false)]
    [InlineData(2899, false)]
    [InlineData(2900, true)]
    public void Blow_OnAFallenBody_WaitsForItToStandSteady(int after, bool acts)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        FightDriver.Throw(session: session, id: Enemy);
        session.Step(elapsedMilliseconds: after);
        Attack(session: session).Hits.ShouldHaveSingleItem();
        RunSurvivor hit = Body(session: session, id: Enemy);
        hit.Health.ShouldBe(expected: 68);
        hit.PositionSubunitsExact.ShouldBe(expected: acts ? -6700 : -7500);
        hit.StaggerUntil.ShouldBe(expected: acts ? after + 300 : null);
        (hit.DownAt, hit.ActsAt).ShouldBe(expected: (0, 1400));
        hit.LastHit.ShouldNotBeNull().Effect.ShouldBe(expected: acts ? HitEffect.Stagger : HitEffect.None);
    }

    /// <summary>A blow that kills writes the record, but the dead body is neither pushed nor thrown down.</summary>
    [Fact]
    public void Blow_ThatKills_OnlyWritesTheRecord()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500, health: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Attack(session: session).Hits.ShouldHaveSingleItem().Lethal.ShouldBeTrue();
        RunSurvivor hit = Body(session: session, id: Enemy);
        (hit.PositionSubunitsExact, hit.StaggerUntil, hit.ActsAt).ShouldBe(expected: (-7500m, null, null));
        hit.LastHit.ShouldBe(expected: new BodyHit(at: 0, by: "IT-06", side: -1, effect: HitEffect.None, push: 0));
    }

    /// <summary>An arrow writes the record of its hit and moves nobody, also a body without breath.</summary>
    [Fact]
    public void Arrow_OnlyWritesTheRecord()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -5000);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand");
        BowShots.Loose(session: session, aim: new CombatAim(x: 0, y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        FightDriver.Change(session: session, id: Enemy, edit: row => row with { Stamina = 1 });
        session.Step(elapsedMilliseconds: 200);
        RunSurvivor hit = Body(session: session, id: Enemy);
        hit.Health.ShouldBeLessThan(expected: 100);
        CheckRecordOnly(hit: hit, by: RunImpact.Arrow, side: -1, x: -5000);
        hit.LastHit.ShouldNotBeNull().At.ShouldBe(expected: CampOrderTests.Root(session: session).Combat.Impacts
                .Single().At);
    }

    /// <summary>The spit of a spitter writes the record of its hit and moves nobody.</summary>
    [Fact]
    public void Spit_OnlyWritesTheRecord()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        _ = SpitAndAcidTests.Add(session: session, archetype: "spitter", at: 30_000);
        session.Step(elapsedMilliseconds: 0);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 1250);
        RunSurvivor hit = Body(session: session, id: Person);
        hit.Health.ShouldBe(expected: 88);
        CheckRecordOnly(hit: hit, by: RunImpact.Spit, side: 1, x: SpitAndAcidTests.Local(at: 20_000));
    }

    /// <summary>
    /// The last hit is only for the picture, so the file of a run with it is the file of the same run without it. The
    /// stagger and the fall hold the body, so the file has them, and the loaded run too.
    /// </summary>
    [Fact]
    public void Save_StatesOfAFight_OnlyWhatHoldsTheBodyIsInTheFile()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        FightDriver.Change(session: session, id: Enemy, edit: row => row with { Facing = 1 });
        string before = WithoutRevision(saved: session.CaptureRunSnapshot());
        var hit = new BodyHit(at: 0, by: RunImpact.Kick, side: 1, effect: HitEffect.Down, push: 5);
        FightDriver.Change(session: session, id: Enemy, edit: row => row with
        {
            LastHit = hit,
            Hits = 1,
            PushedSubunits = 5,
            LandedAt = 0,
        });
        WithoutRevision(saved: session.CaptureRunSnapshot()).ShouldBe(expected: before);
        FightDriver.Stagger(session: session, id: Enemy, milliseconds: 500);
        FightDriver.Throw(session: session, id: Enemy);
        byte[] saved = session.CaptureRunSnapshot();
        StringComparer.Ordinal.Equals(x: WithoutRevision(saved: saved), y: before).ShouldBeFalse();
        FoundationSession loaded = SurvivorsMeleeTests.Start();
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        RunSurvivor body = Body(session: loaded, id: Enemy);
        (body.LastHit, body.Hits, body.PushedSubunits, body.LandedAt).ShouldBe(expected: (null, 0, 0, null));
        (body.StaggerUntil, body.DownAt, body.DownSide, body.ActsAt).ShouldBe(expected: (500, 0, 1, 1400));
        loaded.CaptureRunSnapshot().ShouldBe(expected: saved);
    }

    /// <summary>Gives the text of a saved run without the number of its revision.</summary>
    internal static string WithoutRevision(byte[] saved)
    {
        JsonObject root = JsonNode.Parse(json: Encoding.UTF8.GetString(bytes: saved)).ShouldNotBeNull().AsObject();
        root.Remove(propertyName: "Revision").ShouldBeTrue();
        return root.ToJsonString();
    }

    private const string Person = SpitAndAcidTests.Person;
    private const string Enemy = "enemy";

    private static CombatOutcome Attack(FoundationSession session)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1);
    }

    private static RunSurvivor Body(FoundationSession session, string id)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    /// <summary>Gets where the published snapshot shows the body of the host.</summary>
    private static long Actor(FoundationSession session)
    {
        return session.Snapshot.Participants.Single().Actor.PositionSubunits;
    }

    private static void CheckRecordOnly(RunSurvivor hit, string by, int side, decimal x)
    {
        BodyHit record = hit.LastHit.ShouldNotBeNull();
        (record.By, record.Side, record.Effect, record.Push).ShouldBe(expected: (by, side, HitEffect.None, 0));
        (hit.PositionSubunitsExact, hit.StaggerUntil, hit.DownAt, hit.ActsAt).ShouldBe(expected: (x, null, null,
                null));
    }
}
