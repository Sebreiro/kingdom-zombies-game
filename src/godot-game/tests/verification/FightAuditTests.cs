using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the audit for test drivers tells what a fight did to a zombie: the way of all pushes with the number of
/// hits, and the target, the interval and the landing of its last blow, which no public row holds together.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightAuditTests
{
    /// <summary>
    /// The pushes of all hits add up with their direction. A hit without a push and a walk add nothing, so the place
    /// without the pushes is the way that the zombie walked.
    /// </summary>
    [Fact]
    public void Pushed_AddsEveryPushWithItsDirection()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 20_500);
        Number(zombie: Audit(session: session), name: "Pushed").ShouldBe(expected: 0);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Attack(session: session, sequence: 1, x: 21_000);
        Number(zombie: Audit(session: session), name: "Pushed").ShouldBe(expected: 400);
        Number(zombie: Audit(session: session), name: "X").ShouldBe(expected: 20_900);
        session.Step(elapsedMilliseconds: 1000);
        decimal before = Number(zombie: Audit(session: session), name: "X");
        Number(zombie: Audit(session: session), name: "Pushed").ShouldBe(expected: 400);
        FightDriver.Change(session: session, id: SpitAndAcidTests.Person, edit: row => row with
        {
            PositionSubunitsExact = SpitAndAcidTests.Local(at: before + 500),
        });
        Attack(session: session, sequence: 2, x: 19_000);
        Number(zombie: Audit(session: session), name: "Pushed").ShouldBe(expected: 0);
        Number(zombie: Audit(session: session), name: "X").ShouldBe(expected: before - 400);
        Number(zombie: Audit(session: session), name: "Hits").ShouldBe(expected: 2);
        Body(session: session, id: zombie).Hits.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A wall stops a push of 1,200 after 200, and only these 200 count. A second blow at the wall moves the body no
    /// more, so it counts as a hit and adds nothing.
    /// </summary>
    [Fact]
    public void Pushed_AtAWall_AddsOnlyTheWayMoved()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        decimal face = SpitAndAcidTests.Face(session: session);
        string runner = SpitAndAcidTests.Add(session: session, archetype: "runner", at: face + 200);
        SpitAndAcidTests.Place(session: session, id: SpitAndAcidTests.Person, at: face + 700);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        CheckStopped(session: session, id: runner, place: face, way: -200);
    }

    /// <summary>The end of the world stops a push of 800 after 100, and only these 100 count.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Pushed_AtTheEndOfTheWorld_AddsOnlyTheWayMoved(int side)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        decimal end = side * RunWorld.TravelLimitSubunits;
        string runner = SpitAndAcidTests.Add(session: session, archetype: "runner", at: 20_500);
        FightDriver.Change(session: session, id: runner, edit: row => row with
        {
            PositionSubunitsExact = end - (side * 100),
        });
        FightDriver.Change(session: session, id: SpitAndAcidTests.Person, edit: row => row with
        {
            PositionSubunitsExact = end - (side * 600),
        });
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        CheckStopped(session: session, id: runner, place: 8000 + end, way: side * 100);
    }

    /// <summary>
    /// The audit names the target of a blow and the end of its interval from its beginning, also after the landing.
    /// Before the first blow there is none. In the air the blow has a planned landing, and later a real one.
    /// </summary>
    [Fact]
    public void Strike_NamesTheTargetAndTheInterval()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 20_500);
        Audit(session: session).GetProperty(propertyName: "Strike").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        session.Step(elapsedMilliseconds: 16);
        foreach (int wait in new[] { 0, 450 })
        {
            session.Step(elapsedMilliseconds: wait);
            JsonElement strike = Audit(session: session).GetProperty(propertyName: "Strike");
            strike.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: SpitAndAcidTests.Person);
            strike.EnumerateObject().Select(selector: member => member.Name).ShouldBe(
                    expected: ["At", "TargetId", "ReadyAt", "LandsAt", "LandedAt"]);
            Number(zombie: strike, name: "At").ShouldBe(expected: 16);
            Number(zombie: strike, name: "ReadyAt").ShouldBe(expected: 1216);
            Landing(strike: strike).ShouldBe(expected: wait == 0 ? (466, null) : (null, 466));
        }
    }

    /// <summary>
    /// A hit that makes the zombie stagger cancels the blow in the air. The audit still names the blow, but with no
    /// landing, also after the time at which it would have landed.
    /// </summary>
    [Fact]
    public void Strike_CancelledInTheAir_HasNoLanding()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        _ = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 20_500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        session.Step(elapsedMilliseconds: 16);
        Landing(strike: Audit(session: session).GetProperty(propertyName: "Strike")).ShouldBe(expected: (466, null));
        Attack(session: session, sequence: 1, x: 21_000);
        foreach (int wait in new[] { 0, 460 })
        {
            session.Step(elapsedMilliseconds: wait);
            JsonElement strike = Audit(session: session).GetProperty(propertyName: "Strike");
            Number(zombie: strike, name: "At").ShouldBe(expected: 16);
            Landing(strike: strike).ShouldBe(expected: (null, null));
        }
    }

    /// <summary>
    /// A spitter strikes a person in its contact. Its next attack is a spit, and then there is no blow any more.
    /// </summary>
    [Fact]
    public void Strike_AfterAShot_IsGone()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        _ = SpitAndAcidTests.Add(session: session, archetype: "spitter", at: 20_500);
        session.Step(elapsedMilliseconds: 16);
        Audit(session: session).GetProperty(propertyName: "Strike").GetProperty(propertyName: "TargetId").GetString()
                .ShouldBe(expected: SpitAndAcidTests.Person);
        SpitAndAcidTests.Combat(session: session).LastArrowId.ShouldBe(expected: 0);
        FightDriver.Change(session: session, id: SpitAndAcidTests.Person, edit: row => row with
        {
            PositionSubunitsExact = SpitAndAcidTests.Local(at: 10_000),
        });
        for (int step = 0; step < 40 && SpitAndAcidTests.Combat(session: session).LastArrowId == 0; step++)
        {
            session.Step(elapsedMilliseconds: 100);
        }

        SpitAndAcidTests.Combat(session: session).LastArrowId.ShouldBe(expected: 1);
        Audit(session: session).GetProperty(propertyName: "Strike").ValueKind.ShouldBe(expected: JsonValueKind.Null);
    }

    /// <summary>
    /// Strikes a zombie twice against something that stops it. The first blow moves it the way that is left, and the
    /// second one moves it no more.
    /// </summary>
    private static void CheckStopped(FoundationSession session, string id, decimal place, decimal way)
    {
        foreach (int hits in new[] { 1, 2 })
        {
            Attack(session: session, sequence: hits, x: (long)place);
            JsonElement row = Audit(session: session);
            (Number(zombie: row, name: "X"), Number(zombie: row, name: "Pushed"), Number(zombie: row, name: "Hits"))
                    .ShouldBe(expected: (place, way, hits));
            FightDriver.Change(session: session, id: SpitAndAcidTests.Person, edit: body => body with
            {
                AttackAvailableAt = null,
                RightStrike = null,
            });
        }
    }

    /// <summary>Gets the planned and the real landing of a blow.</summary>
    private static (decimal? lands, decimal? landed) Landing(JsonElement strike)
    {
        return (Time(strike: strike, name: "LandsAt"), Time(strike: strike, name: "LandedAt"));
    }

    private static decimal? Time(JsonElement strike, string name)
    {
        JsonElement time = strike.GetProperty(propertyName: name);
        return time.ValueKind == JsonValueKind.Null ? null : time.GetDecimal();
    }

    private static void Attack(FoundationSession session, long sequence, long x)
    {
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: new CombatAim(
                x: x, y: 0)).Hits.ShouldHaveSingleItem();
    }

    private static RunSurvivor Body(FoundationSession session, string id)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    private static JsonElement Audit(FoundationSession session)
    {
        return session.ReadCampaignAudit().ShouldNotBeNull().GetProperty(propertyName: "Zombies").EnumerateArray()
                .Single();
    }

    private static decimal Number(JsonElement zombie, string name)
    {
        return zombie.GetProperty(propertyName: name).GetDecimal();
    }
}
