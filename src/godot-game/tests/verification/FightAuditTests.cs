using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the audit for test drivers tells what a fight did to a zombie: the way of all pushes, and the target
/// and the interval of its last blow, which no public row holds.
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
        Body(session: session, id: zombie).Hits.ShouldBe(expected: 2);
    }

    /// <summary>
    /// The audit names the target of a blow and the end of its interval from its beginning, also after the landing.
    /// Before the first blow and after a shot there is none.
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
                    expected: ["At", "TargetId", "ReadyAt"]);
            Number(zombie: strike, name: "At").ShouldBe(expected: 16);
            Number(zombie: strike, name: "ReadyAt").ShouldBe(expected: 1216);
        }

        FightDriver.Change(session: session, id: zombie, edit: row => row with { StruckId = null });
        Audit(session: session).GetProperty(propertyName: "Strike").ValueKind.ShouldBe(expected: JsonValueKind.Null);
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
