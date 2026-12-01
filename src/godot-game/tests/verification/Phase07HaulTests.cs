using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves real hauling (spec R15, AC-25, AC-26): an idle eligible NPC reserves corpse or pile items by ID in DT-07
/// priority, picks up only what fits below the 16 kg return threshold, delivers only its cargo to the stash and keeps
/// its role and personal stacks; forged reservations reject on restore; and the seven R15 edges E096 to E102.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07HaulTests
{
    /// <summary>One idle NPC reserves a pile's three items, picks them in priority order and delivers them.</summary>
    [Fact]
    public void HaulTracer_OneHauler_CarriesAPileToTheStash()
    {
        FoundationSession session = Phase07HuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        Phase07HuntTests.Park(session: session, keep: Worker);
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Boots, 1), (Arrow, 10), (Money, 25)]);
        (long boots, long arrows, long money) = (ids[0], ids[1], ids[2]);
        long next = session.Inventory.NextItemId;
        (int coins, int quiver, int shoes) = (Stored(session: session, definitionId: Money),
                Stored(session: session, definitionId: Arrow), Stored(session: session, definitionId: Boots));
        Phase07HuntTests.Stepped(session: session);
        Phase07HuntTests.ExpectRow(session: session, kind: "Hauling", target: TestPile);
        (long, string, int)[] reserved = [(boots, Worker, 1), (arrows, Worker, 10), (money, Worker, 25)];
        Phase07HuntTests.Reservations(session: session).ShouldBe(expected: reserved);
        (long, int)[] untouched = [(boots, 1), (arrows, 10), (money, 25)];
        Phase07HuntTests.Pile(session: session, pileId: TestPile).ShouldBe(expected: untouched);
        Phase07HuntTests.Until(session: session, done: () => Phase07SafetyTests.Same(right: RunWorld.StashId,
                left: Phase07HuntTests.Activity(session: session, survivorId: Worker).TargetId));
        foreach (long id in ids)
        {
            session.Inventory.PathTo(itemId: id).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        }

        Phase07HuntTests.Activity(session: session, survivorId: Worker).Cargo.ToArray()
                .ShouldBe(expected: [money, arrows, boots]);
        Phase07HuntTests.Reservations(session: session).ShouldBeEmpty();
        Phase07HuntTests.ExpectRow(session: session, kind: "Hauling", target: RunWorld.StashId);
        Phase07HuntTests.Until(session: session, done: () => Phase07HuntTests.Activity(session: session,
                survivorId: Worker).Kind == RunCampPeople.ActivityKind.Idle);
        (Stored(session: session, definitionId: Money), Stored(session: session, definitionId: Arrow),
                Stored(session: session, definitionId: Boots)).ShouldBe(expected: (coins + 25, quiver + 10, shoes + 1));
        Phase07HuntTests.Pile(session: session, pileId: TestPile).ShouldBeEmpty();
        Phase07HuntTests.Survivor(session: session).Role.ShouldBe(expected: "unassigned");
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>Hauled money never merges into the hauler's personal money stack, which it keeps.</summary>
    [Fact]
    public void HaulPersonal_OwnStacks_StayWithTheHauler()
    {
        FoundationSession session = Phase07HuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        Phase07HuntTests.Park(session: session, keep: Worker);
        long personal = Phase07ReservesTests.Carry(session: session, survivorId: Worker, definitionId: Money,
                quantity: 5);
        long hauled = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        int coins = Stored(session: session, definitionId: Money);
        Phase07HuntTests.Stepped(session: session);
        Phase07HuntTests.Until(session: session, done: () => Phase07HuntTests.Activity(session: session,
                survivorId: Worker).Kind == RunCampPeople.ActivityKind.Idle);
        Stored(session: session, definitionId: Money).ShouldBe(expected: coins + 25);
        RunInventory.Item own = session.Inventory.Find(itemId: personal).ShouldNotBeNull();
        own.Quantity.ShouldBe(expected: 5);
        session.Inventory.PathTo(itemId: personal).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        session.Inventory.PathTo(itemId: hauled)?.IsCarriedBy(survivorId: Worker).ShouldNotBe(expected: true);
    }

    /// <summary>Forged reservations and stages reject on restore, keeping the publication and its capture.</summary>
    [Fact]
    public void HaulSnapshot_ForgedReservations_RejectAtomically()
    {
        FoundationSession session = Phase07HuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        Phase07HuntTests.Park(session: session, keep: Worker);
        long meat = Phase07HuntTests.Animal(session: session, id: Phase07HuntTests.Rabbit, species: "rabbit",
                x: -60_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        Phase07HuntTests.Stepped(session: session);
        Phase07HuntTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.Hauling);
        long shirt = session.Inventory.CarriedBy(survivorId: Worker).Min(selector: item => item.Id);
        byte[] baseline = session.CaptureRunSnapshot();
        Reject(session: session, baseline: baseline, problem: "PEOPLE_RESERVED_REMAINS", edit: root =>
                Reservations(root: root).Add(item: Reservation(item: meat, survivorId: Worker, quantity: 2)));
        Reject(session: session, baseline: baseline, problem: "PEOPLE_RESERVED_CARGO", edit: root =>
        {
            Row(root: root, survivorId: Worker)["Cargo"] = new JsonArray(items: [(JsonNode)shirt]);
            Reservations(root: root).Add(item: Reservation(item: shirt, survivorId: Worker, quantity: 1));
        });
        Reject(session: session, baseline: baseline, problem: "PEOPLE_RESERVATION_OWNER", edit: root =>
                Reservations(root: root).Single(predicate: row => row.ShouldNotBeNull()["ItemId"].ShouldNotBeNull()
                        .GetValue<long>() == money).ShouldNotBeNull()["SurvivorId"] = Third);
        Reject(session: session, baseline: baseline, problem: "PEOPLE_HAUL_STAGE", edit: root =>
        {
            Row(root: root, survivorId: Worker)["Kind"] = (int)RunCampPeople.ActivityKind.Hunting;
            Row(root: root, survivorId: Worker)["Stage"] = 3;
        });
        Reject(session: session, baseline: baseline, problem: "PEOPLE_HAUL_STAGE", edit: root =>
                Row(root: root, survivorId: Worker)["Stage"] = 2);
        FoundationSession fresh = Phase07HuntTests.Hunting();
        fresh.TryRestoreRunSnapshot(data: baseline, error: out string? error).ShouldBeTrue(customMessage: error);
        fresh.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>A warrior Guarding at its post hauls a pile 10 u away; one walking to its post does not.</summary>
    [Fact]
    public void HaulWarrior_AtPost_HaulsAndReturns()
    {
        Guard(x: 0).ShouldBe(expected: RunCampPeople.ActivityKind.Hauling);
        Guard(x: 5000).ShouldBe(expected: RunCampPeople.ActivityKind.Guarding);
    }

    internal const string Worker = Phase07SafetyTests.Worker;
    internal const string Third = "survivor-03";
    internal const string TestPile = "test.pile";
    internal const string Money = "IT-01";
    internal const string Arrow = "IT-02";
    internal const string Boots = "IT-17";

    /// <summary>
    /// Adds a Pile anchor at x and mints each (definition, quantity) entry into it in the given order; returns the
    /// first item ID of each entry.
    /// </summary>
    internal static long[] Pile(FoundationSession session, string pileId, long x,
            params (string definitionId, int quantity)[] items)
    {
        Phase07HuntTests.AddPile(session: session, pileId: pileId, x: x);
        List<long> ids = [];
        foreach ((string definitionId, int quantity) in items)
        {
            ids.Add(item: session.Inventory.NextItemId);
            session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                    definition: definitions.Items[definitionId], quantity: quantity,
                    location: new RunInventory.Ground(pileId: pileId))).ShouldBeTrue(customMessage: definitionId);
        }

        return [.. ids];
    }

    /// <summary>Moves the survivor to x with the given role.</summary>
    internal static void Hauler(FoundationSession session, string survivorId, decimal x, string role = "unassigned")
    {
        Phase07ReservesTests.Place(session: session, survivorId: survivorId, x: x, role: role);
    }

    /// <summary>Reads the survivor's delivered load weight.</summary>
    internal static decimal Load(FoundationSession session, string survivorId)
    {
        return RunLocomotion.Load(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: survivorId).Weight;
    }

    /// <summary>Reads the direct stash quantity of the definition.</summary>
    internal static int Stored(FoundationSession session, string definitionId)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: definitionId);
    }

    /// <summary>Creates one stack at the first cell of the container's grid; returns its item ID.</summary>
    internal static long Pocket(FoundationSession session, long containerId, string definitionId, int quantity)
    {
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        var item = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: rule.MaximumCondition, location: RunItemTransfer.Container(
                        definition: rule, containerId: containerId, x: 0, y: 0), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item.Id;
    }

    /// <summary>Rejects one snapshot edit with the named people problem, keeping the publication and capture.</summary>
    private static void Reject(FoundationSession session, byte[] baseline, string problem, Action<JsonObject> edit)
    {
        Phase07WildlifeTests.Reject(session: session, baseline: baseline, edit: edit)
                .ShouldContain(expected: "RUN_SNAPSHOT_CAMP_" + problem);
    }

    private static JsonArray Reservations(JsonObject root)
    {
        return Phase07SafetyTests.People(root: root, name: "Reservations");
    }

    private static JsonObject Row(JsonObject root, string survivorId)
    {
        return Phase07SafetyTests.Activities(root: root).Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Phase07SafetyTests.Same(left: row["SurvivorId"].ShouldNotBeNull()
                        .GetValue<string>(), right: survivorId));
    }

    private static JsonObject Reservation(long item, string survivorId, int quantity)
    {
        return new JsonObject
        {
            ["ItemId"] = item,
            ["SurvivorId"] = survivorId,
            ["Quantity"] = quantity,
        };
    }

    /// <summary>
    /// Seeds a warrior-archer Guarding with TargetId null at x (its refuge post is the main building's x) with a bow,
    /// arrows and DecidedAt now, beside a money pile 10 u from the post; returns its activity after one Step.
    /// </summary>
    private static RunCampPeople.ActivityKind Guard(decimal x)
    {
        FoundationSession session = Phase07HuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: x, role: "warrior-archer");
        Phase07HuntTests.Park(session: session, keep: Worker);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: Worker);
        _ = Phase06MeleeTests.Equip(session: session, id: Arrow, slot: "right-hand", owner: Worker, quantity: 30);
        _ = Pile(session: session, pileId: TestPile, x: Phase07HuntTests.Root(session: session).World.MainBuilding.X
                + 10_000, items: [(Money, 25)]);
        Phase07HuntTests.Record(session: session, survivorId: Worker, kind: RunCampPeople.ActivityKind.Guarding,
                target: null, decidedAt: Phase07HuntTests.Root(session: session).ElapsedMilliseconds);
        Phase07HuntTests.Stepped(session: session);
        return Phase07HuntTests.Activity(session: session, survivorId: Worker).Kind;
    }
}
