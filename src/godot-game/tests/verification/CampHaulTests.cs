using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves real hauling (spec R15, AC-25, AC-26): an idle eligible NPC reserves corpse or pile items by ID in DT-07
/// priority, picks up only what fits below the 16 kg return threshold, delivers only its cargo to the stash and keeps
/// its role and personal stacks; forged reservations reject on restore; and the seven R15 edges E096 to E102.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampHaulTests
{
    /// <summary>One idle NPC reserves a pile's three items, picks them in priority order and delivers them.</summary>
    [Fact]
    public void HaulTracer_OneHauler_CarriesAPileToTheStash()
    {
        FoundationSession session = CampHuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        CampHuntTests.Park(session: session, keep: Worker);
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Boots, 1), (Arrow, 10), (Money, 25)]);
        (long boots, long arrows, long money) = (ids[0], ids[1], ids[2]);
        long next = session.Inventory.NextItemId;
        (int coins, int quiver, int shoes) = (Stored(session: session, definitionId: Money),
                Stored(session: session, definitionId: Arrow), Stored(session: session, definitionId: Boots));
        CampHuntTests.Stepped(session: session);
        CampHuntTests.ExpectRow(session: session, kind: "Hauling", target: TestPile);
        (long, string, int)[] reserved = [(boots, Worker, 1), (arrows, Worker, 10), (money, Worker, 25)];
        CampHuntTests.Reservations(session: session).ShouldBe(expected: reserved);
        (long, int)[] untouched = [(boots, 1), (arrows, 10), (money, 25)];
        CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBe(expected: untouched);
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Same(right: RunWorld.StashId,
                left: CampHuntTests.Activity(session: session, survivorId: Worker).TargetId));
        foreach (long id in ids)
        {
            session.Inventory.PathTo(itemId: id).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        }

        CampHuntTests.Activity(session: session, survivorId: Worker).Cargo.ToArray()
                .ShouldBe(expected: [money, arrows, boots]);
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        CampHuntTests.ExpectRow(session: session, kind: "Hauling", target: RunWorld.StashId);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Kind == CampActivityKind.Idle);
        (Stored(session: session, definitionId: Money), Stored(session: session, definitionId: Arrow),
                Stored(session: session, definitionId: Boots)).ShouldBe(expected: (coins + 25, quiver + 10, shoes + 1));
        CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBeEmpty();
        CampHuntTests.Survivor(session: session).Role.ShouldBe(expected: "unassigned");
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>Hauled money never merges into the hauler's personal money stack, which it keeps.</summary>
    [Fact]
    public void HaulPersonal_OwnStacks_StayWithTheHauler()
    {
        FoundationSession session = CampHuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        CampHuntTests.Park(session: session, keep: Worker);
        long personal = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Money,
                quantity: 5);
        long hauled = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        int coins = Stored(session: session, definitionId: Money);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Kind == CampActivityKind.Idle);
        Stored(session: session, definitionId: Money).ShouldBe(expected: coins + 25);
        InventoryItem own = session.Inventory.Find(itemId: personal).ShouldNotBeNull();
        own.Quantity.ShouldBe(expected: 5);
        session.Inventory.PathTo(itemId: personal).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        session.Inventory.PathTo(itemId: hauled)?.IsCarriedBy(survivorId: Worker).ShouldNotBe(expected: true);
    }

    /// <summary>Forged reservations and stages reject on restore, keeping the publication and its capture.</summary>
    [Fact]
    public void HaulSnapshot_ForgedReservations_RejectAtomically()
    {
        FoundationSession session = CampHuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        CampHuntTests.Park(session: session, keep: Worker);
        long meat = CampHuntTests.Animal(session: session, id: CampHuntTests.Rabbit, species: "rabbit",
                x: -60_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: CampActivityKind.Hauling);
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
            Row(root: root, survivorId: Worker)["Kind"] = (int)CampActivityKind.Hunting;
            Row(root: root, survivorId: Worker)["Stage"] = 3;
        });
        Reject(session: session, baseline: baseline, problem: "PEOPLE_HAUL_STAGE", edit: root =>
                Row(root: root, survivorId: Worker)["Stage"] = 3);
        FoundationSession fresh = CampHuntTests.Hunting();
        fresh.TryRestoreRunSnapshot(data: baseline, error: out string? error).ShouldBeTrue(customMessage: error);
        fresh.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>A warrior Guarding at its post hauls a pile 10 u away; one walking to its post does not.</summary>
    [Fact]
    public void HaulWarrior_AtPost_HaulsAndReturns()
    {
        Guard(x: CampRolesTests.LeftRefuge).ShouldBe(expected: CampActivityKind.Hauling);
        Guard(x: CampRolesTests.LeftRefuge + 5000).ShouldBe(expected: CampActivityKind.Guarding);
    }

    /// <summary>R15 boundary: 16 kg is the inclusive return load, and the last free cell is used exactly.</summary>
    [Fact]
    public void Phase07_E096_ReturnLoadAndLastCellAreInclusive()
    {
        RunDefinitions definitions = CampHuntTests.Hunting().Definitions;
        decimal soft = definitions.Locomotion.Load.Soft;
        definitions.Camp.Jobs.Hauling.ReturnKilograms.ShouldBe(expected: 0.8m * soft);
        definitions.Camp.Jobs.Hauling.ReturnKilograms.ShouldBe(expected: 16m);
        Threshold(money: 99).ShouldBe(expected: 1);
        Threshold(money: 100).ShouldBe(expected: 0);
        FoundationSession session = Started(x: 30_000);
        Heavy(session: session, money: 99);
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 1), (Arrow, 10)]);
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(ids[0], 1), (ids[1], 10)]);
        CampHuntTests.Stepped(session: session);
        Returning(session: session).ShouldBe(expected: [ids[0]]);
        Load(session: session, survivorId: Worker).ShouldBe(expected: 16.000m);
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBe(expected: [(ids[1], 10)]);
        FoundationSession cell = Started(x: 30_000);
        _ = CampReservesTests.Carry(session: cell, survivorId: Worker, definitionId: Berry, quantity: 50);
        long[] fit = Pile(session: cell, pileId: TestPile, x: 30_000, items: [(Money, 1), (Meat, 2)]);
        CampHuntTests.Record(session: cell, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(fit[0], 1), (fit[1], 2)]);
        CampHuntTests.Stepped(session: cell);
        Returning(session: cell).ShouldBe(expected: [fit[0]]);
        CampHuntTests.Pile(session: cell, pileId: TestPile).ShouldBe(expected: [(fit[1], 2)]);
        CampHuntTests.Reservations(session: cell).ShouldBeEmpty();
        RunCombatRefill.FreeCarriedCell(inventory: cell.Inventory, definitions: cell.Definitions, survivorId: Worker,
                itemId: fit[1]).ShouldBeNull();
    }

    /// <summary>R15 adjacency: only the targeted source and reserved items change; reach is inclusive 3 u.</summary>
    [Fact]
    public void Phase07_E097_OnlyTargetedSourceAndCargoChange()
    {
        FoundationSession session = Started(x: 10_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        long boots = Pile(session: session, pileId: OtherPile, x: 31_000, items: [(Boots, 1)])[0];
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Reservations(session: session).ShouldBe(expected: [(money, Worker, 25)]);
        CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBe(expected: [(money, 25)]);
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root,
                id: CampSafetyTests.Owner, x: 30_000));
        Open(session: session, pileId: TestPile, sequence: 1);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Stage == 1);
        Returning(session: session).ShouldBe(expected: [money]);
        CampHuntTests.Pile(session: session, pileId: OtherPile).ShouldBe(expected: [(boots, 1)]);
        PersonalKept();
        Reach(offset: 3000).ShouldBe(expected: (1, "Equipment"));
        Reach(offset: 3001).ShouldBe(expected: (0, "Ground"));
    }

    /// <summary>R15 empty: no loot, no room, vanished reservations, night and plain sessions change nothing.</summary>
    [Fact]
    public void Phase07_E098_NothingToHaulChangesNothing()
    {
        FoundationSession session = CampHuntTests.Hunting();
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.AtFire(session: session);
        CampHuntTests.AddPile(session: session, pileId: TestPile, x: 30_000);
        ImmutableArray<CampActivity> before = CampHuntTests.Root(session: session).Camp.People
                .Activities;
        for (int step = 0; step < 3; step++)
        {
            CampHuntTests.Stepped(session: session);
            CampPeopleState people = CampHuntTests.Root(session: session).Camp.People;
            people.Activities.ShouldBe(expected: before);
            (people.Intents.IsEmpty, people.Reservations.IsEmpty).ShouldBe(expected: (true, true));
        }

        CampHuntTests.Stepped(session: session, elapsed: 180_000);
        CampHuntTests.Root(session: session).World.Anchors.ShouldNotContain(elementPredicate: anchor =>
                CampSafetyTests.Same(left: anchor.Id, right: TestPile));
        FoundationSession full = Started(x: 10_000);
        _ = CampReservesTests.Carry(session: full, survivorId: Worker, definitionId: Berry, quantity: 60);
        _ = Pile(session: full, pileId: TestPile, x: 30_000, items: [(Money, 1)]);
        CampHuntTests.Stepped(session: full);
        CampHuntTests.Reservations(session: full).ShouldBeEmpty();
        Threshold(money: 100).ShouldBe(expected: 0);
        Vanished();
        FoundationSession night = CampHuntTests.Hunting();
        CampSafetyTests.StepTo(session: night, elapsed: 600_500);
        Hauler(session: night, survivorId: Worker, x: 0);
        CampHuntTests.Park(session: night, keep: Worker);
        _ = Pile(session: night, pileId: TestPile, x: 5000, items: [(Money, 25)]);
        CampHuntTests.Stepped(session: night);
        CampHuntTests.Activity(session: night, survivorId: Worker).Kind
                .ShouldNotBe(expected: CampActivityKind.Hauling);
        CampHuntTests.Reservations(session: night).ShouldBeEmpty();
        PlainPile();
    }

    /// <summary>R15 ordering: DT-07 categories, sources, pockets before garments, deciders and deposits.</summary>
    [Fact]
    public void Phase07_E099_CategoriesSourcesAndDecidersFollowOrder()
    {
        (long[] ids, long[] cargo) = Categories(backpack: true);
        cargo.ShouldBe(expected: [ids[6], ids[5], ids[4], ids[3], ids[2], ids[1], ids[0]]);
        (long[] outfit, long[] taken) = Categories(backpack: false);
        taken.ShouldNotContain(expected: outfit[4]);
        taken.ShouldContain(expected: outfit[3]);
        taken.ShouldContain(expected: outfit[2]);
        Chosen(piles: [("b.clothes", 20_000, Boots), ("c.money", 40_000, Money)]).ShouldBe(expected: "c.money");
        Chosen(piles: [("z.near", 20_000, Money), ("a.far", 40_000, Money)]).ShouldBe(expected: "z.near");
        Chosen(piles: [("b.tie", 30_000, Money), ("a.tie", -10_000, Money)]).ShouldBe(expected: "a.tie");
        Pocketed();
        FoundationSession pair = Started(x: 0);
        Hauler(session: pair, survivorId: Third, x: 25_000);
        CampHuntTests.Park(session: pair, keep: [Worker, Third]);
        long money = Pile(session: pair, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: pair);
        CampHuntTests.Reservations(session: pair).ShouldBe(expected: [(money, Worker, 25)]);
        HunterPriority();
        DepositOrder();
    }

    /// <summary>R15 precision: exact weights, full quantities, partial merges and the loaded walking speed.</summary>
    [Fact]
    public void Phase07_E100_WeightsQuantitiesAndSpeedAreExact()
    {
        FoundationSession session = Started(x: 30_000);
        decimal before = Load(session: session, survivorId: Worker);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 37)])[0];
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Reservations(session: session).ShouldBe(expected: [(money, Worker, 37)]);
        CampHuntTests.Stepped(session: session);
        Returning(session: session).ShouldBe(expected: [money]);
        Load(session: session, survivorId: Worker).ShouldBe(expected: before + 0.037m);
        MergedRemainder(freeCell: true);
        MergedRemainder(freeCell: false);
        Overloaded();
    }

    /// <summary>R15 idempotency: pickups, interruptions, deaths and restores each move an item exactly once.</summary>
    [Fact]
    public void Phase07_E101_PickupsDeathsAndRestoresApplyOnce()
    {
        FoundationSession session = Started(x: 30_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: session);
        (long, string, int)[] reserved = CampHuntTests.Reservations(session: session);
        reserved.ShouldBe(expected: [(money, Worker, 25)]);
        session.Step(elapsedMilliseconds: 0);
        session.TryAcceptMotion(controller: CampSafetyTests.Control(), sequence: 1,
                input: new LocomotionInput(right: true)).accepted.ShouldBeTrue();
        CampHuntTests.Reservations(session: session).ShouldBe(expected: reserved);
        CampHuntTests.Place(session: session, itemId: money).ShouldBe(expected: "Ground");
        CampHuntTests.Activity(session: session, survivorId: Worker).Cargo.ShouldBeEmpty();
        TwinTrip(returning: false);
        TwinTrip(returning: true);
        InterruptedTrip();
        CarrierDeath();
        FoundationSession kept = Started(x: 10_000);
        long stack = Pile(session: kept, pileId: TestPile, x: 40_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: kept);
        CampHuntTests.Stepped(session: kept, elapsed: 181_000);
        CampHuntTests.Root(session: kept).World.Anchors.ShouldContain(elementPredicate: anchor =>
                CampSafetyTests.Same(left: anchor.Id, right: TestPile));
        CampHuntTests.Pile(session: kept, pileId: TestPile).ShouldBe(expected: [(stack, 25)]);
    }

    /// <summary>R15 concurrency: competing haulers, players and Respawn leases converge in one host order.</summary>
    [Fact]
    public void Phase07_E102_CompetingActorsConvergeInHostOrder()
    {
        FoundationSession pair = Started(x: 10_000);
        Hauler(session: pair, survivorId: Third, x: 10_000);
        CampHuntTests.Park(session: pair, keep: [Worker, Third]);
        long money = Pile(session: pair, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: pair);
        CampHuntTests.Reservations(session: pair).ShouldBe(expected: [(money, Worker, 25)]);
        CampHuntTests.Activity(session: pair, survivorId: Third).Kind
                .ShouldNotBe(expected: CampActivityKind.Hauling);
        PlayerFirst();
        Leased(afterPickup: false);
        Leased(afterPickup: true);
        FoundationSession disjoint = Started(x: 30_000);
        Hauler(session: disjoint, survivorId: Third, x: 30_000);
        CampHuntTests.Park(session: disjoint, keep: [Worker, Third]);
        long[] ids = Pile(session: disjoint, pileId: TestPile, x: 30_000, items: [(Money, 25), (Arrow, 10)]);
        CampHuntTests.Record(session: disjoint, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(ids[0], 25)]);
        CampHuntTests.Record(session: disjoint, survivorId: Third, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(ids[1], 10)]);
        CampHuntTests.Stepped(session: disjoint);
        Returning(session: disjoint).ShouldBe(expected: [ids[0]]);
        Returning(session: disjoint, survivorId: Third).ShouldBe(expected: [ids[1]]);
        CampHuntTests.Pile(session: disjoint, pileId: TestPile).ShouldBeEmpty();
    }

    /// <summary>A hauler that starts eating loses its pile reservations at the publish; stash claims stay.</summary>
    [Fact]
    public void HaulOrphan_OtherActivity_ReleasesLootReservations()
    {
        FoundationSession session = Started(x: 10_000);
        _ = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Berry, quantity: 3);
        long cargo = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Money, quantity: 5);
        long money = Pile(session: session, pileId: TestPile, x: 40_000, items: [(Money, 25)])[0];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, cargo: [cargo], reserved: [(money, 25)]);
        session.TryUpdateVitals(survivorId: Worker, health: 100, stamina: 10).ShouldBeTrue();
        CampHuntTests.Stepped(session: session);
        CampActivity eating = CampHuntTests.Activity(session: session, survivorId: Worker);
        eating.Kind.ShouldBeOneOf(expected: [CampActivityKind.Eating, CampActivityKind.Idle]);
        eating.Cargo.Single().ShouldBe(expected: cargo);
        RunCampSupplies.ReserveFood(inventory: session.Inventory, definitions: session.Definitions, survivorId: Worker,
                cargo: [cargo]).ShouldBe(expected: 2);
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        FoundationSession clearing = CampSafetyTests.Camp();
        (_, long stash) = CampSafetyTests.SeedWorker(session: clearing, x: 30_000);
        RunPublication root = CampHuntTests.Root(session: clearing);
        RunCampPeople.Reconcile(state: root.Camp.People, population: root.Population, inventory: root.Inventory,
                world: root.World).ShouldBeSameAs(expected: root.Camp.People);
        root.Camp.People.Reservations.Single().ItemId.ShouldBe(expected: stash);
    }

    /// <summary>Danger, nightfall and warriors gate hauling: no target near a stand-in, retreats keep cargo.</summary>
    [Fact]
    public void HaulSafety_DangerNightAndWarriors_GateRealHauling()
    {
        Guarded(standIn: 42_000).ShouldBeNull();
        Guarded(standIn: 42_001).ShouldBe(expected: TestPile);
        Nightfall(role: "unassigned").ShouldBe(expected: CampActivityKind.Retreating);
        Nightfall(role: "warrior-archer").ShouldNotBe(expected: CampActivityKind.Hauling);
        FoundationSession session = Started(x: 30_000, role: "warrior-archer");
        Archer(session: session);
        long money = Pile(session: session, pileId: TestPile, x: 60_000, items: [(Money, 25)])[0];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(money, 25)]);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: 35_000);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: CampActivityKind.Defending);
        CampSafetyTests.Events(session: session).ShouldNotContain(elementPredicate: row =>
                CampSafetyTests.Same(left: CampSafetyTests.Kind(row: row), right: "InterruptedDanger"));
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
    }

    /// <summary>
    /// The 07-27 hauling row's corpse: the local survivor killed by the camp ranged stand-in 27 u west of the fire
    /// with its shirt, trousers, boots and money. The haulers carry every item to the stash exactly once and mint
    /// nothing; an item may arrive nested in a hauled garment (the boots ride in the shirt's pocket), so a census
    /// must open every stash page's containers.
    /// </summary>
    [Fact]
    public void HaulCorpse_EquippedBoots_EveryItemReachesTheStash()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                secret: "camp", read: SurvivorsLoadTests.Resource, fixture: "camp");
        session.Step(elapsedMilliseconds: 1000);
        string owner = RunCombatFixture.Owner;
        CampRecruitTests.Place(session: session, id: owner, position: -27_000);
        long money = CampReservesTests.Carry(session: session, survivorId: owner, definitionId: Money,
                quantity: 25);
        long boots = session.Inventory.Equipped(survivorId: owner, slot: "boots").ShouldNotBeNull().Id;
        long[] corpse = [.. session.Inventory.CarriedBy(survivorId: owner).Select(selector: item => item.Id).Order()];
        corpse.ShouldContain(expected: money);
        (long next, int count) = (session.Inventory.NextItemId, session.Inventory.Items.Length);
        long interval = decimal.ToInt64(d: session.Definitions.Combat.Weapons["IT-07"].Interval);
        for (long sequence = 1; sequence <= 10
                && CampHuntTests.Survivor(session: session, survivorId: owner).Health > 0; sequence++)
        {
            session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                    key: (owner, 1, sequence), kind: "fixture-attack", request: JsonSerializer.SerializeToElement(
                            value: new { Target = RunCombatFixture.CampRanged })).status
                    .ShouldBe(expected: "Accepted");
            session.Step(elapsedMilliseconds: interval);
        }

        for (int step = 0; step < 120 && !Delivered(session: session, items: corpse); step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Delivered(session: session, items: corpse).ShouldBeTrue();
        corpse.ShouldAllBe(elementPredicate: id =>
                session.Inventory.Items.Count(predicate: item => item.Id == id) == 1);
        session.Inventory.PathTo(itemId: boots).ShouldNotBeNull().Root.ShouldBeOfType<StashCell>();
        (session.Inventory.NextItemId, session.Inventory.Items.Length).ShouldBe(expected: (next, count));
    }

    /// <summary>
    /// The walk to the fire ends: an unemployed survivor on its way there reaches it, becomes idle and hauls the next
    /// pile to the stash.
    /// </summary>
    [Fact]
    public void HaulAfterReturning_UnemployedSurvivor_HaulsAgain()
    {
        FoundationSession session = Started(x: 20_000);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: CampActivityKind.Returning);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Kind == CampActivityKind.Idle, limit: 10);
        RunCampSupplies.AtStash(world: CampHuntTests.Root(session: session).World,
                survivor: CampHuntTests.Survivor(session: session)).ShouldBeTrue();
        _ = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)]);
        int coins = Stored(session: session, definitionId: Money);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.ExpectRow(session: session, kind: "Hauling", target: TestPile);
        CampHuntTests.Until(session: session, done: () => Stored(session: session, definitionId: Money)
                == coins + 25, limit: 60);
    }

    internal const string Worker = CampSafetyTests.Worker;
    internal const string Third = "survivor-03";
    internal const string TestPile = "test.pile";
    internal const string Money = "IT-01";
    internal const string Arrow = "IT-02";
    internal const string Boots = "IT-17";
    internal const string Berry = "IT-08";
    internal const string Meat = "IT-10";
    internal const string OtherPile = "test.pile.b";
    internal const string TestCorpse = "test.corpse";

    /// <summary>
    /// Adds a Pile anchor at x and mints each (definition, quantity) entry into it in the given order; returns the
    /// first item ID of each entry.
    /// </summary>
    internal static long[] Pile(FoundationSession session, string pileId, long x,
            params (string definitionId, int quantity)[] items)
    {
        CampHuntTests.AddPile(session: session, pileId: pileId, x: x);
        List<long> ids = [];
        foreach ((string definitionId, int quantity) in items)
        {
            ids.Add(item: session.Inventory.NextItemId);
            session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                    definition: definitions.Items[definitionId], quantity: quantity,
                    location: new Ground(pileId: pileId))).ShouldBeTrue(customMessage: definitionId);
        }

        return [.. ids];
    }

    /// <summary>Moves the survivor to x with the given role.</summary>
    internal static void Hauler(FoundationSession session, string survivorId, decimal x, string role = "unassigned")
    {
        CampReservesTests.Place(session: session, survivorId: survivorId, x: x, role: role);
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
        ItemDefinition rule = session.Definitions.Items[definitionId];
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: rule.MaximumCondition, location: RunItemTransfer.Container(
                        definition: rule, containerId: containerId, x: 0, y: 0), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item.Id;
    }

    /// <summary>Is true when every item lies at some depth of the stash and no NPC is still hauling.</summary>
    private static bool Delivered(FoundationSession session, long[] items)
    {
        return items.All(predicate: id => RunCampLoot.Root(inventory: session.Inventory, itemId: id)
                is StashCell) && !CampHuntTests.Root(session: session).Camp.People.Activities.Any(
                        predicate: row => row.Kind == CampActivityKind.Hauling);
    }

    /// <summary>Rejects one snapshot edit with the named people problem, keeping the publication and capture.</summary>
    private static void Reject(FoundationSession session, byte[] baseline, string problem, Action<JsonObject> edit)
    {
        CampWildlifeTests.Reject(session: session, baseline: baseline, edit: edit)
                .ShouldContain(expected: "RUN_SNAPSHOT_CAMP_" + problem);
    }

    private static JsonArray Reservations(JsonObject root)
    {
        return CampSafetyTests.People(root: root, name: "Reservations");
    }

    private static JsonObject Row(JsonObject root, string survivorId)
    {
        return CampSafetyTests.Activities(root: root).Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => CampSafetyTests.Same(left: row["SurvivorId"].ShouldNotBeNull()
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
    /// Seeds a warrior-archer Guarding with TargetId null at x (its post is the left side of the refuge) with a bow,
    /// arrows and DecidedAt now, beside a money pile 10 u from the post; returns its activity after one Step.
    /// </summary>
    private static CampActivityKind Guard(decimal x)
    {
        FoundationSession session = CampHuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: x, role: "warrior-archer");
        CampHuntTests.Park(session: session, keep: Worker);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: Worker);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Arrow, slot: "right-hand", owner: Worker, quantity: 30);
        _ = Pile(session: session, pileId: TestPile, x: CampRolesTests.LeftRefuge + 10_000,
                items: [(Money, 25)]);
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Guarding,
                target: null, decidedAt: CampHuntTests.Root(session: session).ElapsedMilliseconds);
        CampHuntTests.Stepped(session: session);
        return CampHuntTests.Activity(session: session, survivorId: Worker).Kind;
    }

    /// <summary>Starts a hunting camp with survivor-02 at x in the role and every other NPC parked.</summary>
    private static FoundationSession Started(decimal x, string role = "unassigned")
    {
        FoundationSession session = CampHuntTests.Hunting();
        Hauler(session: session, survivorId: Worker, x: x, role: role);
        CampHuntTests.Park(session: session, keep: Worker);
        return session;
    }

    /// <summary>
    /// Loads survivor-02 with a field backpack, 31 meat units and the given money units (15.9 kg plus 0.001 kg per
    /// coin); returns the reservations it takes for a 1-coin pile after one Step.
    /// </summary>
    private static int Threshold(int money)
    {
        FoundationSession session = Started(x: 10_000);
        Heavy(session: session, money: money);
        Load(session: session, survivorId: Worker).ShouldBe(expected: 15.9m + (money * 0.001m));
        _ = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 1)]);
        CampHuntTests.Stepped(session: session);
        return CampHuntTests.Reservations(session: session).Length;
    }

    private static void Heavy(FoundationSession session, int money)
    {
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: "IT-24");
        _ = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Meat, quantity: 31);
        _ = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Money, quantity: money);
    }

    /// <summary>Asserts a Stage 1 Hauling record toward the stash and returns its cargo.</summary>
    private static long[] Returning(FoundationSession session, string survivorId = Worker)
    {
        CampActivity activity = CampHuntTests.Activity(session: session, survivorId: survivorId);
        (activity.Kind, activity.TargetId, activity.Stage).ShouldBe(expected: (CampActivityKind.Hauling,
                RunWorld.StashId, 1));
        return [.. activity.Cargo];
    }

    /// <summary>Opens the pile for the local player through the item actions.</summary>
    private static void Open(FoundationSession session, string pileId, long sequence)
    {
        session.ItemActions.Submit(controller: CampSafetyTests.Control(), sequence: sequence,
                request: new SelectTargetRequest(target: new ExternalAccessTarget(kind: WorldAccess.Pile,
                        id: pileId))).Status.ShouldBe(expected: ItemActionStatus.Ready);
    }

    /// <summary>A hunter hauling arrows and money keeps role, gear and own stacks; the stash gains cargo.</summary>
    private static void PersonalKept()
    {
        FoundationSession session = CampHuntTests.Hunting();
        long bow = CampHuntTests.Hunter(session: session, survivorId: Worker, x: 10_000, arrows: 29);
        CampHuntTests.Park(session: session, keep: Worker);
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: "IT-23");
        long hand = session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id;
        long reserve = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Arrow,
                quantity: 10);
        long coins = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Money, quantity: 5);
        (long id, int quantity)[] own = [.. session.Inventory.CarriedBy(survivorId: Worker)
                .Select(selector: item => (item.Id, item.Quantity)).Order()];
        _ = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Arrow, 5), (Money, 25)]);
        (int quiver, int purse) = (Stored(session: session, definitionId: Arrow),
                Stored(session: session, definitionId: Money));
        CampHuntTests.Until(session: session, done: () => Stored(session: session, definitionId: Money) != purse);
        (Stored(session: session, definitionId: Arrow), Stored(session: session, definitionId: Money))
                .ShouldBe(expected: (quiver + 5, purse + 25));
        session.Inventory.CarriedBy(survivorId: Worker).Select(selector: item => (item.Id, item.Quantity)).Order()
                .ShouldBe(expected: own);
        (session.Inventory.Find(itemId: hand).ShouldNotBeNull().Quantity, own.Any(predicate: row => row.id == bow),
                own.Any(predicate: row => row.id == reserve), own.Any(predicate: row => row.id == coins))
                .ShouldBe(expected: (29, true, true, true));
        CampHuntTests.Survivor(session: session).Role.ShouldBe(expected: "hunter");
    }

    /// <summary>Returns the stage and the money's place after one Step of a Stage 0 hauler offset by x.</summary>
    private static (int stage, string place) Reach(long offset)
    {
        FoundationSession session = Started(x: 30_000 - offset);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(money, 25)]);
        CampHuntTests.Stepped(session: session);
        return (CampHuntTests.Activity(session: session, survivorId: Worker).Stage,
                CampHuntTests.Place(session: session, itemId: money));
    }

    /// <summary>A Stage 0 hauler whose reserved item left its source picks nothing and idles empty.</summary>
    private static void Vanished()
    {
        FoundationSession session = Started(x: 10_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, reserved: [(money, 25)]);
        session.TryEditInventory(edit: (inventory, definitions, _) => RunCombatRefill.FreeCarriedCell(
                inventory: inventory, definitions: definitions, survivorId: CampSafetyTests.Owner, itemId: money)
                is { } cell ? RunItemTransfer.Move(inventory: inventory, expected: inventory.PathTo(itemId: money),
                        destination: cell) : null).ShouldBeTrue();
        int purse = Stored(session: session, definitionId: Money);
        CampHuntTests.Stepped(session: session);
        CampActivity idle = CampHuntTests.Activity(session: session, survivorId: Worker);
        (idle.Kind, idle.Cargo.IsEmpty).ShouldBe(expected: (CampActivityKind.Idle, true));
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        Stored(session: session, definitionId: Money).ShouldBe(expected: purse);
        session.Inventory.PathTo(itemId: money).ShouldNotBeNull().IsCarriedBy(survivorId: CampSafetyTests.Owner)
                .ShouldBeTrue();
    }

    /// <summary>A plain session's idle NPCs never reserve or haul from a pile.</summary>
    private static void PlainPile()
    {
        FoundationSession plain = CampSafetyTests.Plain();
        long money = Pile(session: plain, pileId: TestPile, x: -9000, items: [(Money, 25)])[0];
        for (int step = 0; step < 3; step++)
        {
            CampHuntTests.Stepped(session: plain);
            CampHuntTests.Reservations(session: plain).ShouldBeEmpty();
            CampHuntTests.Pile(session: plain, pileId: TestPile).ShouldBe(expected: [(money, 25)]);
        }
    }

    /// <summary>
    /// Hauls a seven-category pile minted in reverse priority (knife broken to Condition 0) with or without a small
    /// backpack; returns the minted IDs and the cargo of the trip.
    /// </summary>
    private static (long[] ids, long[] cargo) Categories(bool backpack)
    {
        FoundationSession session = Started(x: 30_000);
        if (backpack)
        {
            _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                    definitionId: "IT-23");
        }

        (string, int)[] reversed = [("IT-03", 1), ("IT-16", 1), ("IT-22", 1), (Berry, 1), ("IT-04", 1), (Arrow, 1),
            (Money, 1)];
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: reversed);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.Find(itemId: ids[0]) is { } knife
                ? inventory.WithItems(items: inventory.Items.Replace(oldValue: knife, newValue: knife with
                {
                    Condition = 0,
                })) : null).ShouldBeTrue();
        RunCampLoot.Category(definitions: session.Definitions, item: session.Inventory.Find(itemId: ids[0])
                .ShouldNotBeNull()).ShouldBe(expected: "broken-gear");
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Stage == 1);
        long[] cargo = Returning(session: session);
        cargo.Select(selector: id => RunCampLoot.Rank(definitions: session.Definitions,
                item: session.Inventory.Find(itemId: id).ShouldNotBeNull())).ShouldBeInOrder();
        return (ids, cargo);
    }

    /// <summary>Returns the source a hauler at +10 000 targets after one Step among the given one-item piles.</summary>
    private static string? Chosen(params (string id, long x, string item)[] piles)
    {
        FoundationSession session = Started(x: 10_000);
        foreach ((string id, long x, string item) in piles)
        {
            _ = Pile(session: session, pileId: id, x: x, items: [(item, 1)]);
        }

        CampHuntTests.Stepped(session: session);
        return CampHuntTests.Activity(session: session, survivorId: Worker).TargetId;
    }

    /// <summary>Money in a corpse's worn trousers pocket is taken before the trousers themselves.</summary>
    private static void Pocketed()
    {
        FoundationSession session = Started(x: 30_000);
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: "IT-23");
        RunWorld world = CampHuntTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: world.Anchors.Add(item: new WorldAnchor(
                id: TestCorpse, contact: new WorldPoint(x: 30_000, y: world.Origin.Y + world.GroundContactSubunits),
                kind: WorldAccess.Corpse)))).ShouldBeTrue();
        long trousers = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                definition: definitions.Items["IT-12"], quantity: 1,
                location: new CorpseEquipment(corpseId: TestCorpse, slot: "legs"))).ShouldBeTrue();
        long money = Pocket(session: session, containerId: trousers, definitionId: Money, quantity: 10);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Stage == 1);
        Returning(session: session).ShouldBe(expected: [money, trousers]);
    }

    /// <summary>A hunter hunts a huntable rabbit before hauling, hauls without one and finishes a haul first.</summary>
    private static void HunterPriority()
    {
        foreach (bool rabbit in new[] { true, false })
        {
            FoundationSession session = CampHuntTests.Hunting();
            _ = CampHuntTests.Hunter(session: session, survivorId: Worker, x: 10_000);
            CampHuntTests.Park(session: session, keep: Worker);
            _ = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)]);
            if (rabbit)
            {
                _ = CampHuntTests.Animal(session: session, id: CampHuntTests.Rabbit, species: "rabbit",
                        x: 40_000);
            }

            CampHuntTests.Stepped(session: session);
            CampHuntTests.Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: rabbit
                    ? CampActivityKind.Hunting : CampActivityKind.Hauling);
            if (!rabbit)
            {
                _ = CampHuntTests.Animal(session: session, id: CampHuntTests.Rabbit, species: "rabbit",
                        x: 40_000);
                CampHuntTests.Stepped(session: session);
                CampHuntTests.Activity(session: session, survivorId: Worker).Kind
                        .ShouldBe(expected: CampActivityKind.Hauling);
            }
        }
    }

    /// <summary>Delivered cargo enters the stash in ascending item ID, so lower IDs take earlier free cells.</summary>
    private static void DepositOrder()
    {
        FoundationSession session = Started(x: 10_000);
        _ = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Berry, quantity: 3);
        (string, int)[] items = [("IT-16", 1), (Berry, 1), (Money, 1)];
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: items);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Stage == 1);
        Returning(session: session).ShouldBe(expected: [ids[2], ids[1], ids[0]]);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Kind == CampActivityKind.Idle);
        ids.Select(selector: id => session.Inventory.Find(itemId: id).ShouldNotBeNull().Location
                .ShouldBeOfType<StashCell>()).Select(selector: cell => (cell.Page, cell.Y, cell.X))
                .ShouldBeInOrder();
    }

    /// <summary>
    /// A 3-meat stack merges 1 unit into the hauler's 4-meat cargo stack; the 2-unit remainder moves whole into a
    /// free cell, or without one stays at the source under its ID with the reservation released.
    /// </summary>
    private static void MergedRemainder(bool freeCell)
    {
        FoundationSession session = Started(x: 30_000);
        long stack = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Meat, quantity: 4);
        if (!freeCell)
        {
            _ = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Berry, quantity: 40);
        }

        long meat = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Meat, 3)])[0];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, cargo: [stack], reserved: [(meat, 3)]);
        CampHuntTests.Stepped(session: session);
        session.Inventory.Find(itemId: stack).ShouldNotBeNull().Quantity.ShouldBe(expected: 5);
        session.Inventory.Find(itemId: meat).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        Returning(session: session).ShouldBe(expected: freeCell ? [stack, meat] : [stack]);
        CampHuntTests.Place(session: session, itemId: meat).ShouldBe(expected: freeCell ? "Equipment" : "Ground");
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
    }

    /// <summary>A hauler above the soft load returns at exactly 3 000 times its live load speed per Step.</summary>
    private static void Overloaded()
    {
        FoundationSession session = Started(x: 30_000);
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: "IT-24");
        _ = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Meat, quantity: 50);
        long[] cargo = [.. session.Inventory.CarriedBy(survivorId: Worker).Where(predicate: item =>
                CampSafetyTests.Same(left: item.DefinitionId, right: Meat)).Select(selector: item => item.Id)];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: RunWorld.StashId, stage: 1, cargo: cargo);
        CampHuntTests.Stepped(session: session);
        decimal speed = RunLocomotion.Load(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: Worker).Speed;
        speed.ShouldBeLessThan(expected: 1);
        decimal x = CampSafetyTests.Position(session: session, id: Worker);
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Position(session: session, id: Worker).ShouldBe(expected: x - (3000 * speed));
    }

    /// <summary>A capture at Stage 0 or 1 restores byte-identically and replays like its unrestored twin.</summary>
    private static void TwinTrip(bool returning)
    {
        FoundationSession session = Started(x: 10_000);
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25), (Arrow, 10)]);
        CampHuntTests.Stepped(session: session);
        if (returning)
        {
            CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                    survivorId: Worker).Stage == 1);
        }

        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampHuntTests.Hunting();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        Trace(session: restored, ids: ids).ShouldBe(expected: Trace(session: session, ids: ids));
    }

    /// <summary>Steps until survivor-02 is Idle, listing per Step its record and where each item lies.</summary>
    private static List<string> Trace(FoundationSession session, long[] ids)
    {
        List<string> rows = [];
        do
        {
            CampHuntTests.Stepped(session: session);
            CampActivity activity = CampHuntTests.Activity(session: session, survivorId: Worker);
            string places = string.Join(separator: ",", values: ids.Select(selector: id =>
                    CampHuntTests.Place(session: session, itemId: id)));
            string elapsed = CampHuntTests.Root(session: session).ElapsedMilliseconds.ToString(
                    provider: CultureInfo.InvariantCulture);
            string cargo = string.Join(separator: ",", values: activity.Cargo);
            string?[] fields = [elapsed, activity.Kind.ToString(), activity.TargetId, cargo, places];
            rows.Add(item: string.Join(separator: "|", values: fields));
            rows.Count.ShouldBeLessThan(expected: 300);
        }
        while (CampHuntTests.Activity(session: session, survivorId: Worker).Kind
                != CampActivityKind.Idle);
        return rows;
    }

    /// <summary>
    /// Danger before the pickup releases the reservations; after the pickup it keeps the cargo, which reaches the
    /// stash exactly once while the source never regains it.
    /// </summary>
    private static void InterruptedTrip()
    {
        FoundationSession early = Started(x: 10_000);
        _ = Pile(session: early, pileId: TestPile, x: 30_000, items: [(Money, 25)]);
        CampHuntTests.Stepped(session: early);
        CampSafetyTests.Threat(session: early, id: "hostile-1", x: 20_000);
        CampHuntTests.Stepped(session: early);
        CampHuntTests.Activity(session: early, survivorId: Worker).Kind
                .ShouldBe(expected: CampActivityKind.Fleeing);
        CampHuntTests.Reservations(session: early).ShouldBeEmpty();
        FoundationSession session = Started(x: 10_000);
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25), (Arrow, 10)]);
        (long next, int purse, int quiver) = (session.Inventory.NextItemId, Stored(session: session,
                definitionId: Money), Stored(session: session, definitionId: Arrow));
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Stage == 1);
        CampSafetyTests.Threat(session: session, id: "hostile-1",
                x: CampSafetyTests.Position(session: session, id: Worker) + 5000);
        CampHuntTests.Stepped(session: session);
        CampActivity fled = CampHuntTests.Activity(session: session, survivorId: Worker);
        fled.Kind.ShouldBe(expected: CampActivityKind.Fleeing);
        fled.Cargo.Order().ShouldBe(expected: ids);
        CampHuntTests.Until(session: session, done: () => Stored(session: session, definitionId: Money) != purse);
        CampHuntTests.Stepped(session: session);
        (Stored(session: session, definitionId: Money), Stored(session: session, definitionId: Arrow))
                .ShouldBe(expected: (purse + 25, quiver + 10));
        CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBeEmpty();
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>A carrier killed after pickup leaves exactly its cargo on its corpse beside its belongings.</summary>
    private static void CarrierDeath()
    {
        FoundationSession session = Started(x: 10_000);
        long[] ids = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25), (Arrow, 10)]);
        CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                survivorId: Worker).Stage == 1);
        (long id, int quantity)[] carried = [.. session.Inventory.CarriedBy(survivorId: Worker)
                .Select(selector: item => (item.Id, item.Quantity)).Order()];
        CampSafetyTests.Threat(session: session, id: "killer",
                x: CampSafetyTests.Position(session: session, id: Worker) + 500);
        session.TryUpdateVitals(survivorId: Worker, health: 8, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        CampHuntTests.Stepped(session: session);
        string corpse = SurvivorsDeathTests.Loot(session: session).Deaths[Worker].CorpseId;
        for (int step = 0; step < 3; step++)
        {
            CampHuntTests.Pile(session: session, pileId: corpse).ShouldBe(expected: carried);
            ids.ShouldAllBe(elementPredicate: id => RunCampLoot.InSource(inventory: session.Inventory, itemId: id,
                    sourceId: corpse));
            CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBeEmpty();
            CampHuntTests.Stepped(session: session);
        }
    }

    /// <summary>A player who takes the reserved money first keeps it; the hauler finds it gone.</summary>
    private static void PlayerFirst()
    {
        FoundationSession session = Started(x: 10_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root,
                id: CampSafetyTests.Owner, x: 30_000));
        Open(session: session, pileId: TestPile, sequence: 1);
        ContainerCell cell = RunCombatRefill.FreeCarriedCell(inventory: session.Inventory,
                definitions: session.Definitions, survivorId: CampSafetyTests.Owner, itemId: money)
                .ShouldNotBeNull();
        session.ItemActions.Submit(controller: CampSafetyTests.Control(), sequence: 2, request: new PlaceItemRequest(
                expected: session.Inventory.PathTo(itemId: money).ShouldNotBeNull(), token: 1, destination: cell,
                container: session.Inventory.PathTo(itemId: cell.ContainerId))).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        long next = session.Inventory.NextItemId;
        CampHuntTests.Stepped(session: session);
        CampActivity idle = CampHuntTests.Activity(session: session, survivorId: Worker);
        (idle.Kind, idle.Cargo.IsEmpty).ShouldBe(expected: (CampActivityKind.Idle, true));
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        session.Inventory.PathTo(itemId: money).ShouldNotBeNull().IsCarriedBy(survivorId: CampSafetyTests.Owner)
                .ShouldBeTrue();
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>
    /// Leases the hauler through Respawn before or after its pickup Step: no reservation, intent or decision follows
    /// and the money stays in exactly one place.
    /// </summary>
    private static void Leased(bool afterPickup)
    {
        FoundationSession session = CampHuntTests.Pair();
        Hauler(session: session, survivorId: Worker, x: 10_000);
        long money = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)])[0];
        CampHuntTests.Stepped(session: session);
        if (afterPickup)
        {
            CampHuntTests.Until(session: session, done: () => CampHuntTests.Activity(session: session,
                    survivorId: Worker).Stage == 1);
        }

        CampHuntTests.Respawn(session: session);
        CampHuntTests.Root(session: session).Population.FindLease(bindingId: "local").ShouldNotBeNull().SurvivorId
                .ShouldBe(expected: Worker);
        CampActivity leased = CampHuntTests.Activity(session: session, survivorId: Worker);
        for (int step = 0; step < 3; step++)
        {
            CampHuntTests.Reservations(session: session).ShouldBeEmpty();
            CampSafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 0);
            CampHuntTests.Activity(session: session, survivorId: Worker).ShouldBe(expected: leased);
            CampHuntTests.Place(session: session, itemId: money).ShouldBe(expected: afterPickup ? "Equipment"
                    : "Ground");
            session.Inventory.Items.Count(predicate: item => item.Id == money).ShouldBe(expected: 1);
            CampHuntTests.Stepped(session: session);
        }
    }

    /// <summary>Returns the source targeted after one Step with a stand-in at x and a money pile at +30 000.</summary>
    private static string? Guarded(long standIn)
    {
        FoundationSession session = Started(x: 10_000);
        _ = Pile(session: session, pileId: TestPile, x: 30_000, items: [(Money, 25)]);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: standIn);
        CampHuntTests.Stepped(session: session);
        CampActivity activity = CampHuntTests.Activity(session: session, survivorId: Worker);
        return activity.Kind == CampActivityKind.Hauling ? activity.TargetId : null;
    }

    /// <summary>
    /// Steps an exterior Stage 0 hauler of the role into the Nightfall instant: its reservations are released and its
    /// cargo kept; returns the activity it then holds.
    /// </summary>
    private static CampActivityKind Nightfall(string role)
    {
        FoundationSession session = CampHuntTests.Hunting();
        CampSafetyTests.StepTo(session: session, elapsed: 597_000);
        Hauler(session: session, survivorId: Worker, x: 20_000, role: role);
        CampHuntTests.Park(session: session, keep: Worker);
        if (!RunCampSafety.IsCivilian(definitions: session.Definitions, role: role))
        {
            Archer(session: session);
        }

        long carried = CampReservesTests.Carry(session: session, survivorId: Worker, definitionId: Money,
                quantity: 5);
        long money = Pile(session: session, pileId: TestPile, x: 50_000, items: [(Money, 25)])[0];
        CampHuntTests.Record(session: session, survivorId: Worker, kind: CampActivityKind.Hauling,
                target: TestPile, cargo: [carried], reserved: [(money, 25)]);
        CampSafetyTests.StepTo(session: session, elapsed: 600_000);
        CampActivity activity = CampHuntTests.Activity(session: session, survivorId: Worker);
        activity.Cargo.ToArray().ShouldBe(expected: [carried]);
        CampHuntTests.Reservations(session: session).ShouldBeEmpty();
        CampHuntTests.Pile(session: session, pileId: TestPile).ShouldBe(expected: [(money, 25)]);
        return activity.Kind;
    }

    /// <summary>Gives survivor-02 a bow in its left hand and 30 arrows in its right.</summary>
    private static void Archer(FoundationSession session)
    {
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: Worker);
        _ = SurvivorsMeleeTests.Equip(session: session, id: Arrow, slot: "right-hand", owner: Worker, quantity: 30);
    }
}
