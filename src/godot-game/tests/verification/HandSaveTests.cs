using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a save keeps the last strike of each hand, and that no changed file can misuse it.</summary>
[Trait("Tier", "1")]
public sealed class HandSaveTests
{
    /// <summary>
    /// A run is saved between two strikes of different hands. The run that is played on and the loaded one then get the
    /// same presses of both hands. Every answer and the whole state stay the same. The left hand holds a knife and the
    /// right one a club, and the second number is the time between their strikes. A blow of both hands, two single
    /// blows, and a knife that is ready again while the club still waits.
    /// </summary>
    [Theory]
    [InlineData(true, 30, 10)]
    [InlineData(false, 30, 10)]
    [InlineData(true, 200, 0)]
    [InlineData(false, 200, 100)]
    [InlineData(false, 200, 450)]
    public void Save_BetweenTwoHands_GoesOnLikeTheRunBefore(bool rightFirst, int between, int wait)
    {
        CombatHand first = rightFirst ? CombatHand.Right : CombatHand.Left;
        FoundationSession session = Armed();
        Strike(session: session, hand: first, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: between);
        Strike(session: session, hand: Other(hand: first), sequence: 2).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: wait);
        Compare(session: session, loaded: SavedRunTests.Again(session: session), sequence: 3);
    }

    /// <summary>
    /// A weapon that changed the hand after its strike keeps its wait in the new hand after a load too, while the hand
    /// that is empty now waits for its own strike and the attack of the whole body for all.
    /// </summary>
    [Fact]
    public void Save_WeaponThatChangedTheHand_KeepsItsWait()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Strike(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Replace(
                oldValue: inventory.Find(itemId: club.Id).ShouldNotBeNull(), newValue: inventory.Find(itemId: club.Id)
                        .ShouldNotBeNull() with
                { Location = new Equipment(survivorId: SurvivorsMeleeTests.Owner, slot: "left-hand") })))
                .ShouldBeTrue();
        session.Step(elapsedMilliseconds: 100);
        FoundationSession loaded = SavedRunTests.Again(session: session);
        Strike(session: loaded, hand: CombatHand.Left, sequence: 2).ShouldBe(expected: CombatStatus.Cooldown);
        Strike(session: session, hand: CombatHand.Left, sequence: 2).ShouldBe(expected: CombatStatus.Cooldown);
        Compare(session: session, loaded: loaded, sequence: 3);
    }

    /// <summary>
    /// The weapon of a strike may be gone when the run is saved. The run opens, and the hand still waits.
    /// </summary>
    [Fact]
    public void Save_WeaponThatIsGone_Opens()
    {
        FoundationSession session = Armed();
        Strike(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        long club = Owner(session: session).RightStrike.ShouldNotBeNull().Item.ShouldNotBeNull();
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: item => item.Id == club))).ShouldBeTrue();
        FoundationSession loaded = SavedRunTests.Again(session: session);
        loaded.Inventory.Find(itemId: club).ShouldBeNull();
        Owner(session: loaded).RightStrike.ShouldBe(expected: Owner(session: session).RightStrike);
        Compare(session: session, loaded: loaded, sequence: 2);
    }

    /// <summary>
    /// A save while the bow is drawn: after the load nobody holds the button, so the string rests. No arrow leaves the
    /// bow, none is lost, and nothing is paid. A new press draws and shoots as always.
    /// </summary>
    [Fact]
    public void Save_DrawnBow_LosesNoArrow()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand");
        InventoryItem arrows = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand",
                quantity: 5);
        var aim = new CombatAim(x: 0, y: SurvivorsMeleeTests.LevelAim);
        session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: 1, drawn: true, aim: aim).ShouldBe(
                expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 500);
        Owner(session: session).Draw.ShouldNotBeNull();
        FoundationSession loaded = SavedRunTests.Again(session: session);
        loaded.Step(elapsedMilliseconds: 2000);
        RunSurvivor owner = Owner(session: loaded);
        (owner.Draw, owner.StrikeAt, owner.StrikeHand, owner.RightStrike).ShouldBe(expected: (null, null, null, null));
        owner.Stamina.ShouldBe(expected: Owner(session: session).Stamina);
        CampSeamTests.Root(session: loaded).Combat.Arrows.ShouldBeEmpty();
        loaded.Inventory.Find(itemId: arrows.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 5);
        loaded.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: 2, drawn: true, aim: aim).ShouldBe(
                expected: CombatStatus.Accepted);
        loaded.Step(elapsedMilliseconds: 800);
        Strike(session: loaded, hand: CombatHand.Right, sequence: 3, aim: aim).ShouldBe(
                expected: CombatStatus.Accepted);
        CampSeamTests.Root(session: loaded).Combat.Arrows.Length.ShouldBe(expected: 1);
        loaded.Inventory.Find(itemId: arrows.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 4);
    }

    /// <summary>
    /// A changed file is refused when the hands do not agree with the last strike, or when a time or a weapon is
    /// impossible. Otherwise a hand could wait for ever, or the guests would get a state that they refuse. The save is
    /// made at 30 ms, just after a blow of both hands.
    /// </summary>
    [Theory]
    [InlineData("StrikeHand", "3")]
    [InlineData("StrikeHand", "-1")]
    [InlineData("StrikeHand", "null")]
    [InlineData("StrikeHand", "0")]
    [InlineData("LeftStrike", "null")]
    [InlineData("RightStrike", "null")]
    [InlineData("RightStrike.At", "31")]
    [InlineData("RightStrike.At", "-1")]
    [InlineData("RightStrike.At", "1")]
    [InlineData("RightStrike.ReadyAt", "0")]
    [InlineData("LeftStrike.ReadyAt", "29")]
    [InlineData("LeftStrike.ReadyAt", "600031")]
    [InlineData("LeftStrike.ReadyAt", "901")]
    [InlineData("LeftStrike.Item", "0")]
    [InlineData("LeftStrike.Item", "9223372036854775807")]
    [InlineData("StrikeAt", "null")]
    [InlineData("AttackAvailableAt", "600000")]
    public void Load_ImpossibleStrike_IsRefused(string field, string value)
    {
        FoundationSession session = Armed();
        Strike(session: session, hand: CombatHand.Right, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 30);
        Strike(session: session, hand: CombatHand.Left, sequence: 2).ShouldBe(expected: CombatStatus.Accepted);
        Owner(session: session).StrikeHand.ShouldBe(expected: CombatHand.Both);
        byte[] saved = session.CaptureRunSnapshot();
        CampSeamTests.RejectEdit(session: session, baseline: saved, edit: root => Edit(root: root, field: field,
                value: value));
    }

    private static FoundationSession Armed()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        return session;
    }

    private static CombatHand Other(CombatHand hand)
    {
        return hand is CombatHand.Left ? CombatHand.Right : CombatHand.Left;
    }

    private static CombatStatus Strike(FoundationSession session, CombatHand? hand, long sequence,
            CombatAim? aim = null)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: aim, hand: hand)
                .Status;
    }

    private static RunSurvivor Owner(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session);
    }

    /// <summary>
    /// Presses both hands each 50 ms for two seconds in both runs, then once the whole body. The answers and the state
    /// after each step are the same, and each hand struck at least once.
    /// </summary>
    private static void Compare(FoundationSession session, FoundationSession loaded, long sequence)
    {
        loaded.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        var answers = new List<(CombatHand? hand, CombatStatus status)>();
        for (int step = 0; step < 41; step++)
        {
            CombatHand?[] hands = step < 40 ? [CombatHand.Left, CombatHand.Right] : [null];
            foreach (CombatHand? hand in hands)
            {
                CombatStatus status = Strike(session: session, hand: hand, sequence: sequence);
                Strike(session: loaded, hand: hand, sequence: sequence).ShouldBe(expected: status,
                        customMessage: hand + " at " + session.Publication.ElapsedMilliseconds);
                answers.Add(item: (hand, status));
                sequence++;
            }

            session.Step(elapsedMilliseconds: 50);
            loaded.Step(elapsedMilliseconds: 50);
            Owner(session: loaded).ShouldBe(expected: Owner(session: session));
        }

        loaded.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        answers.Where(predicate: row => row.status is CombatStatus.Accepted).Select(selector: row => row.hand)
                .Distinct().ShouldBe(expected: [CombatHand.Left, CombatHand.Right], ignoreOrder: true);
        answers[^1].ShouldBe(expected: (null, CombatStatus.Cooldown));
    }

    private static void Edit(JsonNode root, string field, string value)
    {
        JsonNode node = root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull()[index: 0]
                .ShouldNotBeNull();
        string[] names = field.Split(separator: '.');
        foreach (string name in names[..^1])
        {
            node = node[propertyName: name].ShouldNotBeNull();
        }

        node.AsObject().ContainsKey(propertyName: names[^1]).ShouldBeTrue();
        node[propertyName: names[^1]] = JsonNode.Parse(json: value);
    }
}
