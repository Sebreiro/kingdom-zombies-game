using System;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves what happens when two players hit one zombie at the same moment.</summary>
[Trait("Tier", "1")]
public sealed class FightTwoPlayersTests
{
    /// <summary>
    /// Two heavy blows that land in one step hit in the order of the survivors, whoever pressed first. The first one
    /// throws the zombie. The second one hurts it on the ground, and neither pushes it nor throws it again.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HeavyBlows_InOneStep_ThrowTheBodyOnce(bool guestFirst)
    {
        (FoundationSession session, ItemActionController guest, _) = Pair(x: -5200, facing: -1, host: "IT-06",
                other: "IT-06");
        ItemActionController host = SurvivorsMeleeTests.Control();
        foreach (ItemActionController player in guestFirst ? new[] { guest, host } : [host, guest])
        {
            Press(session: session, player: player, heavy: true);
        }

        session.Step(elapsedMilliseconds: 399);
        decimal stood = Body(session: session).PositionSubunitsExact;
        Body(session: session).Hits.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1);
        RunSurvivor body = Body(session: session);
        (body.Health, body.Hits, body.DownAt, body.ActsAt, body.DownSide).ShouldBe(
                expected: (100 - 48 - 48, 2, 400, 1800, -1));
        body.PositionSubunitsExact.ShouldBe(expected: stood + 2000);
        BodyHit hit = body.LastHit.ShouldNotBeNull();
        (hit.At, hit.Side, hit.Effect, hit.Push, hit.Heavy).ShouldBe(expected: (400, -1, HitEffect.Down, 2000, true));
        session.Step(elapsedMilliseconds: 1000);
        (Body(session: session).DownAt, Body(session: session).ActsAt).ShouldBe(expected: (400, 1800));
    }

    /// <summary>
    /// The later blow sees what the earlier one did: the zombie flies out of its reach, so it hits nothing and wears
    /// nothing.
    /// </summary>
    [Fact]
    public void HeavyBlows_InOneStep_LaterOneMissesAThrownBody()
    {
        (FoundationSession session, ItemActionController guest, string id) = Pair(x: -8000, facing: 1, host: "IT-06",
                other: "IT-06");
        Press(session: session, player: guest, heavy: true);
        Press(session: session, player: SurvivorsMeleeTests.Control(), heavy: true);
        session.Step(elapsedMilliseconds: 400);
        (Body(session: session).Health, Body(session: session).Hits).ShouldBe(expected: (52, 1));
        decimal full = session.Definitions.Items["IT-06"].MaximumCondition.GetValueOrDefault();
        (Held(session: session, id: SurvivorsMeleeTests.Owner), Held(session: session, id: id)).ShouldBe(
                expected: (full - 1, full));
    }

    /// <summary>
    /// A bat staggers the zombie and a knife does not. When both hit at one moment, everybody still sees the stagger,
    /// in both orders, and the number of hits rises by two.
    /// </summary>
    [Theory]
    [InlineData("IT-06", "IT-03")]
    [InlineData("IT-03", "IT-06")]
    public void Hits_InOneStep_ShowTheStrongerEffect(string first, string second)
    {
        (FoundationSession session, ItemActionController guest, _) = Pair(x: -7700, facing: 1, host: first,
                other: second);
        Press(session: session, player: SurvivorsMeleeTests.Control(), heavy: false);
        Press(session: session, player: guest, heavy: false);
        session.Step(elapsedMilliseconds: 16);
        EquipmentProjectionHit hit = FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull();
        (hit.Kind, hit.Effect, hit.Side, hit.Push, hit.Number).ShouldBe(expected: ("swing", "stagger", -1, 8, 2));
        Body(session: session).Health.ShouldBe(expected: 100 - 32 - 10);
    }

    /// <summary>A weaker hit of a later step takes the place of the stagger, as before.</summary>
    [Fact]
    public void Hits_InTwoSteps_ShowTheLastOne()
    {
        (FoundationSession session, ItemActionController guest, _) = Pair(x: -7700, facing: 1, host: "IT-06",
                other: "IT-03");
        Press(session: session, player: SurvivorsMeleeTests.Control(), heavy: false);
        session.Step(elapsedMilliseconds: 16);
        Press(session: session, player: guest, heavy: false);
        session.Step(elapsedMilliseconds: 16);
        EquipmentProjectionHit hit = FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull();
        (hit.At, hit.Kind, hit.Effect, hit.Push, hit.Number).ShouldBe(expected: (16, "thrust", "none", 0, 2));
    }

    private const string Enemy = "enemy";

    /// <summary>
    /// Gives a run with a zombie 500 subunits to the right of the host player, and a guest player at this place. Both
    /// hold a weapon in the right hand.
    /// </summary>
    private static (FoundationSession session, ItemActionController guest, string id) Pair(long x, int facing,
            string host, string other)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string id = session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        StringComparer.Ordinal.Compare(x: SurvivorsMeleeTests.Owner, y: id).ShouldBeLessThan(expected: 0);
        FightDriver.Change(session: session, id: id, edit: row => row with
        {
            PositionSubunitsExact = x,
            Facing = facing,
        });
        _ = SurvivorsMeleeTests.Equip(session: session, id: host, slot: "right-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: other, slot: "right-hand", owner: id);
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        return (session, guest, id);
    }

    private static void Press(FoundationSession session, ItemActionController player, bool heavy)
    {
        session.Attack(controller: player, sequence: 1, hand: CombatHand.Right, heavy: heavy).Status.ShouldBe(
                expected: CombatStatus.Accepted);
    }

    private static decimal? Held(FoundationSession session, string id)
    {
        return session.Inventory.Equipped(survivorId: id, slot: "right-hand")?.Condition;
    }

    private static RunSurvivor Body(FoundationSession session)
    {
        return session.Population.Survivors.Single(predicate: row => StringComparer.Ordinal.Equals(x: row.Id,
                y: Enemy));
    }
}
