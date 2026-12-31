using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the attack of one hand of a player's survivor: what the hand does with what it holds, its own interval, the
/// attack of the whole body beside it, the request that names the hand and the hand that every client sees.
/// </summary>
[Trait("Tier", "1")]
public sealed class SurvivorsHandTests
{
    /// <summary>
    /// Each hand strikes alone with its own weapon: its damage, its stamina, its interval and its wear.
    /// </summary>
    [Fact]
    public void Hand_WithAWeapon_StrikesAlone()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        CombatOutcome right = Attack(session: session, hand: CombatHand.Right, sequence: 1);
        right.Status.ShouldBe(expected: CombatStatus.Accepted);
        right.Hits.Select(selector: hit => (hit.TargetId, hit.Raw)).ShouldBe(expected: [("enemy", 18m)]);
        RunSurvivor first = SurvivorsMeleeTests.Survivor(session: session);
        (first.Stamina, first.StrikeAt, first.AttackAvailableAt, first.Strikes, first.StrikeHand).ShouldBe(
                expected: (93, 0, 900, 1, CombatHand.Right));
        first.RightStrike.ShouldBe(expected: new HandStrike(at: 0, readyAt: 900, turn: 1, item: club.Id));
        first.LeftStrike.ShouldBeNull();
        session.Inventory.Find(itemId: club.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 149);
        session.Inventory.Find(itemId: knife.Id).ShouldBeSameAs(expected: knife);
        session.Step(elapsedMilliseconds: 100);
        decimal rested = SurvivorsMeleeTests.Survivor(session: session).Stamina;
        CombatOutcome left = Attack(session: session, hand: CombatHand.Left, sequence: 2);
        left.Hits.Select(selector: hit => (hit.TargetId, hit.Raw)).ShouldBe(expected: [("enemy", 10m)]);
        RunSurvivor second = SurvivorsMeleeTests.Survivor(session: session);
        (second.Stamina, second.StrikeAt, second.AttackAvailableAt, second.Strikes, second.StrikeHand).ShouldBe(
                expected: (rested - 4, 100, 600, 2, CombatHand.Left));
        second.LeftStrike.ShouldBe(expected: new HandStrike(at: 100, readyAt: 600, turn: 1, item: knife.Id));
        second.RightStrike.ShouldBe(expected: new HandStrike(at: 0, readyAt: 900, turn: 1, item: club.Id));
        session.Inventory.Find(itemId: knife.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 119);
        session.Inventory.Find(itemId: club.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 149);
        SurvivorsMeleeTests.Survivor(session: session, id: "enemy").Health.ShouldBe(expected: 72);
    }

    /// <summary>
    /// A free hand punches, whatever the other hand holds, and never borrows the weapon of the other hand. A hand with
    /// something that is no weapon is busy, and a hand with a broken weapon says so; both cost nothing.
    /// </summary>
    [Fact]
    public void Hand_FreeBusyOrBroken_AnswersForItself()
    {
        foreach (string other in new[] { "IT-07", "IT-03", "IT-02" })
        {
            FoundationSession session = SurvivorsMeleeTests.Start();
            SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
            InventoryItem held = SurvivorsMeleeTests.Equip(session: session, id: other, slot: "left-hand");
            CombatOutcome punch = Attack(session: session, hand: CombatHand.Right, sequence: 1);
            punch.Hits.Select(selector: hit => hit.Raw).ShouldBe(expected: [8m], customMessage: other);
            RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
            (survivor.Stamina, survivor.AttackAvailableAt, survivor.StrikeHand).ShouldBe(
                    expected: (97, 700, CombatHand.Right), customMessage: other);
            session.Inventory.Find(itemId: held.Id).ShouldBeSameAs(expected: held, customMessage: other);
        }

        FoundationSession fists = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: fists, id: "enemy", x: -7500);
        Attack(session: fists, hand: CombatHand.Left, sequence: 1).Hits.Single().Raw.ShouldBe(expected: 8);
        fists.Step(elapsedMilliseconds: 200);
        Attack(session: fists, hand: CombatHand.Right, sequence: 2).Hits.Single().Raw.ShouldBe(expected: 8);
        SurvivorsMeleeTests.Survivor(session: fists).LeftStrike.ShouldBe(expected: new HandStrike(at: 0,
                readyAt: 700, turn: 1, item: null));
        SurvivorsMeleeTests.Survivor(session: fists).RightStrike.ShouldBe(expected: new HandStrike(at: 200,
                readyAt: 900, turn: 1, item: null));
        FoundationSession busy = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: busy, id: "enemy", x: -7500);
        _ = SurvivorsMeleeTests.Equip(session: busy, id: "IT-02", slot: "left-hand", quantity: 3);
        _ = SurvivorsMeleeTests.Equip(session: busy, id: "IT-04", slot: "right-hand", condition: 0);
        FoundationSnapshot before = busy.Snapshot;
        Attack(session: busy, hand: CombatHand.Left, sequence: 1).Status.ShouldBe(expected: CombatStatus.HandsBusy);
        Attack(session: busy, hand: CombatHand.Right, sequence: 2).Status.ShouldBe(
                expected: CombatStatus.BrokenWeapon);
        busy.Snapshot.ShouldBeSameAs(expected: before);
        SurvivorsMeleeTests.Survivor(session: busy, id: "enemy").Health.ShouldBe(expected: 100);
        Attack(session: busy, hand: null, sequence: 3).Status.ShouldBe(expected: CombatStatus.HandsBusy);
    }

    /// <summary>
    /// Each hand waits for its own interval alone. The whole body waits for every hand, and after its attack both
    /// hands wait for the interval of the body.
    /// </summary>
    [Fact]
    public void Hand_Interval_BelongsToTheHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Status(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        Status(session: session, hand: CombatHand.Right, sequence: 2).ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 100);
        Status(session: session, hand: CombatHand.Left, sequence: 3).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 499);
        Status(session: session, hand: CombatHand.Left, sequence: 4).ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 1);
        Status(session: session, hand: CombatHand.Right, sequence: 5).ShouldBe(expected: CombatStatus.Cooldown);
        Status(session: session, hand: null, sequence: 6).ShouldBe(expected: CombatStatus.Cooldown,
                customMessage: "the left hand is ready at 600 and the body too, but the right hand is not");
        Status(session: session, hand: CombatHand.Left, sequence: 7).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 299);
        Status(session: session, hand: CombatHand.Right, sequence: 8).ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 1);
        Status(session: session, hand: CombatHand.Right, sequence: 9).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 900);
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        CombatOutcome body = Attack(session: session, hand: null, sequence: 10);
        body.Hits.Select(selector: hit => hit.Raw).ShouldBe(expected: [10m, 18m]);
        RunSurvivor whole = SurvivorsMeleeTests.Survivor(session: session);
        (whole.StrikeAt, whole.AttackAvailableAt, whole.StrikeHand, whole.LeftStrike, whole.RightStrike).ShouldBe(
                expected: (1800, 2700, null, null, null));
        session.Step(elapsedMilliseconds: 899);
        Status(session: session, hand: CombatHand.Left, sequence: 11).ShouldBe(expected: CombatStatus.Cooldown,
                customMessage: "the knife alone would be ready after 500");
        Status(session: session, hand: CombatHand.Right, sequence: 12).ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 1);
        Status(session: session, hand: CombatHand.Left, sequence: 13).ShouldBe(expected: CombatStatus.Accepted);
        Status(session: session, hand: CombatHand.Right, sequence: 14).ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// A weapon keeps the interval of its last strike when it changes the hand: the other hand cannot strike with it
    /// earlier, so one weapon that goes to and fro never beats its interval. The hand that struck keeps its own
    /// interval too, and a hand with another weapon is not held back. A bow that changes the hand waits the same way.
    /// </summary>
    [Fact]
    public void Weapon_MovedToTheOtherHand_KeepsItsInterval()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Status(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        Hands(session: session, left: club.Id, right: null);
        Status(session: session, hand: CombatHand.Left, sequence: 2).ShouldBe(expected: CombatStatus.Cooldown,
                customMessage: "the club struck at 0 and is ready at 900");
        Status(session: session, hand: CombatHand.Right, sequence: 3).ShouldBe(expected: CombatStatus.Cooldown,
                customMessage: "the right hand is empty now and keeps its own interval");
        Hands(session: session, left: null, right: club.Id);
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        Status(session: session, hand: CombatHand.Left, sequence: 4).ShouldBe(expected: CombatStatus.Accepted,
                customMessage: "the knife did not strike yet");
        session.Step(elapsedMilliseconds: 800);
        Status(session: session, hand: CombatHand.Right, sequence: 5).ShouldBe(expected: CombatStatus.Accepted);
        Hands(session: session, left: club.Id, right: knife.Id);
        Status(session: session, hand: CombatHand.Left, sequence: 6).ShouldBe(expected: CombatStatus.Cooldown,
                customMessage: "the left hand is ready since 600, but the club struck at 900");
        Status(session: session, hand: CombatHand.Right, sequence: 7).ShouldBe(expected: CombatStatus.Cooldown,
                customMessage: "the knife is ready since 600, but the right hand struck at 900");
        session.Step(elapsedMilliseconds: 899);
        Status(session: session, hand: CombatHand.Left, sequence: 8).ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 1);
        Status(session: session, hand: CombatHand.Left, sequence: 9).ShouldBe(expected: CombatStatus.Accepted);
        Status(session: session, hand: CombatHand.Right, sequence: 10).ShouldBe(expected: CombatStatus.Accepted);
        var aim = new CombatAim(x: 10000, y: SurvivorsMeleeTests.LevelAim);
        FoundationSession archer = SurvivorsMeleeTests.Start();
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: archer, id: "IT-07", slot: "left-hand");
        InventoryItem arrows = SurvivorsMeleeTests.Equip(session: archer, id: "IT-02", slot: "right-hand",
                quantity: 3);
        Draw(session: archer, sequence: 1, aim: aim);
        archer.Step(elapsedMilliseconds: BowShots.FullDraw);
        Status(session: archer, hand: CombatHand.Left, sequence: 2, aim: aim).ShouldBe(
                expected: CombatStatus.Accepted);
        Hands(session: archer, left: arrows.Id, right: bow.Id);
        Status(session: archer, hand: CombatHand.Right, sequence: 3, aim: aim).ShouldBe(
                expected: CombatStatus.Cooldown, customMessage: "the bow shot at 1600 and is ready at 2800");
        archer.Step(elapsedMilliseconds: 1200);
        Draw(session: archer, sequence: 4, aim: aim);
        archer.Step(elapsedMilliseconds: BowShots.FullDraw);
        Status(session: archer, hand: CombatHand.Right, sequence: 5, aim: aim).ShouldBe(
                expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// An attack without a hand is the attack of the whole body, as before: both weapons strike, the stamina is the
    /// sum, the interval is the longer one, and no hand is named. A survivor without a player attacks the same way.
    /// </summary>
    [Fact]
    public void Body_WithoutAHand_AttacksAsBefore()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        CombatOutcome strike = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1);
        strike.Hits.Select(selector: hit => hit.Raw).ShouldBe(expected: [10m, 18m]);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
        (survivor.Stamina, survivor.StrikeAt, survivor.AttackAvailableAt, survivor.Strikes).ShouldBe(
                expected: (89, 0, 900, 1));
        (survivor.StrikeHand, survivor.LeftStrike, survivor.RightStrike).ShouldBe(expected: (null, null, null));
        Seen(session: session).StrikeHand.ShouldBeNull();
        FoundationSession free = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: free, id: "enemy", x: -7500);
        free.AttackUncontrolled(survivorId: "survivor-02", sequence: 1).Hits.Single().Raw.ShouldBe(expected: 8);
        RunSurvivor other = SurvivorsMeleeTests.Survivor(session: free, id: "survivor-02");
        (other.AttackAvailableAt, other.StrikeHand, other.LeftStrike, other.RightStrike).ShouldBe(
                expected: (700, null, null, null));
    }

    /// <summary>
    /// A hand that strikes before the blow of the other hand has landed joins it: both count as one blow that began
    /// with the first hand and ends when the later hand is ready. One millisecond later the strike is a blow of its
    /// own.
    /// </summary>
    [Fact]
    public void Hands_StrikingTogether_CountAsOneBlow()
    {
        RunHands.TogetherMilliseconds.ShouldBe(expected: 50);
        foreach ((int gap, CombatHand hand, decimal start, decimal ready) in new[] {
            (0, CombatHand.Both, 0m, 900m), (50, CombatHand.Both, 0m, 900m), (51, CombatHand.Left, 51m, 551m) })
        {
            FoundationSession session = SurvivorsMeleeTests.Start();
            SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
            InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
            InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
            Status(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
            session.Step(elapsedMilliseconds: gap);
            Attack(session: session, hand: CombatHand.Left, sequence: 2).Hits.Single().Raw.ShouldBe(expected: 10);
            RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session);
            (survivor.StrikeHand, survivor.StrikeAt, survivor.AttackAvailableAt, survivor.Strikes).ShouldBe(
                    expected: (hand, start, ready, 2), customMessage: $"{gap}");
            survivor.LeftStrike.ShouldBe(expected: new HandStrike(at: gap, readyAt: gap + 500, turn: 1,
                    item: knife.Id));
            survivor.RightStrike.ShouldBe(expected: new HandStrike(at: 0, readyAt: 900, turn: 1, item: club.Id));
            EquipmentProjectionSubject seen = Seen(session: session);
            (seen.StrikeHand, seen.StrikeAt, seen.StrikeUntil, seen.Strike, seen.StrikeTurn).ShouldBe(expected: (
                    hand is CombatHand.Both ? "both" : "left", (double)start, (double)ready, 2, 1));
            SurvivorsMeleeTests.Survivor(session: session, id: "enemy").Health.ShouldBe(expected: 72);
        }

        FoundationSession reversed = SurvivorsMeleeTests.Start();
        Status(session: reversed, hand: CombatHand.Left, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        reversed.Step(elapsedMilliseconds: 16);
        Status(session: reversed, hand: CombatHand.Right, sequence: 2).ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor fists = SurvivorsMeleeTests.Survivor(session: reversed);
        (fists.StrikeHand, fists.StrikeAt, fists.AttackAvailableAt).ShouldBe(expected: (CombatHand.Both, 0, 716));
        reversed.Step(elapsedMilliseconds: 699);
        Status(session: reversed, hand: CombatHand.Right, sequence: 3).ShouldBe(expected: CombatStatus.Cooldown);
        Status(session: reversed, hand: CombatHand.Left, sequence: 4).ShouldBe(expected: CombatStatus.Accepted);
        SurvivorsMeleeTests.Survivor(session: reversed).StrikeHand.ShouldBe(expected: CombatHand.Left);
    }

    /// <summary>
    /// The bow shoots from the hand that holds it, with the interval of that hand. The hand with the arrows cannot
    /// act: its attack costs nothing and lets a running draw down. A free hand beside a bow without arrows punches.
    /// </summary>
    [Fact]
    public void Hand_WithTheBow_ShootsAndTheArrowHandLetsDown()
    {
        var aim = new CombatAim(x: 10000, y: SurvivorsMeleeTests.LevelAim);
        foreach ((string bowSlot, string arrowSlot, CombatHand bowHand, CombatHand arrowHand) in new[] {
            ("left-hand", "right-hand", CombatHand.Left, CombatHand.Right),
            ("right-hand", "left-hand", CombatHand.Right, CombatHand.Left) })
        {
            FoundationSession session = SurvivorsMeleeTests.Start();
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: bowSlot);
            InventoryItem arrows = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: arrowSlot,
                    quantity: 3);
            Draw(session: session, sequence: 1, aim: aim);
            session.Step(elapsedMilliseconds: BowShots.FullDraw);
            decimal stamina = SurvivorsMeleeTests.Survivor(session: session).Stamina;
            Status(session: session, hand: arrowHand, sequence: 2, aim: aim).ShouldBe(
                    expected: CombatStatus.HandsBusy, customMessage: bowSlot);
            RunSurvivor down = SurvivorsMeleeTests.Survivor(session: session);
            (down.Draw, down.Stamina, down.StrikeAt).ShouldBe(expected: (null, stamina, null));
            session.Inventory.Find(itemId: arrows.Id).ShouldBeSameAs(expected: arrows);
            Draw(session: session, sequence: 3, aim: aim);
            session.Step(elapsedMilliseconds: BowShots.FullDraw);
            CombatOutcome shot = Attack(session: session, hand: bowHand, sequence: 4, aim: aim);
            shot.ArrowId.ShouldBe(expected: 1, customMessage: bowSlot);
            RunSurvivor shooter = SurvivorsMeleeTests.Survivor(session: session);
            (shooter.StrikeHand, shooter.StrikeAt, shooter.AttackAvailableAt, shooter.Strikes).ShouldBe(
                    expected: (bowHand, 1600, 2800, 0));
            session.Inventory.Find(itemId: arrows.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
            EquipmentProjectionSubject seen = Seen(session: session);
            (seen.StrikeHand, seen.StrikeTurn).ShouldBe(expected: (RunHands.Name(hand: bowHand), 0),
                    customMessage: "a shot is no melee strike");
            Status(session: session, hand: bowHand, sequence: 5, aim: aim).ShouldBe(
                    expected: CombatStatus.Cooldown);
        }

        FoundationSession empty = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: empty, id: "enemy", x: -7500);
        _ = SurvivorsMeleeTests.Equip(session: empty, id: "IT-07", slot: "left-hand");
        Status(session: empty, hand: CombatHand.Left, sequence: 1, aim: aim).ShouldBe(
                expected: CombatStatus.EmptyAmmo);
        Attack(session: empty, hand: CombatHand.Right, sequence: 2, aim: aim).Hits.Single().Raw.ShouldBe(expected: 8);
    }

    /// <summary>
    /// The request names the hand as "left" or "right". Without a hand, or with none, the whole body attacks; every
    /// other value is refused before anything happens.
    /// </summary>
    [Fact]
    public void Request_Hand_IsLeftRightOrNothing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        FoundationSnapshot before = session.Snapshot;
        long sequence = 0;
        foreach (object invalid in new object[] { new { AimX = 0, AimY = 0, Hand = "both" },
            new { AimX = 0, AimY = 0, Hand = "Left" }, new { AimX = 0, AimY = 0, Hand = "" },
            new { AimX = 0, AimY = 0, Hand = 1 }, new { AimX = 0, AimY = 0, Hand = "left", Other = 1 },
            new { AimX = 0, Hand = "left" }, new { Hand = "left" } })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "attack", request: invalid)
                    .ShouldBe(expected: "InvalidAction", customMessage: JsonSerializer.Serialize(value: invalid));
        }

        session.Snapshot.ShouldBeSameAs(expected: before);
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "attack",
                request: new { AimX = -7500, AimY = 0, Hand = "right" }).ShouldBe(expected: "Accepted");
        SurvivorsMeleeTests.Survivor(session: session).StrikeHand.ShouldBe(expected: CombatHand.Right);
        Seen(session: session).StrikeHand.ShouldBe(expected: "right");
        session.Step(elapsedMilliseconds: 100);
        SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "attack",
                request: new { AimX = (double?)null, AimY = (double?)null, Hand = "left" })
                .ShouldBe(expected: "Accepted");
        SurvivorsMeleeTests.Survivor(session: session).LeftStrike.ShouldBe(expected: new HandStrike(at: 100,
                readyAt: 600, turn: 1, item: knife.Id));
        session.Step(elapsedMilliseconds: 700);
        foreach (object whole in new object[] { new { AimX = -7500, AimY = 0, Hand = (string?)null },
            new { AimX = -7500, AimY = 0 } })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: ++sequence, kind: "attack", request: whole)
                    .ShouldBe(expected: "Accepted");
            SurvivorsMeleeTests.Survivor(session: session).StrikeHand.ShouldBeNull();
            SurvivorsMeleeTests.Survivor(session: session).LeftStrike.ShouldBeNull();
            session.Step(elapsedMilliseconds: 500);
        }
    }

    /// <summary>
    /// Every client sees the hand of the running strike and nothing after its end. The public row passes the check of
    /// the wire with the hand, and a row with another value, or with a hand but without a strike, is refused.
    /// </summary>
    [Fact]
    public void View_RunningStrike_NamesItsHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand");
        Seen(session: session).StrikeHand.ShouldBeNull();
        Status(session: session, hand: CombatHand.Left, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        JsonElement row = world.GetProperty(propertyName: "Actors").EnumerateArray().Single(predicate: actor =>
                actor.GetProperty(propertyName: "Id").GetString() is SurvivorsMeleeTests.Owner);
        row.GetProperty(propertyName: "StrikeHand").GetString().ShouldBe(expected: "left");
        row.GetProperty(propertyName: "StrikeTurn").GetInt32().ShouldBe(expected: 1);
        EquipmentProjectionSubject seen = Seen(session: session);
        (seen.StrikeHand, seen.StrikeTurn, seen.StrikeAt, seen.StrikeUntil).ShouldBe(expected: ("left", 1, 0, 900));
        EquipmentProjectionSubject moved = seen.Moved(at: (1, 2));
        (moved.StrikeHand, moved.StrikeTurn).ShouldBe(expected: ("left", 1));
        string text = world.GetRawText();
        const string Shown = "\"StrikeHand\":\"left\",\"StrikeTurn\":1";
        text.ShouldContain(expected: Shown);
        foreach (string changed in new[] { "\"StrikeHand\":\"Left\",\"StrikeTurn\":1",
            "\"StrikeHand\":\"\",\"StrikeTurn\":1", "\"StrikeHand\":1,\"StrikeTurn\":1",
            "\"StrikeHand\":\"left\",\"StrikeTurn\":null", "\"StrikeHand\":\"left\",\"StrikeTurn\":\"1\"",
            "\"StrikeHand\":null,\"StrikeTurn\":1" })
        {
            Should.Throw<System.IO.InvalidDataException>(actual: () => Read(world: text.Replace(oldValue: Shown,
                    newValue: changed, comparisonType: System.StringComparison.Ordinal)), customMessage: changed);
        }

        session.Step(elapsedMilliseconds: 900);
        string rest = session.ReadRunPublic().ShouldNotBeNull().world.GetRawText();
        const string Hidden = "\"StrikeHand\":null,\"StrikeTurn\":null";
        rest.ShouldContain(expected: Hidden);
        rest.ShouldNotContain(expected: "\"StrikeHand\":\"");
        Should.Throw<System.IO.InvalidDataException>(actual: () => Read(world: rest.Replace(oldValue: Hidden,
                newValue: Shown, comparisonType: System.StringComparison.Ordinal)));
    }

    /// <summary>
    /// The status of a player tells when each hand struck and when it is ready again, and whether the hand takes part
    /// in an attack of the whole body. The client takes a time only when it can be true: a number that is not below
    /// zero and not beyond every number, or nothing. The part of a hand is yes or no and nothing else.
    /// </summary>
    [Theory]
    [InlineData("LeftAt", "0", true)]
    [InlineData("LeftAt", "null", true)]
    [InlineData("LeftAt", "-1", false)]
    [InlineData("LeftAt", "\"0\"", false)]
    [InlineData("LeftReady", "700.5", true)]
    [InlineData("LeftReady", "-0.001", false)]
    [InlineData("LeftReady", "true", false)]
    [InlineData("RightAt", "12", true)]
    [InlineData("RightAt", "-12", false)]
    [InlineData("RightAt", "{}", false)]
    [InlineData("RightReady", "900", true)]
    [InlineData("RightReady", "1e30", false)]
    [InlineData("RightReady", "\"900\"", false)]
    [InlineData("RightReady", "[900]", false)]
    [InlineData("LeftAttack", "false", true)]
    [InlineData("LeftAttack", "1", false)]
    [InlineData("LeftAttack", "null", false)]
    [InlineData("RightAttack", "true", true)]
    [InlineData("RightAttack", "\"true\"", false)]
    public void Status_ForgedHandInterval_IsAcceptedOnlyWhenItCanBeTrue(string field, string value, bool valid)
    {
        ProtocolScope.ValidScopeBody(frame: StatusFrame(field: field, value: value)).ShouldBe(expected: valid);
    }

    /// <summary>A status without a field of the hands, as an older host sends it, does not have its shape.</summary>
    [Theory]
    [InlineData("LeftAt")]
    [InlineData("LeftReady")]
    [InlineData("RightAt")]
    [InlineData("RightReady")]
    [InlineData("LeftAttack")]
    [InlineData("RightAttack")]
    public void Status_WithoutAFieldOfTheHands_IsRefusedByItsShape(string field)
    {
        FoundationRunFrame frame = StatusFrame(field: field, value: null);
        Should.Throw<System.IO.InvalidDataException>(actual: () => ProtocolScope.ValidScopeBody(frame: frame))
                .Message.ShouldBe(expected: "WIRE_SHAPE");
    }

    /// <summary>
    /// Each hand counts its own melee strikes, and everybody sees the number of the running strike. A blow of both
    /// hands has the number of the hand that struck first, and an attack of the whole body starts the count anew.
    /// </summary>
    [Fact]
    public void View_HandStrike_HasTheNumberOfItsHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var seen = new System.Collections.Generic.List<(string? hand, int? turn, int strike)>();
        long sequence = 0;
        foreach ((CombatHand? hand, int wait) in new (CombatHand?, int)[] { (CombatHand.Right, 100),
            (CombatHand.Left, 700), (CombatHand.Right, 700), (CombatHand.Right, 700), (CombatHand.Left, 20),
            (CombatHand.Right, 700), (null, 700), (CombatHand.Left, 700) })
        {
            Status(session: session, hand: hand, sequence: ++sequence).ShouldBe(expected: CombatStatus.Accepted);
            EquipmentProjectionSubject actor = Seen(session: session);
            seen.Add(item: (actor.StrikeHand, actor.StrikeTurn, actor.Strike));
            session.Step(elapsedMilliseconds: wait);
        }

        seen.ShouldBe(expected: [("right", 1, 1), ("left", 1, 2), ("right", 2, 3), ("right", 3, 4), ("left", 2, 5),
            ("both", 2, 6), (null, null, 7), ("left", 1, 8)]);
        (Seen(session: session).StrikeHand, Seen(session: session).StrikeTurn).ShouldBe(expected: (null, null));
    }

    /// <summary>
    /// A guest strikes with one hand over the encoded wire: the host takes the hand from the request, and the guest
    /// sees the hand and the number of the strike on its own copy and gets the answer.
    /// </summary>
    [Fact]
    public void GuestRequest_HandAttack_TraversesTheWire()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: survivor);
        guest.SubmitRunAction(kind: "attack", request: JsonSerializer.SerializeToElement(
                value: new { AimX = 0, AimY = 0, Hand = "left" })).ShouldNotBeNull().status
                .ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
        EquipmentProjectionSubject seen = FoundationEquipmentProjection.Read(revision: 1,
                world: guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull()).Actors.Single(
                        predicate: actor => System.StringComparer.Ordinal.Equals(x: actor.Id, y: survivor));
        (seen.StrikeHand, seen.StrikeTurn, seen.StrikeUntil - seen.StrikeAt).ShouldBe(expected: ("left", 1, 900));
        RunSurvivor striker = SurvivorsMeleeTests.Survivor(session: session, id: survivor);
        (striker.StrikeHand, striker.RightStrike).ShouldBe(expected: (CombatHand.Left, null));
    }

    /// <summary>
    /// A saved run holds the last strike of each hand. After a load each hand waits only for its own interval, as in
    /// the run before.
    /// </summary>
    [Fact]
    public void Save_HandStrikes_ComeBackExactly()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Status(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        Status(session: session, hand: CombatHand.Left, sequence: 2).ShouldBe(expected: CombatStatus.Accepted);
        byte[] saved = session.CaptureRunSnapshot();
        FoundationSession loaded = SurvivorsMeleeTests.Start();
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: loaded);
        (survivor.StrikeAt, survivor.AttackAvailableAt, survivor.StrikeHand).ShouldBe(
                expected: (100, 800, CombatHand.Left));
        survivor.RightStrike.ShouldBe(expected: new HandStrike(at: 0, readyAt: 900, turn: 1, item: club.Id));
        survivor.LeftStrike.ShouldBe(expected: new HandStrike(at: 100, readyAt: 800, turn: 1, item: null));
        loaded.CaptureRunSnapshot().ShouldBe(expected: saved);
        foreach ((long now, CombatStatus left, CombatStatus right) in new[]
        {
            (799L, CombatStatus.Cooldown, CombatStatus.Cooldown), (800L, CombatStatus.Accepted, CombatStatus.Cooldown),
            (899L, CombatStatus.Accepted, CombatStatus.Cooldown), (900L, CombatStatus.Accepted, CombatStatus.Accepted),
        })
        {
            loaded.Step(elapsedMilliseconds: now - loaded.Publication.ElapsedMilliseconds);
            Ready(session: loaded, hand: CombatHand.Left).ShouldBe(expected: left);
            Ready(session: loaded, hand: CombatHand.Right).ShouldBe(expected: right);
        }
    }

    /// <summary>Asks what a strike of this hand would get now, without making it.</summary>
    private static CombatStatus Ready(FoundationSession session, CombatHand hand)
    {
        return RunCombat.Prepare(current: CampSeamTests.Root(session: session), attacker: SurvivorsMeleeTests.Survivor(
                session: session), aim: null, hand: hand).status;
    }

    private static CombatOutcome Attack(FoundationSession session, CombatHand? hand, long sequence,
            CombatAim? aim = null)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: aim, hand: hand);
    }

    private static CombatStatus Status(FoundationSession session, CombatHand? hand, long sequence,
            CombatAim? aim = null)
    {
        return Attack(session: session, hand: hand, sequence: sequence, aim: aim).Status;
    }

    private static void Draw(FoundationSession session, long sequence, CombatAim aim)
    {
        session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: sequence, drawn: true, aim: aim)
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// Gets the status frame that the host sends to the player after a strike of the left fist, with another JSON
    /// value in one field of its HUD, or without that field. The true status passes the check of the wire.
    /// </summary>
    private static FoundationRunFrame StatusFrame(string field, string? value)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Status(session: session, hand: CombatHand.Left, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        (_, long generation, _, JsonElement header, _) = (session.ReadRunViews(identity:
                (session.Snapshot.SessionId, "local", "host"))
                ?? throw new System.InvalidOperationException(message: "CURRENT_RUN_VIEW")).views.Single(
                        predicate: view => view.scope is "status");
        JsonElement shown = header.GetProperty(propertyName: "Hud");
        (shown.GetProperty(propertyName: "LeftAt").GetDecimal(), shown.GetProperty(propertyName: "LeftReady")
                .GetDecimal(), shown.GetProperty(propertyName: "RightAt").ValueKind, shown.GetProperty(
                        propertyName: "AttackAt").ValueKind).ShouldBe(expected: (0, 700, JsonValueKind.Null,
                                JsonValueKind.Null));
        var frame = new FoundationRunFrame
        {
            Scope = "status",
            Epoch = generation,
            View = 1,
            Parts = 1,
            Body = header,
            Rows = [],
        };
        ProtocolScope.ValidScopeBody(frame: frame).ShouldBeTrue();
        JsonObject body = JsonNode.Parse(json: header.GetRawText()).ShouldNotBeNull().AsObject();
        JsonObject hud = body["Hud"].ShouldNotBeNull().AsObject();
        if (value is null)
        {
            hud.Remove(propertyName: field).ShouldBeTrue();
        }
        else
        {
            hud[field] = JsonNode.Parse(json: value);
        }

        return frame with { Body = JsonSerializer.SerializeToElement(value: body) };
    }

    /// <summary>
    /// Puts the given items into the left and the right hand of the survivor at once, as moves in the inventory do. A
    /// hand without an item keeps what it has.
    /// </summary>
    private static void Hands(FoundationSession session, long? left, long? right)
    {
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Select(
                selector: item => Held(item: item, left: left, right: right))])).ShouldBeTrue();
    }

    private static InventoryItem Held(InventoryItem item, long? left, long? right)
    {
        if (item.Id != left && item.Id != right)
        {
            return item;
        }

        return item with
        {
            Location = new Equipment(survivorId: SurvivorsMeleeTests.Owner,
                    slot: item.Id == left ? "left-hand" : "right-hand"),
        };
    }

    private static EquipmentProjectionSubject Seen(FoundationSession session)
    {
        return FoundationEquipmentProjection.Read(revision: 1, world: session.ReadRunPublic().ShouldNotBeNull().world)
                .Actors.Single(predicate: actor => actor.Id is SurvivorsMeleeTests.Owner);
    }

    private static EquipmentProjectionFrame Read(string world)
    {
        using var document = JsonDocument.Parse(json: world);
        return FoundationEquipmentProjection.Read(revision: 1, world: document.RootElement);
    }

    private static string Encoding(byte[] data)
    {
        return System.Text.Encoding.UTF8.GetString(bytes: data);
    }
}
