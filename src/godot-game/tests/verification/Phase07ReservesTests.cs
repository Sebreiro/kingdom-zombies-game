using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core;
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

    /// <summary>Moves the survivor (and optionally sets its role) through a snapshot edit.</summary>
    internal static void Place(FoundationSession session, string survivorId, decimal x, string? role = null)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07SafetyTests.Move(root: root, id: survivorId, x: x);
            if (role is not null)
            {
                Phase07SafetyTests.Survivor(root: root, id: survivorId)["Role"] = role;
            }
        });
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
}
