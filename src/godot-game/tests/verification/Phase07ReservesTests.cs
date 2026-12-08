using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves NPC food and arrow reserves (NPC-05, R12): DT-08 meals with the 6 s NPC cooldown on the shared
/// FoodAvailableAt, calm stash top-ups, hunger and arrow trips, and edges E075 to E081.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07ReservesTests
{
    /// <summary>A hungry NPC eats its carried berries in place, waits exactly 6 s between bites, then idles.</summary>
    [Fact]
    public void UpkeepTracer_HungryNpc_EatsWithNpcCooldown()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        session.TryUpdateVitals(survivorId: Worker, health: 50, stamina: 100).ShouldBeTrue();
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 2);
        long next = session.Inventory.NextItemId;
        long start = Now(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Person(session: session, id: Worker).GetProperty(propertyName: "Activity").GetString()
                .ShouldBe(expected: "Eating");
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
        RunPopulation.Survivor fed = Survivor(session: session, id: Worker);
        fed.Health.ShouldBe(expected: 58m);
        fed.Stamina.ShouldBe(expected: 100m);
        fed.FoodAvailableAt.ShouldBe(expected: start + 7000m);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
            Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Eating);
            Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 0);
        }

        session.Step(elapsedMilliseconds: 999);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1);
        Now(session: session).ShouldBe(expected: start + 7000);
        session.Inventory.Find(itemId: berries).ShouldBeNull();
        Survivor(session: session, id: Worker).Health.ShouldBe(expected: 66m);
        Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>A controlled meal keeps the 2 s player cooldown; Prepare with 6 000 writes Now + 6 000.</summary>
    [Fact]
    public void UpkeepTracer_ControlledMeal_KeepsPlayerCooldown()
    {
        FoundationSession session = Start();
        long own = Carry(session: session, survivorId: Owner, definitionId: Berries, quantity: 1);
        long other = Carry(session: session, survivorId: Third, definitionId: Berries, quantity: 1);
        long now = Now(session: session);
        RunFood.Result result = session.ConsumeFood(controller: Control(), sequence: 1,
                request: new RunFood.Request(expected: session.Inventory.PathTo(itemId: own).ShouldNotBeNull()));
        result.Status.ShouldBe(expected: RunFood.Status.Consumed);
        Survivor(session: session, id: Owner).FoodAvailableAt.ShouldBe(expected: now + 2000m);
        FoundationSession.RunPublication root = Root(session: session);
        RunFood.Prepare(current: root, survivor: Phase07SafetyTests.Find(root: root, id: Third),
                request: new RunFood.Request(expected: root.Inventory.PathTo(itemId: other).ShouldNotBeNull()),
                inventory: out RunInventory? inventory, fed: out RunPopulation.Survivor? npc,
                cooldownMilliseconds: 6000).ShouldBe(expected: RunFood.Status.Consumed);
        inventory.ShouldNotBeNull().Find(itemId: other).ShouldBeNull();
        npc.ShouldNotBeNull().FoodAvailableAt.ShouldBe(expected: now + 6000m);
    }

    /// <summary>Plain sessions, the leased host and Hostile stand-ins are never fed by the policy.</summary>
    [Fact]
    public void UpkeepTracer_PlainLeasedHostile_NeverEat()
    {
        var plain = new FoundationSession(sessionId: SessionId, playerId: "host", actorId: "actor",
                world: RunWorld.Foundation);
        plain.Step(elapsedMilliseconds: 1000);
        plain.TryUpdateVitals(survivorId: Worker, health: 50, stamina: 100).ShouldBeTrue();
        long plainBerries = Carry(session: plain, survivorId: Worker, definitionId: Berries, quantity: 2);
        FoundationSession session = Start();
        session.TryUpdateVitals(survivorId: Owner, health: 50, stamina: 100).ShouldBeTrue();
        long hostBerries = Carry(session: session, survivorId: Owner, definitionId: Berries, quantity: 2);
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: 60_000, health: 10);
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.EquipNew(
                inventory: inventory, definitions: definitions, population: population, survivorId: "hostile-1",
                slot: "backpack", definitionId: "IT-23")).ShouldBeTrue();
        long hostileBerries = Carry(session: session, survivorId: "hostile-1", definitionId: Berries, quantity: 2);
        for (int step = 0; step < 10; step++)
        {
            plain.Step(elapsedMilliseconds: 1000);
            session.Step(elapsedMilliseconds: 1000);
        }

        plain.Inventory.Find(itemId: plainBerries).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        Root(session: plain).Camp.People.ActivityOf(survivorId: Worker).ShouldBeNull();
        session.Inventory.Find(itemId: hostBerries).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        session.Inventory.Find(itemId: hostileBerries).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        Survivor(session: session, id: "hostile-1").Health.ShouldBe(expected: 10m);
        Root(session: session).Camp.People.ActivityOf(survivorId: Owner).ShouldBeNull();
    }

    /// <summary>A fed NPC with carried berries gets no Eating record, and upkeep keeps every instance.</summary>
    [Fact]
    public void UpkeepTracer_FedNpc_KeepsItsActivity()
    {
        FoundationSession session = Start();
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 2);
        FoundationSession.RunPublication root = Root(session: session);
        RunCamp.Bundle acted = RunCampDuty.Upkeep.Act(root: root, interval: Interval(root: root));
        acted.Inventory.ShouldBeSameAs(expected: root.Inventory);
        acted.Population.ShouldBeSameAs(expected: root.Population);
        acted.Camp.ShouldBeSameAs(expected: root.Camp);
        RunCampPeople.Activity? before = root.Camp.People.ActivityOf(survivorId: Worker);
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Camp.People.ActivityOf(survivorId: Worker).ShouldBe(expected: before);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
    }

    /// <summary>A calm hunter at the stash gets exactly 3 food and 30 arrows from the lowest-ID stash stacks.</summary>
    [Fact]
    public void Restock_CalmNpcAtStash_TopsUpFoodAndArrows()
    {
        FoundationSession session = Start();
        _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        RunInventory.Item arrows = Lowest(session: session, definitionId: Arrows);
        RunInventory.Item berries = Lowest(session: session, definitionId: Berries);
        int food = StashFood(session: session);
        int quiver = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Arrows);
        AtStash(session: session, survivorId: Worker, role: "hunter");
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 1000);
        Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
        CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: 30);
        session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id
                .ShouldBe(expected: arrows.Id);
        session.Inventory.Find(itemId: berries.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: berries.Quantity - 3);
        StashFood(session: session).ShouldBe(expected: food - 3);
        RunStash.StashQuantity(inventory: session.Inventory, definitionId: Arrows).ShouldBe(expected: quiver - 30);
        session.Inventory.NextItemId.ShouldBe(expected: next + 1);
    }

    /// <summary>A hungry gatherer without food walks to the stash, takes 3 food when calm, eats and idles.</summary>
    [Fact]
    public void Restock_HungryWithoutFood_WalksToTheStash()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside, role: "gatherer");
        session.TryUpdateVitals(survivorId: Worker, health: 50, stamina: 100).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity trip = Activity(session: session, survivorId: Worker);
        trip.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.RestockingFood);
        trip.TargetId.ShouldBe(expected: RunWorld.StashId);
        Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 1);
        for (int step = 0; step < 30 && Food(session: session, survivorId: Worker) == 0; step++)
        {
            Activity(session: session, survivorId: Worker).Kind
                    .ShouldBe(expected: RunCampPeople.ActivityKind.RestockingFood);
            session.Step(elapsedMilliseconds: 1000);
        }

        Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
        Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        RunCampSupplies.AtStash(world: Root(session: session).World,
                survivor: Survivor(session: session, id: Worker)).ShouldBeTrue();
        int stocked = StashFood(session: session);
        decimal health = Survivor(session: session, id: Worker).Health;
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, survivorId: Worker).Kind.ShouldBeOneOf(RunCampPeople.ActivityKind.Eating,
                RunCampPeople.ActivityKind.Idle);
        Survivor(session: session, id: Worker).Health.ShouldBeGreaterThanOrEqualTo(expected: health + 8);
        StashFood(session: session).ShouldBe(expected: stocked - 1);
        Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
        for (int step = 0; step < 20 && Activity(session: session, survivorId: Worker).Kind
                == RunCampPeople.ActivityKind.Eating; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        RunCampSupplies.Hungry(survivor: Survivor(session: session, id: Worker), definitions: session.Definitions)
                .ShouldBeFalse();
    }

    /// <summary>An archer with a bow and no arrows walks to the stash; its hand fills first, then storage.</summary>
    [Fact]
    public void Restock_ArcherOutOfArrows_VisitsTheStash()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: 6000, role: "warrior-archer");
        _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        RunInventory.Item lowest = Lowest(session: session, definitionId: Arrows);
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.RestockingArrows);
        Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: -1);
        for (int step = 0; step < 20 && CarriedArrows(session: session, survivorId: Worker) == 0; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id
                .ShouldBe(expected: lowest.Id);
        CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: 60);
        Activity(session: session, survivorId: Worker).Kind.ShouldNotBe(
                expected: RunCampPeople.ActivityKind.RestockingArrows);
    }

    /// <summary>Restocking waits until both RestStartedAt and FlinchAt are 5 000 ms old.</summary>
    [Fact]
    public void Restock_RecentFight_WaitsFiveSeconds()
    {
        FoundationSession rested = Start();
        AtStash(session: rested, survivorId: Worker, role: "gatherer", restAge: 4998);
        rested.Step(elapsedMilliseconds: 1);
        Food(session: rested, survivorId: Worker).ShouldBe(expected: 0);
        rested.Step(elapsedMilliseconds: 1);
        Food(session: rested, survivorId: Worker).ShouldBe(expected: 3);
        FoundationSession flinched = Start();
        AtStash(session: flinched, survivorId: Worker, role: "gatherer", flinchAge: 4998);
        flinched.Step(elapsedMilliseconds: 1);
        Food(session: flinched, survivorId: Worker).ShouldBe(expected: 0);
        flinched.Step(elapsedMilliseconds: 1);
        Food(session: flinched, survivorId: Worker).ShouldBe(expected: 3);
    }

    /// <summary>A food trip whose stash food is withdrawn ends Idle without any transfer.</summary>
    [Fact]
    public void Restock_TripPurposeGone_EndsIdle()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside, role: "gatherer");
        session.TryUpdateVitals(survivorId: Worker, health: 50, stamina: 100).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.RestockingFood);
        Phase07RolesTests.Withdraw(session: session, definitions: session.Definitions.Food.Keys);
        ImmutableArray<RunInventory.Item> carried = session.Inventory.CarriedBy(survivorId: Worker);
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 0);
        session.Inventory.CarriedBy(survivorId: Worker).ShouldBe(expected: carried);
    }

    /// <summary>
    /// A fresh authored start stepped 30 s changes no stash item: the opening NPCs walk to the fire (D-25) and end
    /// Idle there with no camp intent and no restock or equipment record, taking nothing from the stash (D-26).
    /// </summary>
    [Fact]
    public void Restock_StartPosition_ChangesNothing()
    {
        FoundationSession session = Start();
        RunInventory.Item[] stash = Stashed(session: session);
        for (int step = 0; step < 30; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Stashed(session: session).ShouldBe(expected: stash);
        RunCampPeople.State people = Root(session: session).Camp.People;
        people.Activities.Select(selector: row => row.Kind).ShouldAllBe(
                elementPredicate: kind => kind == RunCampPeople.ActivityKind.Idle);
        people.Intents.ShouldBeEmpty();
    }

    /// <summary>
    /// The 07-27 gathering row's stimulus: a gatherer working its plant inside the camp keeps its safe rest through
    /// the camp ranged stand-in's hits from beyond 12 u and heals 2 HP/s, so after two 22-point hits it is above
    /// the 60 % threshold at the next step and gathers on; a third hit leaves it below, and it eats one harvested
    /// cargo berry in place with the 6 s NPC cooldown (NPC-05).
    /// </summary>
    [Fact]
    public void Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                read: Phase06LoadTests.Resource, fixture: "camp");
        session.Step(elapsedMilliseconds: 1000);
        Place(session: session, survivorId: Third, x: 0, role: "gatherer");
        for (int step = 0; step < 10 && !Working(activity: Activity(session: session, survivorId: Third)); step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        string plant = Activity(session: session, survivorId: Third).TargetId.ShouldNotBeNull();
        int stock = PlantStock(session: session, plantId: plant);
        Shot(session: session, sequence: 1);
        Shot(session: session, sequence: 2);
        RunPopulation.Survivor twice = Survivor(session: session, id: Third);
        (twice.Health > 60, twice.Health < 78, twice.RestStartedAt.HasValue).ShouldBe(expected: (true, true, true));
        Activity(session: session, survivorId: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Gathering);
        Shot(session: session, sequence: 3);
        RunCampPeople.Activity meal = Activity(session: session, survivorId: Third);
        meal.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Eating);
        RunPopulation.Survivor fed = Survivor(session: session, id: Third);
        fed.Health.ShouldBeLessThanOrEqualTo(expected: 60m);
        fed.FoodAvailableAt.ShouldBe(expected: Now(session: session) + 6000m);
        long berry = long.Parse(s: meal.TargetId.ShouldNotBeNull(), provider: CultureInfo.InvariantCulture);
        meal.Cargo.ShouldContain(expected: berry);
        int carried = session.Inventory.Find(itemId: berry).ShouldNotBeNull().Quantity;
        (stock - PlantStock(session: session, plantId: plant)).ShouldBe(expected: carried + 1);
        for (int step = 0; step < 10 && Activity(session: session, survivorId: Third).Kind
                == RunCampPeople.ActivityKind.Eating; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Survivor(session: session, id: Third).FoodAvailableAt.ShouldBe(expected: fed.FoodAvailableAt);
        RunCampSupplies.Hungry(survivor: Survivor(session: session, id: Third), definitions: session.Definitions)
                .ShouldBeFalse();
    }

    /// <summary>E075: thresholds, the 6 s cooldown, the reserve targets and the 5 s calm are inclusive.</summary>
    [Fact]
    public void Phase07_E075_ThresholdsCooldownReservesAndCalmAreInclusive()
    {
        EatsAt(health: 60, stamina: 100).ShouldBeTrue();
        EatsAt(health: 60.001m, stamina: 100).ShouldBeFalse();
        EatsAt(health: 100, stamina: 30).ShouldBeTrue();
        CooldownEdge();
        ReservesReachTargets();
        FoundationSession session = Start();
        AtStash(session: session, survivorId: Worker, role: "gatherer", restAge: 4998);
        session.Step(elapsedMilliseconds: 1);
        Food(session: session, survivorId: Worker).ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1);
        Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
    }

    /// <summary>E076: either threshold, role-derived arrow targets, the two cooldowns and 12 u split exactly.</summary>
    [Fact]
    public void Phase07_E076_NeighbourRolesAndTimersSplitAtTheirLimits()
    {
        EatsAt(health: 61, stamina: 30).ShouldBeTrue();
        RunDefinitions definitions = RunDefinitions.Default;
        RunCampSupplies.ArrowTarget(definitions: definitions, role: "hunter").ShouldBe(expected: 30);
        RunCampSupplies.ArrowTarget(definitions: definitions, role: "warrior-archer").ShouldBe(expected: 60);
        RunCampSupplies.ArrowTarget(definitions: definitions, role: "melee-warrior").ShouldBe(expected: 0);
        RunCampSupplies.ArrowTarget(definitions: definitions, role: "gatherer").ShouldBe(expected: 0);
        foreach (string role in new[] { "melee-warrior", "gatherer" })
        {
            FoundationSession session = Start();
            AtStash(session: session, survivorId: Worker, role: role);
            session.Step(elapsedMilliseconds: 1000);
            Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
            CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: 0);
        }

        TwoCooldowns();
        ClearanceAtTheStash(standIn: 12_001).ShouldBeTrue();
        ClearanceAtTheStash(standIn: 12_000).ShouldBeFalse();
        FoundationSession hit = Start();
        AtStash(session: hit, survivorId: Worker, role: "gatherer", flinchAge: 0);
        hit.Step(elapsedMilliseconds: 4999);
        Food(session: hit, survivorId: Worker).ShouldBe(expected: 0);
        hit.Step(elapsedMilliseconds: 1);
        Food(session: hit, survivorId: Worker).ShouldBe(expected: 3);
    }

    /// <summary>E077: no food, no stash stock, no arrows and no storage start nothing and delete nothing.</summary>
    [Fact]
    public void Phase07_E077_EmptyFoodArrowsAndStorageStayValid()
    {
        FoundationSession session = Start(stash: []);
        Phase07GatherTests.Barren(session: session);
        Place(session: session, survivorId: Worker, x: Outside, role: "gatherer");
        session.TryUpdateVitals(survivorId: Worker, health: 10, stamina: 100).ShouldBeTrue();
        Place(session: session, survivorId: Third, x: 6000, role: "hunter");
        _ = Wear(session: session, survivorId: Third, slot: "left-hand", definitionId: Bow);
        Place(session: session, survivorId: Fourth, x: 5000, role: "melee-warrior");
        for (int step = 0; step < 60; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Survivor(session: session, id: Worker).Health.ShouldBeGreaterThanOrEqualTo(expected: 10m);
            foreach (string id in new[] { Worker, Third, Fourth })
            {
                Activity(session: session, survivorId: id).Kind.ShouldNotBeOneOf(
                        RunCampPeople.ActivityKind.Eating, RunCampPeople.ActivityKind.RestockingFood,
                        RunCampPeople.ActivityKind.RestockingArrows, RunCampPeople.ActivityKind.CollectingEquipment);
            }
        }

        session.Inventory.Equipped(survivorId: Third, slot: "right-hand").ShouldBeNull();
        FallbackKeepsFists();
        NothingToRestockKeepsInstances();
    }

    /// <summary>E078: food precedes restocking, reserve before cargo, stash ID order, hand first, stow first.</summary>
    [Fact]
    public void Phase07_E078_OverridesMealsWithdrawalsAndFallbackFollowOrder()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: 6000, role: "hunter");
        _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        session.TryUpdateVitals(survivorId: Worker, health: 50, stamina: 100).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.RestockingFood);
        MealPrefersReserve();
        WithdrawalMergesFirst();
        ArrowsFillTheHandFirst();
        FallbackStowsBeforeEquipping();
    }

    /// <summary>E079: nutrition clamps exactly, capacity limits a top-up, and splits and refills are exact.</summary>
    [Fact]
    public void Phase07_E079_NutritionCapacityAndSplitsAreExact()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 2);
        Exhaust(session: session, survivorId: Worker, health: 95, stamina: 30);
        long now = Now(session: session);
        session.Step(elapsedMilliseconds: 1);
        RunPopulation.Survivor fed = Survivor(session: session, id: Worker);
        fed.Health.ShouldBe(expected: 100m);
        fed.Stamina.ShouldBe(expected: 45m);
        fed.FoodAvailableAt.ShouldBe(expected: now + 1 + 6000m);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
        CapacityLimitsTheTopUp();
        ArrowSplitIsExact();
        FoundationSession refill = Start();
        _ = Wear(session: refill, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        long stack = Phase07RefillTests.Put(session: refill, definitionId: Arrows, quantity: 17, slot: "legs", x: 0);
        refill.Step(elapsedMilliseconds: 1000);
        RunInventory.Item hand = refill.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull();
        hand.Id.ShouldBe(expected: stack);
        hand.Quantity.ShouldBe(expected: 17);
    }

    /// <summary>E080: one meal per cooldown, one refill, persistent drops and byte-identical restores.</summary>
    [Fact]
    public void Phase07_E080_MealsRefillsAndDropsCommitOnce()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        session.TryUpdateVitals(survivorId: Worker, health: 20, stamina: 100).ShouldBeTrue();
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 5);
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 4);
        session.Step(elapsedMilliseconds: 0);
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        session.Step(elapsedMilliseconds: 999);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 4);
        RefillsOnce();
        Phase07RefillTests.ArcherDropPersists();
        RestoreMatchesTwin();
    }

    /// <summary>E081: control keeps the NPC cooldown, stash races follow host order, stacks split ordinally.</summary>
    [Fact]
    public void Phase07_E081_ControlAndStashRacesConvergeInHostOrder()
    {
        LeaseWaitsForTheNpcCooldown();
        PlayerWithdrawalFirst();
        NpcTopUpFirst();
        FoundationSession session = Start(stash: [new RunDefinitions.StartingStack(itemId: Berries, quantity: 4,
                count: 1)]);
        AtStash(session: session, survivorId: Worker, role: "gatherer");
        AtStash(session: session, survivorId: Third, role: "gatherer");
        session.Step(elapsedMilliseconds: 1000);
        Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
        Food(session: session, survivorId: Third).ShouldBe(expected: 1);
        StashFood(session: session).ShouldBe(expected: 0);
    }

    internal const string SessionId = "upkeep";
    internal const string Owner = "survivor-01";
    internal const string Worker = "survivor-02";
    internal const string Third = "survivor-03";
    internal const string Berries = "IT-08";
    internal const string Arrows = "IT-02";
    internal const string Bow = "IT-07";
    internal const long Outside = -20_000;

    /// <summary>
    /// Starts an authored "upkeep" camp whose definitions copy the defaults with the given starting stash (the
    /// default stash when null), steps it once past its opening and returns it.
    /// </summary>
    internal static FoundationSession Start(ImmutableArray<RunDefinitions.StartingStack>? stash = null)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        if (stash is { } stacks)
        {
            RunDefinitions baseline = RunDefinitions.Default;
            definitions = new RunDefinitions(start: new RunDefinitions.Start(survivorCount: baseline.SurvivorCount,
                    playerLimit: baseline.PlayerLimit, role: baseline.InitialRole, outfit: baseline.StartingOutfit,
                    stash: stacks, respawnDelay: baseline.RespawnDelay), survivors: new RunDefinitions.SurvivorSettings(
                            maximumHealth: baseline.MaximumHealth, maximumStamina: baseline.MaximumStamina,
                            refugeUnits: 12, dangerUnits: 12, locomotion: baseline.Locomotion,
                            vitals: baseline.Vitals),
                    inventory: new RunDefinitions.InventorySettings(stashGrid: baseline.StashGrid,
                            maximumContainerLevels: baseline.MaximumContainerLevels,
                            quickSlotCount: baseline.QuickSlotCount, localUnits: 3, stashUnits: 4,
                            lootEmptyDelay: baseline.LootEmptyDelay),
                    items: baseline.Items, food: baseline.Food, combat: baseline.Combat, camp: baseline.Camp);
        }

        var session = new FoundationSession(sessionId: SessionId, playerId: "host", actorId: "actor",
                world: RunWorld.Foundation, definitions: definitions, authoredCamp: true);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    /// <summary>Gets the local player's controller in an "upkeep" session.</summary>
    internal static RunItemActions.Controller Control()
    {
        return new RunItemActions.Controller(sessionId: SessionId, bindingId: "local", generation: 1);
    }

    /// <summary>Creates real items in the survivor's carried storage through 07-06's minting helper.</summary>
    internal static long Carry(FoundationSession session, string survivorId, string definitionId, int quantity)
    {
        long first = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                inventory: inventory, definitions: definitions, population: population, survivorId: survivorId,
                definitionId: definitionId, quantity: quantity)).ShouldBeTrue(customMessage: definitionId);
        return session.Inventory.NextItemId > first ? first : session.Inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: item => Same(left: item.DefinitionId, right: definitionId))
                .Min(selector: item => item.Id);
    }

    /// <summary>Creates one real item in the survivor's empty slot through 07-06's minting helper.</summary>
    internal static long Wear(FoundationSession session, string survivorId, string slot, string definitionId)
    {
        long id = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.EquipNew(
                inventory: inventory, definitions: definitions, population: population, survivorId: survivorId,
                slot: slot, definitionId: definitionId)).ShouldBeTrue(customMessage: definitionId);
        return id;
    }

    /// <summary>
    /// Moves the survivor (and optionally sets its role) through a snapshot edit. Its walk home is dropped with the
    /// move (<see cref="DropWalk"/>): since D-25 an opening survivor starts walking to the fire in the first Step, and
    /// that walk belongs to the place it left, so the survivor arrives as if placed there from the start.
    /// </summary>
    internal static void Place(FoundationSession session, string survivorId, decimal x, string? role = null)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07SafetyTests.Move(root: root, id: survivorId, x: x);
            if (role is not null)
            {
                Phase07SafetyTests.Survivor(root: root, id: survivorId)["Role"] = role;
            }

            DropWalk(root: root, survivorId: survivorId);
        });
    }

    /// <summary>
    /// Removes the survivor's Returning record (or the Retreating record nightfall made of it) and its camp intent
    /// from a captured snapshot, so a survivor moved or given a role there stops the D-25 walk to the fire that an
    /// earlier Step started elsewhere.
    /// </summary>
    internal static void DropWalk(JsonObject root, string survivorId)
    {
        JsonArray activities = Phase07SafetyTests.Activities(root: root);
        if (activities.FirstOrDefault(predicate: row => Phase07SafetyTests.Same(
                left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivorId)
                && row["Kind"].ShouldNotBeNull().GetValue<int>() is (int)RunCampPeople.ActivityKind.Returning
                        or (int)RunCampPeople.ActivityKind.Retreating) is not { } walk)
        {
            return;
        }

        _ = activities.Remove(item: walk);
        JsonArray intents = Phase07SafetyTests.People(root: root, name: "Intents");
        foreach (JsonNode? intent in intents.Where(predicate: row => Phase07SafetyTests.Same(
                left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivorId))
                .ToArray())
        {
            _ = intents.Remove(item: intent);
        }
    }

    /// <summary>Reads the survivor's camp people record, or an empty Idle record when it has none.</summary>
    internal static RunCampPeople.Activity Activity(FoundationSession session, string survivorId)
    {
        return Root(session: session).Camp.People.ActivityOf(survivorId: survivorId) ?? new RunCampPeople.Activity(
                survivorId: survivorId, kind: RunCampPeople.ActivityKind.Idle, targetId: null, stage: 0, reason: null,
                cargo: [], decidedAt: null);
    }

    /// <summary>Reads the current publication under the inventory authority.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Reads one survivor row of the current publication.</summary>
    internal static RunPopulation.Survivor Survivor(FoundationSession session, string id)
    {
        return Phase07SafetyTests.Find(root: Root(session: session), id: id);
    }

    /// <summary>Gets the current elapsed time.</summary>
    internal static long Now(FoundationSession session)
    {
        return Root(session: session).ElapsedMilliseconds;
    }

    /// <summary>Builds an empty interval at the root's elapsed time.</summary>
    internal static RunCamp.Interval Interval(FoundationSession.RunPublication root)
    {
        return new RunCamp.Interval(previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds,
                definitions: root.Definitions);
    }

    /// <summary>Is true for ordinal-equal strings.</summary>
    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>
    /// Puts the survivor on the stash anchor with the role and a safe rest that started restAge ms ago, and a flinch
    /// flinchAge ms ago when given; time first advances far enough for both to be non-negative.
    /// </summary>
    internal static void AtStash(FoundationSession session, string survivorId, string role, long restAge = 5000,
            long? flinchAge = null)
    {
        while (Now(session: session) < restAge)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        long now = Now(session: session);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07SafetyTests.Move(root: root, id: survivorId, x: 0);
            JsonObject row = Phase07SafetyTests.Survivor(root: root, id: survivorId);
            row["Role"] = role;
            row["RestStartedAt"] = now - restAge;
            row["FlinchAt"] = flinchAge is { } age ? now - age : null;
        });
    }

    /// <summary>Sets exact health and stamina and a stamina spend at Now; a short Step regenerates nothing.</summary>
    internal static void Exhaust(FoundationSession session, string survivorId, decimal health, decimal stamina)
    {
        long now = Now(session: session);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            JsonObject row = Phase07SafetyTests.Survivor(root: root, id: survivorId);
            row["Health"] = health;
            row["Stamina"] = stamina;
            row["LastStaminaSpend"] = now;
        });
    }

    /// <summary>Counts the survivor's carried reserve food.</summary>
    internal static int Food(FoundationSession session, string survivorId)
    {
        return RunCampSupplies.ReserveFood(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: survivorId, cargo: []);
    }

    /// <summary>Counts the survivor's carried arrows.</summary>
    internal static int CarriedArrows(FoundationSession session, string survivorId)
    {
        return RunCampSupplies.CarriedArrows(inventory: session.Inventory, survivorId: survivorId, cargo: []);
    }

    /// <summary>Counts the food in direct stash cells.</summary>
    internal static int StashFood(FoundationSession session)
    {
        return RunCampSupplies.StashFood(inventory: session.Inventory, definitions: session.Definitions);
    }

    /// <summary>Gets the direct stash stack of the definition with the lowest item ID.</summary>
    internal static RunInventory.Item Lowest(FoundationSession session, string definitionId)
    {
        return Phase07SaleTests.DirectStash(session: session, definitionId: definitionId)
                .OrderBy(keySelector: item => item.Id).First();
    }

    /// <summary>Lists the items in direct stash cells in their stored order.</summary>
    internal static RunInventory.Item[] Stashed(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is RunInventory.StashCell)];
    }

    /// <summary>Admits a ready guest, which leases the ordinally first free survivor; returns its controller.</summary>
    internal static RunItemActions.Controller Join(FoundationSession session)
    {
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "guest")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        return new RunItemActions.Controller(sessionId: SessionId, bindingId: "guest",
                generation: session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().Generation);
    }

    private const string Fourth = "survivor-04";

    /// <summary>Fires the camp ranged stand-in at survivor-03, then steps twice past the arrow's flight.</summary>
    private static void Shot(FoundationSession session, long sequence)
    {
        session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, sequence), kind: "fixture-attack",
                request: JsonSerializer.SerializeToElement(value: new
                {
                    Target = RunCombatFixture.CampRanged,
                    Survivor = Third,
                })).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
    }

    /// <summary>Is true for a Gathering record at its plant (Stage 1).</summary>
    private static bool Working(RunCampPeople.Activity activity)
    {
        return activity.Kind == RunCampPeople.ActivityKind.Gathering && activity.Stage == 1;
    }

    /// <summary>Reads one camp plant's stock.</summary>
    private static int PlantStock(FoundationSession session, string plantId)
    {
        return Root(session: session).Camp.Resources.Plants.Single(predicate: row => Same(left: row.Id,
                right: plantId)).Stock;
    }

    private static bool EatsAt(decimal health, decimal stamina)
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 1);
        Exhaust(session: session, survivorId: Worker, health: health, stamina: stamina);
        RunCampSupplies.Hungry(survivor: Survivor(session: session, id: Worker), definitions: session.Definitions)
                .ShouldBe(expected: health <= 60 || stamina <= 30);
        session.Step(elapsedMilliseconds: 1);
        return session.Inventory.Find(itemId: berries) is null;
    }

    private static void CooldownEdge()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        session.TryUpdateVitals(survivorId: Worker, health: 20, stamina: 100).ShouldBeTrue();
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 3);
        session.Step(elapsedMilliseconds: 1000);
        long meal = Now(session: session);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        session.Step(elapsedMilliseconds: 5998);
        session.Step(elapsedMilliseconds: 1);
        Now(session: session).ShouldBe(expected: meal + 5999);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        session.Step(elapsedMilliseconds: 1);
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
    }

    private static void ReservesReachTargets()
    {
        foreach ((string role, int target) in new[] { ("hunter", 30), ("warrior-archer", 60) })
        {
            FoundationSession session = Start();
            _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
            _ = Phase06MeleeTests.Equip(session: session, id: Arrows, slot: "right-hand", owner: Worker,
                    quantity: 10);
            AtStash(session: session, survivorId: Worker, role: role);
            session.Step(elapsedMilliseconds: 1000);
            CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: target, customMessage: role);
            Food(session: session, survivorId: Worker).ShouldBe(expected: 3);
            session.Step(elapsedMilliseconds: 1000);
            CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: target, customMessage: role);
        }
    }

    private static void TwoCooldowns()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        session.TryUpdateVitals(survivorId: Worker, health: 20, stamina: 100).ShouldBeTrue();
        _ = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 2);
        long own = Carry(session: session, survivorId: Owner, definitionId: Berries, quantity: 1);
        session.Step(elapsedMilliseconds: 1000);
        Survivor(session: session, id: Worker).FoodAvailableAt.ShouldBe(expected: Now(session: session) + 6000m);
        session.ConsumeFood(controller: Control(), sequence: 1, request: new RunFood.Request(
                expected: session.Inventory.PathTo(itemId: own).ShouldNotBeNull())).Status
                .ShouldBe(expected: RunFood.Status.Consumed);
        Survivor(session: session, id: Owner).FoodAvailableAt.ShouldBe(expected: Now(session: session) + 2000m);
    }

    private static bool ClearanceAtTheStash(long standIn)
    {
        FoundationSession session = Start();
        AtStash(session: session, survivorId: Worker, role: "gatherer");
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: standIn);
        bool resting = Survivor(session: session, id: Worker).RestStartedAt is not null;
        session.Step(elapsedMilliseconds: 1000);
        bool restocked = Food(session: session, survivorId: Worker) == 3;
        resting.ShouldBe(expected: restocked);
        return restocked;
    }

    private static void FallbackKeepsFists()
    {
        FoundationSession session = Start(stash: []);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand", owner: Worker, condition: 0);
        FoundationSession.RunPublication root = Root(session: session);
        RunCombatRefill.Ready(inventory: root.Inventory, definitions: root.Definitions, survivorId: Worker)
                .ShouldBeTrue();
        RunCombatRefill.Fallback(current: root, survivor: Phase07SafetyTests.Find(root: root, id: Worker),
                meleePreference: root.Definitions.Camp.Jobs.Equipment.MeleePreference, excluded: []).ShouldBeNull();
        FoundationSession archer = Start(stash: []);
        long bow = Wear(session: archer, survivorId: Worker, slot: "right-hand", definitionId: Bow);
        FoundationSession.RunPublication armed = Root(session: archer);
        RunCombatRefill.Result dropped = RunCombatRefill.Fallback(current: armed,
                survivor: Phase07SafetyTests.Find(root: armed, id: Worker),
                meleePreference: armed.Definitions.Camp.Jobs.Equipment.MeleePreference, excluded: [])
                .ShouldNotBeNull();
        dropped.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.Ground>();
        dropped.Inventory.Items.Length.ShouldBe(expected: armed.Inventory.Items.Length);
    }

    private static void NothingToRestockKeepsInstances()
    {
        FoundationSession session = Start(stash: [new RunDefinitions.StartingStack(itemId: Berries, quantity: 10,
                count: 1)]);
        _ = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 3);
        AtStash(session: session, survivorId: Worker, role: "gatherer");
        FoundationSession.RunPublication root = Root(session: session);
        RunCampSupplies.Calm(survivor: Phase07SafetyTests.Find(root: root, id: Worker), definitions: root.Definitions,
                now: root.ElapsedMilliseconds).ShouldBeTrue();
        RunCamp.Bundle acted = RunCampDuty.Upkeep.Act(root: root, interval: Interval(root: root));
        acted.Inventory.ShouldBeSameAs(expected: root.Inventory);
        acted.Population.ShouldBeSameAs(expected: root.Population);
        acted.Camp.ShouldBeSameAs(expected: root.Camp);
        acted.World.ShouldBeSameAs(expected: root.World);
    }

    private static void MealPrefersReserve()
    {
        FoundationSession session = Start();
        long cargo = Phase07RefillTests.Put(session: session, definitionId: Berries, quantity: 2,
                slot: "torso-clothing", x: 0);
        long reserve = Phase07RefillTests.Put(session: session, definitionId: Berries, quantity: 2,
                slot: "torso-clothing", x: 1);
        _ = Phase07RefillTests.Put(session: session, definitionId: Berries, quantity: 2, slot: "legs", x: 0);
        RunInventory inventory = session.Inventory;
        RunCampSupplies.MealItem(inventory: inventory, definitions: session.Definitions, survivorId: Worker,
                cargo: [cargo]).ShouldNotBeNull().Id.ShouldBe(expected: reserve);
        RunCampSupplies.MealItem(inventory: inventory, definitions: session.Definitions, survivorId: Worker,
                cargo: []).ShouldNotBeNull().Id.ShouldBe(expected: cargo);
    }

    private static void WithdrawalMergesFirst()
    {
        FoundationSession session = Start();
        long carried = Phase07RefillTests.Put(session: session, definitionId: Berries, quantity: 1, slot: "legs",
                x: 0);
        RunInventory.Item lowest = Lowest(session: session, definitionId: Berries);
        (RunInventory inventory, int moved) = Phase07RefillTests.Under(session: session, action: root =>
                RunCampSupplies.Withdraw(inventory: root.Inventory, definitions: root.Definitions,
                        population: root.Population, survivorId: Worker, definitionIds: [Berries], quantity: 2,
                        cargo: []));
        moved.ShouldBe(expected: 2);
        inventory.Find(itemId: carried).ShouldNotBeNull().Quantity.ShouldBe(expected: 3);
        inventory.Find(itemId: lowest.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: lowest.Quantity - 2);
        inventory.NextItemId.ShouldBe(expected: session.Inventory.NextItemId);
    }

    private static void ArrowsFillTheHandFirst()
    {
        FoundationSession session = Start();
        _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        RunInventory.Item lowest = Lowest(session: session, definitionId: Arrows);
        (RunInventory inventory, int moved) = Phase07RefillTests.Under(session: session, action: root =>
                RunCampSupplies.Withdraw(inventory: root.Inventory, definitions: root.Definitions,
                        population: root.Population, survivorId: Worker, definitionIds: [Arrows], quantity: 30,
                        cargo: []));
        moved.ShouldBe(expected: 30);
        inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id.ShouldBe(expected: lowest.Id);
        inventory.CarriedBy(survivorId: Worker).Count(predicate: RunCombatRefill.IsArrow).ShouldBe(expected: 1);
    }

    private static void FallbackStowsBeforeEquipping()
    {
        FoundationSession session = Start();
        _ = Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: "IT-23");
        long machete = Phase07RefillTests.Put(session: session, definitionId: "IT-05", quantity: 1, slot: "backpack",
                x: 1);
        _ = Phase07RefillTests.Put(session: session, definitionId: Bow, quantity: 1, slot: "backpack", x: 2);
        long held = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        RunCombatRefill.Result result = Phase07RefillTests.Under(session: session, action: root =>
                RunCombatRefill.Fallback(current: root, survivor: Phase07SafetyTests.Find(root: root, id: Worker),
                        meleePreference: root.Definitions.Camp.Jobs.Equipment.MeleePreference, excluded: []))
                .ShouldNotBeNull();
        result.Inventory.Find(itemId: held).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.Ground>();
        result.Inventory.Equipped(survivorId: Worker, slot: "left-hand").ShouldNotBeNull().Id
                .ShouldBe(expected: machete);
        FoundationSession ranked = Start();
        _ = Wear(session: ranked, survivorId: Worker, slot: "backpack", definitionId: "IT-23");
        long low = PutAt(session: ranked, definitionId: "IT-04", x: 0, condition: 100);
        long best = PutAt(session: ranked, definitionId: "IT-04", x: 1, condition: 150);
        long twin = PutAt(session: ranked, definitionId: "IT-04", x: 2, condition: 150);
        long knife = PutAt(session: ranked, definitionId: "IT-03", x: 3, condition: 120);
        long bat = Phase06MeleeTests.Equip(session: ranked, id: "IT-06", slot: "right-hand", owner: Worker,
                condition: 0).Id;
        RunInventory swapped = Phase07RefillTests.Under(session: ranked, action: root => RunCombatRefill.Fallback(
                current: root, survivor: Phase07SafetyTests.Find(root: root, id: Worker),
                meleePreference: root.Definitions.Camp.Jobs.Equipment.MeleePreference, excluded: []))
                .ShouldNotBeNull().Inventory;
        swapped.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id.ShouldBe(expected: best);
        swapped.Find(itemId: bat).ShouldNotBeNull().Location.ShouldBe(expected: new RunInventory.ContainerCell(
                containerId: swapped.Equipped(survivorId: Worker, slot: "backpack").ShouldNotBeNull().Id, x: 0, y: 3,
                rotated: true, footprint: new RunDefinitions.Size(width: 4, height: 1)));
        foreach (long kept in new[] { low, twin, knife })
        {
            swapped.Find(itemId: kept).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.ContainerCell>();
        }
    }

    private static long PutAt(FoundationSession session, string definitionId, int x, decimal condition)
    {
        RunInventory.Item container = session.Inventory.Equipped(survivorId: Worker, slot: "backpack")
                .ShouldNotBeNull();
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        var item = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: definitionId, quantity: 1,
                condition: condition, location: RunItemTransfer.Container(definition: rule,
                        containerId: container.Id, x: x, y: 0), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item.Id;
    }

    private static void CapacityLimitsTheTopUp()
    {
        FoundationSession session = Start();
        long carried = Phase07RefillTests.Put(session: session, definitionId: Berries, quantity: 8, slot: "legs",
                x: 0);
        foreach ((string slot, int x, int y) in new[] { ("legs", 1, 0), ("legs", 0, 1), ("legs", 1, 1),
                ("torso-clothing", 0, 0), ("torso-clothing", 1, 0) })
        {
            _ = Phase07RefillTests.Put(session: session, definitionId: "IT-01", quantity: 1, slot: slot, x: x, y: y);
        }

        RunInventory.Item lowest = Lowest(session: session, definitionId: Berries);
        (RunInventory inventory, int moved) = Phase07RefillTests.Under(session: session, action: root =>
                RunCampSupplies.Withdraw(inventory: root.Inventory, definitions: root.Definitions,
                        population: root.Population, survivorId: Worker, definitionIds: [Berries], quantity: 3,
                        cargo: []));
        moved.ShouldBe(expected: 2);
        inventory.Find(itemId: carried).ShouldNotBeNull().Quantity.ShouldBe(expected: 10);
        inventory.Find(itemId: lowest.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: lowest.Quantity - 2);
    }

    private static void ArrowSplitIsExact()
    {
        FoundationSession session = Start();
        _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        long hand = Phase06MeleeTests.Equip(session: session, id: Arrows, slot: "right-hand", owner: Worker,
                quantity: 18).Id;
        RunInventory.Item lowest = Lowest(session: session, definitionId: Arrows);
        AtStash(session: session, survivorId: Worker, role: "hunter");
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Find(itemId: hand).ShouldNotBeNull().Quantity.ShouldBe(expected: 30);
        session.Inventory.Find(itemId: lowest.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 18);
        CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: 30);
    }

    private static void RefillsOnce()
    {
        FoundationSession session = Start();
        _ = Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Bow);
        long stack = Phase07RefillTests.Put(session: session, definitionId: Arrows, quantity: 12, slot: "legs", x: 0);
        long next = session.Inventory.NextItemId;
        for (int step = 0; step < 4; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id
                    .ShouldBe(expected: stack);
            CarriedArrows(session: session, survivorId: Worker).ShouldBe(expected: 12);
            session.Inventory.NextItemId.ShouldBe(expected: next);
        }
    }

    private static FoundationSession Twin()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside, role: "gatherer");
        session.TryUpdateVitals(survivorId: Worker, health: 40, stamina: 100).ShouldBeTrue();
        Place(session: session, survivorId: Third, x: Outside);
        session.TryUpdateVitals(survivorId: Third, health: 20, stamina: 100).ShouldBeTrue();
        _ = Carry(session: session, survivorId: Third, definitionId: Berries, quantity: 4);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    private static void RestoreMatchesTwin()
    {
        FoundationSession restored = Twin();
        FoundationSession twin = Twin();
        byte[] first = restored.CaptureRunSnapshot();
        restored.TryRestoreRunSnapshot(data: first, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: first);
        for (int step = 0; step < 20; step++)
        {
            restored.Step(elapsedMilliseconds: 1000);
            twin.Step(elapsedMilliseconds: 1000);
            foreach (string id in new[] { Worker, Third })
            {
                Survivor(session: restored, id: id).ShouldBe(expected: Survivor(session: twin, id: id));
                Activity(session: restored, survivorId: id).Kind.ShouldBe(
                        expected: Activity(session: twin, survivorId: id).Kind);
                restored.Inventory.CarriedBy(survivorId: id).ShouldBe(
                        expected: twin.Inventory.CarriedBy(survivorId: id));
            }
        }

        Stashed(session: restored).ShouldBe(expected: Stashed(session: twin));
        Food(session: restored, survivorId: Worker).ShouldBeGreaterThan(expected: 0);
    }

    private static void LeaseWaitsForTheNpcCooldown()
    {
        FoundationSession session = Start();
        Place(session: session, survivorId: Worker, x: Outside);
        session.TryUpdateVitals(survivorId: Worker, health: 20, stamina: 100).ShouldBeTrue();
        long berries = Carry(session: session, survivorId: Worker, definitionId: Berries, quantity: 4);
        session.Step(elapsedMilliseconds: 1000);
        long meal = Now(session: session);
        session.Step(elapsedMilliseconds: 1000);
        RunItemActions.Controller guest = Join(session: session);
        session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Worker);
        session.Step(elapsedMilliseconds: 4999);
        var request = new RunFood.Request(expected: session.Inventory.PathTo(itemId: berries).ShouldNotBeNull());
        session.ConsumeFood(controller: guest, sequence: 1, request: request).Status
                .ShouldBe(expected: RunFood.Status.Cooldown);
        Now(session: session).ShouldBe(expected: meal + 5999);
        session.Step(elapsedMilliseconds: 1);
        session.ConsumeFood(controller: guest, sequence: 2, request: new RunFood.Request(
                expected: session.Inventory.PathTo(itemId: berries).ShouldNotBeNull())).Status
                .ShouldBe(expected: RunFood.Status.Consumed);
        Survivor(session: session, id: Worker).FoodAvailableAt.ShouldBe(expected: meal + 8000m);
    }

    private static FoundationSession LastBerries()
    {
        FoundationSession session = Start(stash: [new RunDefinitions.StartingStack(itemId: Berries, quantity: 3,
                count: 1)]);
        Place(session: session, survivorId: Owner, x: 0);
        var stash = new RunExternalAccess.Target(kind: RunWorld.Access.Stash, id: RunWorld.StashId);
        session.ItemActions.Submit(controller: Control(), sequence: 1, request: new RunItemActions.Select(
                target: stash)).Status.ShouldBe(expected: RunItemActions.Status.Ready);
        return session;
    }

    private static void PlayerWithdrawalFirst()
    {
        FoundationSession session = LastBerries();
        AtStash(session: session, survivorId: Worker, role: "gatherer", restAge: 4999);
        RunInventory.Item berries = Lowest(session: session, definitionId: Berries);
        session.ItemActions.Submit(controller: Control(), sequence: 2, request: new RunItemActions.QuickTransfer(
                expected: session.Inventory.PathTo(itemId: berries.Id).ShouldNotBeNull(), token: 1,
                direction: RunItemActions.QuickDirection.Withdraw)).Status
                .ShouldBe(expected: RunItemActions.Status.Applied);
        session.Step(elapsedMilliseconds: 1);
        Food(session: session, survivorId: Worker).ShouldBe(expected: 0);
        session.Inventory.PathTo(itemId: berries.Id).ShouldNotBeNull().IsCarriedBy(survivorId: Owner).ShouldBeTrue();
    }

    private static void NpcTopUpFirst()
    {
        FoundationSession session = LastBerries();
        AtStash(session: session, survivorId: Worker, role: "gatherer");
        RunInventory.Item berries = Lowest(session: session, definitionId: Berries);
        RunInventory.ItemPath stale = session.Inventory.PathTo(itemId: berries.Id).ShouldNotBeNull();
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.PathTo(itemId: berries.Id).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        RunInventory before = session.Inventory;
        session.ItemActions.Submit(controller: Control(), sequence: 2, request: new RunItemActions.QuickTransfer(
                expected: stale, token: 1, direction: RunItemActions.QuickDirection.Withdraw)).Status
                .ShouldNotBe(expected: RunItemActions.Status.Applied);
        session.Inventory.ShouldBeSameAs(expected: before);
    }
}
