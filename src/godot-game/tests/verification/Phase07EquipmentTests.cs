using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves NPC equipment (NPC-04, R11): the DT-07 ranking, 20 s decisions on safe stash visits and in place,
/// container-preserving swaps that create and delete nothing, acquisition of missing essentials, and E068 to E074.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07EquipmentTests
{
    /// <summary>A local NPC takes the field backpack and plated armor once, keeps its berries, waits 20 s.</summary>
    [Fact]
    public void Equipment_LocalNpc_UpgradesOnceAndReturnsReplaced()
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: Stash(Field, Plated));
        long small = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: Small);
        long berries = Phase07RefillTests.Put(session: session, definitionId: Phase07ReservesTests.Berries,
                quantity: 2, slot: "backpack", x: 0);
        long field = Phase07ReservesTests.Lowest(session: session, definitionId: Field).Id;
        long plated = Phase07ReservesTests.Lowest(session: session, definitionId: Plated).Id;
        Phase07GatherTests.Barren(session: session);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 0, role: Local);
        session.Step(elapsedMilliseconds: 1000);
        long decided = Phase07ReservesTests.Now(session: session);
        Slot(session: session, slot: "backpack").ShouldBe(expected: field);
        Slot(session: session, slot: "body-armor").ShouldBe(expected: plated);
        session.Inventory.Find(itemId: small).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.StashCell>();
        RunInventory.Item moved = session.Inventory.Find(itemId: berries).ShouldNotBeNull();
        moved.Quantity.ShouldBe(expected: 2);
        moved.Location.ShouldBeOfType<RunInventory.ContainerCell>().ContainerId.ShouldBe(expected: field);
        Phase07ReservesTests.Activity(session: session, survivorId: Worker).DecidedAt.ShouldBe(expected: decided);
        session.Step(elapsedMilliseconds: 5000);
        long helmet = Fresh(session: session, definitionId: Helmet);
        session.Step(elapsedMilliseconds: 14_999);
        Slot(session: session, slot: "headwear").ShouldBeNull();
        session.Step(elapsedMilliseconds: 1);
        Slot(session: session, slot: "headwear").ShouldBe(expected: helmet);
        Phase07ReservesTests.Activity(session: session, survivorId: Worker).DecidedAt
                .ShouldBe(expected: decided + 20_000);
    }

    /// <summary>Contents that do not fit the new storage stay in the old backpack; every ID survives once.</summary>
    [Fact]
    public void Equipment_FullNewStorage_KeepsContentsInOldContainer()
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: []);
        (long small, long field, long[] kept) = FullField(session: session);
        Phase07GatherTests.Barren(session: session);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 0, role: Local);
        RunInventory before = session.Inventory;
        session.Step(elapsedMilliseconds: 1000);
        Slot(session: session, slot: "backpack").ShouldBe(expected: field);
        session.Inventory.Find(itemId: small).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.StashCell>();
        foreach (long id in kept)
        {
            session.Inventory.Find(itemId: id).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.ContainerCell>()
                    .ContainerId.ShouldBe(expected: small);
        }

        Identities(inventory: session.Inventory).ShouldBe(expected: Identities(inventory: before));
        foreach (RunInventory.Item item in before.Items)
        {
            session.Inventory.Find(itemId: item.Id).ShouldNotBeNull().Condition.ShouldBe(expected: item.Condition);
        }
    }

    /// <summary>A melee warrior without weapons walks from afar for stash clubs, stamping DecidedAt at once.</summary>
    [Fact]
    public void Equipment_MeleeWarrior_GearTripFromAfar()
    {
        FoundationSession session = Phase07ReservesTests.Start();
        session.Step(elapsedMilliseconds: 5000);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 20_000, role: Melee);
        Record(session: session, survivorId: Worker, kind: RunCampPeople.ActivityKind.Idle,
                decidedAt: Phase07ReservesTests.Now(session: session) - 5000);
        long[] clubs = [.. Phase07SaleTests.DirectStash(session: session, definitionId: Club)
                .Select(selector: item => item.Id).Order().Take(count: 2)];
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity trip = Phase07ReservesTests.Activity(session: session, survivorId: Worker);
        trip.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.CollectingEquipment);
        trip.TargetId.ShouldBe(expected: RunWorld.StashId);
        trip.DecidedAt.ShouldBe(expected: Phase07ReservesTests.Now(session: session));
        Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: -1);
        for (int step = 0; step < 20 && Slot(session: session, slot: "left-hand") is null; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Phase07RefillTests.Hands(inventory: session.Inventory, id: Worker).ShouldBe(expected: [clubs[0], clubs[1]]);
        FoundationSession empty = Phase07ReservesTests.Start();
        Phase07RolesTests.Withdraw(session: empty, definitions: ["IT-03", Club, "IT-05", Bat]);
        Phase07ReservesTests.Place(session: empty, survivorId: Worker, x: 20_000, role: Melee);
        empty.Step(elapsedMilliseconds: 1000);
        Phase07ReservesTests.Activity(session: empty, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.WaitingForEquipment);
    }

    /// <summary>A new hunter at the stash acquires a bow and arrows; a broken bow is replaced and deposited.</summary>
    [Fact]
    public void Equipment_NewHunterAtStash_AcquiresBow()
    {
        FoundationSession session = Phase07ReservesTests.Start();
        Phase07ReservesTests.AtStash(session: session, survivorId: Worker, role: "hunter");
        ImmutableDictionary<string, int> totals = Totals(inventory: session.Inventory);
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Equipped(survivorId: Worker, slot: "left-hand").ShouldNotBeNull().DefinitionId
                .ShouldBe(expected: Phase07ReservesTests.Bow);
        session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().DefinitionId
                .ShouldBe(expected: Phase07ReservesTests.Arrows);
        Totals(inventory: session.Inventory).ShouldBe(expected: totals);
        FoundationSession broken = Phase07ReservesTests.Start();
        long old = Phase06MeleeTests.Equip(session: broken, id: Phase07ReservesTests.Bow, slot: "left-hand",
                owner: Worker, condition: 0).Id;
        Phase07ReservesTests.AtStash(session: broken, survivorId: Worker, role: "hunter");
        broken.Step(elapsedMilliseconds: 1000);
        RunInventory.Item deposited = broken.Inventory.Find(itemId: old).ShouldNotBeNull();
        deposited.Location.ShouldBeOfType<RunInventory.StashCell>();
        deposited.Condition.ShouldBe(expected: 0m);
        RunCombatRefill.Usable(item: broken.Inventory.Equipped(survivorId: Worker, slot: "left-hand"))
                .ShouldBeTrue();
    }

    /// <summary>A hunter whose bow a fallback stowed re-arms from its own storage in place when next allowed.</summary>
    [Fact]
    public void Equipment_FallbackBow_RearmsInPlace()
    {
        FoundationSession session = Phase07ReservesTests.Start();
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: -8000, role: "hunter");
        _ = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: Small);
        long bow = Phase07RefillTests.Put(session: session, definitionId: Phase07ReservesTests.Bow, quantity: 1,
                slot: "backpack", x: 0);
        _ = Phase07RefillTests.Put(session: session, definitionId: Phase07ReservesTests.Arrows, quantity: 10,
                slot: "backpack", x: 2);
        long machete = Phase06MeleeTests.Equip(session: session, id: "IT-05", slot: "left-hand", owner: Worker).Id;
        RunCampPolicy.Outcome decision = Decide(session: session).ShouldNotBeNull();
        decision.Activity.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.CollectingEquipment);
        decision.Activity.Stage.ShouldBe(expected: 1);
        decision.TargetX.ShouldBeNull();
        decimal x = Phase07SafetyTests.Position(session: session, id: Worker);
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id.ShouldBe(expected: bow);
        session.Inventory.Equipped(survivorId: Worker, slot: "left-hand").ShouldNotBeNull().DefinitionId
                .ShouldBe(expected: Phase07ReservesTests.Arrows);
        session.Inventory.Find(itemId: machete).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.ContainerCell>();
        session.Inventory.PathTo(itemId: machete).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        Phase07SafetyTests.Position(session: session, id: Worker).ShouldBe(expected: x);
    }

    /// <summary>At a permitted stash decision, broken carried gear goes into the stash, never deleted.</summary>
    [Fact]
    public void Equipment_BrokenCarriedGear_ReturnsToStash()
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: []);
        long small = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: Small);
        long club = Into(session: session, containerId: small, definitionId: Club, x: 0, y: 0, condition: 0);
        long armor = Into(session: session, containerId: small, definitionId: "IT-19", x: 1, y: 0, condition: 0);
        Phase07GatherTests.Barren(session: session);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 0, role: Local);
        session.Step(elapsedMilliseconds: 1000);
        foreach (long id in new[] { club, armor })
        {
            RunInventory.Item item = session.Inventory.Find(itemId: id).ShouldNotBeNull();
            item.Location.ShouldBeOfType<RunInventory.StashCell>();
            item.Condition.ShouldBe(expected: 0m);
        }
    }

    /// <summary>A knife the player equips is replaced by the stash bat at the next permitted decision.</summary>
    [Fact]
    public void Equipment_ManualChoice_CreatesNoLock()
    {
        ManualChoiceIsReplaced();
    }

    /// <summary>E068: the 20 s interval, the 12 u danger, the 4 u reach and the Severe load are inclusive.</summary>
    [Fact]
    public void Phase07_E068_TwentySecondsDangerReachAndSevereLoadAreInclusive()
    {
        GuardSwapsAfter(sinceDecision: 19_999).ShouldBeFalse();
        GuardSwapsAfter(sinceDecision: 20_000).ShouldBeTrue();
        FoundationSession fetch = Phase07ReservesTests.Start(stash: Stash(Bat));
        Phase07ReservesTests.Place(session: fetch, survivorId: Worker, x: 0, role: Melee);
        Record(session: fetch, survivorId: Worker, kind: RunCampPeople.ActivityKind.Idle,
                decidedAt: Phase07ReservesTests.Now(session: fetch));
        fetch.Step(elapsedMilliseconds: 1);
        Slot(session: fetch, slot: "left-hand").ShouldNotBeNull();
        DangerBlocks(standIn: 12_000).ShouldBeTrue();
        DangerBlocks(standIn: 12_001).ShouldBeFalse();
        ReachSwaps(x: 4000).ShouldBeTrue();
        ReachSwaps(x: 4001).ShouldBeFalse();
        SevereRefused(money: 500).ShouldBeTrue();
        SevereRefused(money: 499).ShouldBeFalse();
    }

    /// <summary>E069: neighbouring weapon ranks, roles, storage, protection and Condition ties split exactly.</summary>
    [Fact]
    public void Phase07_E069_NeighbourRanksSplitExactly()
    {
        FoundationSession machete = Warrior(stash: Stash(Bat), left: Bat, right: "IT-05");
        long held = Slot(session: machete, slot: "right-hand").ShouldNotBeNull();
        long stashBat = Phase07ReservesTests.Lowest(session: machete, definitionId: Bat).Id;
        machete.Step(elapsedMilliseconds: 1);
        Slot(session: machete, slot: "right-hand").ShouldBe(expected: stashBat);
        machete.Inventory.Find(itemId: held).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.StashCell>();
        Unchanged(session: Warrior(stash: Stash("IT-05", Club, "IT-03"), left: Bat, right: Bat)).ShouldBeTrue();
        FoundationSession knife = Warrior(stash: Stash(Club), left: Bat, right: "IT-03");
        knife.Step(elapsedMilliseconds: 1);
        knife.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().DefinitionId
                .ShouldBe(expected: Club);
        FoundationSession brokenBat = Warrior(stash: Stash(Bat), left: Bat, right: "IT-03");
        Condition(session: brokenBat, itemId: Phase07ReservesTests.Lowest(session: brokenBat, definitionId: Bat).Id,
                condition: 0);
        Unchanged(session: brokenBat).ShouldBeTrue();
        PlanOf(session: Role(role: "hunter", stash: Stash(Bat)), stash: true).ShouldBeEmpty();
        PlanOf(session: Role(role: Melee, stash: Stash(Phase07ReservesTests.Bow)), stash: true).ShouldBeEmpty();
        PlanOf(session: Role(role: "unassigned", stash: Stash(Bat)), stash: true).ShouldBeEmpty();
        FoundationSession storage = Role(role: "unassigned", stash: Stash(Field));
        _ = Phase07ReservesTests.Wear(session: storage, survivorId: Worker, slot: "backpack", definitionId: Small);
        Slots(plan: PlanOf(session: storage, stash: true)).ShouldBe(expected: ["backpack"]);
        FoundationSession armor = Role(role: "unassigned", stash: Stash(Plated));
        _ = Phase07ReservesTests.Wear(session: armor, survivorId: Worker, slot: "body-armor", definitionId: "IT-19");
        Slots(plan: PlanOf(session: armor, stash: true)).ShouldBe(expected: ["body-armor"]);
        BatConditionsRank(first: 100, second: 200).ShouldBe(expected: 1);
        BatConditionsRank(first: 150, second: 150).ShouldBe(expected: 0);
    }

    /// <summary>E070: empty stash and slots, best gear, civilian hands, filled and empty bags, no fetch.</summary>
    [Fact]
    public void Phase07_E070_EmptyStashSlotsAndHandsStayValid()
    {
        FoundationSession empty = Role(role: Local, stash: []);
        RunInventory items = empty.Inventory;
        empty.Step(elapsedMilliseconds: 1000);
        Phase07ReservesTests.Root(session: empty).Camp.People.ActivityOf(survivorId: Worker).ShouldBeNull();
        Phase07SafetyTests.Intent(session: empty, id: Worker).ShouldBe(expected: 0);
        empty.Inventory.ShouldBeSameAs(expected: items);
        FoundationSession helmet = Role(role: Local, stash: Stash(Helmet));
        helmet.Step(elapsedMilliseconds: 1);
        Slot(session: helmet, slot: "headwear").ShouldNotBeNull();
        FoundationSession best = Role(role: Local, stash: Stash(Small));
        _ = Phase07ReservesTests.Wear(session: best, survivorId: Worker, slot: "backpack", definitionId: Field);
        Unchanged(session: best).ShouldBeTrue();
        Phase07ReservesTests.Root(session: best).Camp.People.ActivityOf(survivorId: Worker).ShouldBeNull();
        FoundationSession civilian = Role(role: Local, stash: Stash(Bat));
        civilian.Step(elapsedMilliseconds: 1);
        Phase07RefillTests.Hands(inventory: civilian.Inventory, id: Worker).ShouldBe(expected: [null, null]);
        FoundationSession filled = Role(role: Local, stash: Stash(Field));
        _ = Into(session: filled, containerId: Phase07ReservesTests.Lowest(session: filled, definitionId: Field).Id,
                definitionId: Phase07ReservesTests.Berries, x: 0, y: 0);
        Unchanged(session: filled).ShouldBeTrue();
        EmptyBackpackMovesNothing();
        FoundationSession unarmed = Phase07ReservesTests.Start(stash: []);
        Phase07ReservesTests.Place(session: unarmed, survivorId: Worker, x: 6000, role: Melee);
        unarmed.Step(elapsedMilliseconds: 1000);
        Phase07ReservesTests.Activity(session: unarmed, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.WaitingForEquipment);
    }

    /// <summary>E071: hands, protection, storage in slot order; ID ties; ordinal service; bag first.</summary>
    [Fact]
    public void Phase07_E071_HandsProtectionStorageAndSurvivorsFollowOrder()
    {
        FoundationSession order = Role(role: Melee, stash: Stash(Bat, Helmet, Plated, Field, "IT-21"));
        Slots(plan: PlanOf(session: order, stash: true)).ShouldBe(
                expected: ["left-hand", "headwear", "body-armor", "backpack", "belt"]);
        FoundationSession tie = Role(role: Local, stash: Stash(Helmet, Helmet));
        PlanOf(session: tie, stash: true).Single().ItemId.ShouldBe(
                expected: Phase07ReservesTests.Lowest(session: tie, definitionId: Helmet).Id);
        FoundationSession pair = Phase07ReservesTests.Start(stash: Stash(Bat, Club, Club, Club));
        Phase07ReservesTests.Place(session: pair, survivorId: Worker, x: 0, role: Melee);
        Phase07ReservesTests.Place(session: pair, survivorId: Third, x: 0, role: Melee);
        long bat = Phase07ReservesTests.Lowest(session: pair, definitionId: Bat).Id;
        pair.Step(elapsedMilliseconds: 1);
        Slot(session: pair, slot: "left-hand").ShouldBe(expected: bat);
        Slot(session: pair, slot: "right-hand", survivorId: Worker).ShouldNotBeNull();
        pair.Inventory.Equipped(survivorId: Third, slot: "left-hand").ShouldNotBeNull().DefinitionId
                .ShouldBe(expected: Club);
        FoundationSession bag = Role(role: Local, stash: Stash(Field));
        long small = Phase07ReservesTests.Wear(session: bag, survivorId: Worker, slot: "backpack", definitionId: Small);
        long berries = Into(session: bag, containerId: small, definitionId: Phase07ReservesTests.Berries, x: 3, y: 3);
        long knife = Into(session: bag, containerId: small, definitionId: "IT-03", x: 0, y: 0);
        bag.Step(elapsedMilliseconds: 1);
        long field = Slot(session: bag, slot: "backpack").ShouldNotBeNull();
        bag.Inventory.Find(itemId: small).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.StashCell>();
        Cell(session: bag, itemId: berries).ShouldBe(expected: (field, 0, 0));
        Cell(session: bag, itemId: knife).ShouldBe(expected: (field, 1, 0));
    }

    /// <summary>E072: Condition 149.5 loses to 150, loads are exact, DecidedAt is Now, a long Step permits.</summary>
    [Fact]
    public void Phase07_E072_ConditionWeightAndTimeAreExact()
    {
        FoundationSession bats = Warrior(stash: Stash(Bat, Bat), left: Bat, right: null);
        long[] stashed = [.. Phase07SaleTests.DirectStash(session: bats, definitionId: Bat)
                .Select(selector: item => item.Id).Order()];
        Condition(session: bats, itemId: stashed[0], condition: 150);
        Condition(session: bats, itemId: stashed[1], condition: 149.5m);
        bats.Step(elapsedMilliseconds: 1);
        Slot(session: bats, slot: "right-hand").ShouldBe(expected: stashed[0]);
        Phase07ReservesTests.Activity(session: bats, survivorId: Worker).DecidedAt
                .ShouldBe(expected: Phase07ReservesTests.Now(session: bats));
        SevereRefused(money: 499).ShouldBeFalse();
        FoundationSession late = Phase07ReservesTests.Start(stash: Stash(Field));
        long now = Phase07ReservesTests.Now(session: late);
        late.Step(elapsedMilliseconds: 18_500);
        Phase07GatherTests.Barren(session: late);
        Phase07ReservesTests.Place(session: late, survivorId: Worker, x: 0, role: Local);
        Record(session: late, survivorId: Worker, kind: RunCampPeople.ActivityKind.Idle, decidedAt: now);
        late.Step(elapsedMilliseconds: 1500);
        Slot(session: late, slot: "backpack").ShouldNotBeNull();
        Phase07ReservesTests.Activity(session: late, survivorId: Worker).DecidedAt.ShouldBe(expected: now + 20_000m);
    }

    /// <summary>E073: one swap per decision, conserved identities, identical restores and an inert Step(0).</summary>
    [Fact]
    public void Phase07_E073_DecisionsAndSwapsCommitOnce()
    {
        FoundationSession session = Role(role: Local, stash: Stash(Field, Helmet));
        _ = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: Small);
        RunInventory before = session.Inventory;
        session.Step(elapsedMilliseconds: 1);
        long decided = Phase07ReservesTests.Now(session: session);
        Identities(inventory: session.Inventory).ShouldBe(expected: Identities(inventory: before));
        long plated = Fresh(session: session, definitionId: Plated);
        session.Step(elapsedMilliseconds: 19_999);
        Slot(session: session, slot: "body-armor").ShouldBeNull();
        session.Step(elapsedMilliseconds: 1);
        Slot(session: session, slot: "body-armor").ShouldBe(expected: plated);
        Phase07ReservesTests.Activity(session: session, survivorId: Worker).DecidedAt
                .ShouldBe(expected: decided + 20_000m);
        RunInventory settled = session.Inventory;
        session.Step(elapsedMilliseconds: 0);
        session.Inventory.ShouldBeSameAs(expected: settled);
        RestoreMatchesTwin();
    }

    /// <summary>E074: stash races follow host order, a leased survivor is never swapped, and no lock is kept.</summary>
    [Fact]
    public void Phase07_E074_PlayerLeaseAndManualChangesConverge()
    {
        FoundationSession first = Contested();
        long bat = Phase07ReservesTests.Lowest(session: first, definitionId: Bat).Id;
        first.ItemActions.Submit(controller: Phase07ReservesTests.Control(), sequence: 2,
                request: new RunItemActions.QuickTransfer(expected: first.Inventory.PathTo(itemId: bat)
                        .ShouldNotBeNull(), token: 1, direction: RunItemActions.QuickDirection.Withdraw)).Status
                .ShouldBe(expected: RunItemActions.Status.Applied);
        first.Step(elapsedMilliseconds: 1);
        Slot(session: first, slot: "left-hand", survivorId: Worker).ShouldNotBeNull();
        first.Inventory.Equipped(survivorId: Worker, slot: "left-hand").ShouldNotBeNull().DefinitionId
                .ShouldBe(expected: Club);
        first.Inventory.Items.Count(predicate: item => Phase07ReservesTests.Same(left: item.DefinitionId, right: Bat))
                .ShouldBe(expected: 1);
        FoundationSession second = Contested();
        long taken = Phase07ReservesTests.Lowest(session: second, definitionId: Bat).Id;
        RunInventory.ItemPath stale = second.Inventory.PathTo(itemId: taken).ShouldNotBeNull();
        second.Step(elapsedMilliseconds: 1);
        Slot(session: second, slot: "left-hand").ShouldBe(expected: taken);
        RunInventory settled = second.Inventory;
        second.ItemActions.Submit(controller: Phase07ReservesTests.Control(), sequence: 2,
                request: new RunItemActions.QuickTransfer(expected: stale, token: 1,
                        direction: RunItemActions.QuickDirection.Withdraw)).Status
                .ShouldNotBe(expected: RunItemActions.Status.Applied);
        second.Inventory.ShouldBeSameAs(expected: settled);
        LeasedMidTripIsUntouched();
        ManualChoiceIsReplaced();
    }

    internal const string Worker = Phase07ReservesTests.Worker;
    internal const string Third = Phase07ReservesTests.Third;
    internal const string Melee = "melee-warrior";

    /// <summary>
    /// The working local NPC's role: a gatherer in a barren camp has no gathering to do, so it stays where it is
    /// placed while its equipment decisions run; an unassigned NPC idle at the fire takes no stash upkeep (D-26).
    /// </summary>
    internal const string Local = "gatherer";

    internal const string Bat = "IT-06";
    internal const string Club = "IT-04";
    internal const string Helmet = "IT-18";
    internal const string Plated = "IT-20";
    internal const string Small = "IT-23";
    internal const string Field = "IT-24";

    /// <summary>Builds a starting stash of one item per listed definition.</summary>
    internal static ImmutableArray<RunDefinitions.StartingStack> Stash(params string[] definitions)
    {
        return [.. definitions.Select(selector: id => new RunDefinitions.StartingStack(itemId: id, quantity: 1,
                count: 1))];
    }

    /// <summary>Reads the item ID in one of the survivor's equipment slots, or null.</summary>
    internal static long? Slot(FoundationSession session, string slot, string survivorId = Worker)
    {
        return session.Inventory.Equipped(survivorId: survivorId, slot: slot)?.Id;
    }

    /// <summary>Creates one item at an exact cell of any container through the inventory edit seam.</summary>
    internal static long Into(FoundationSession session, long containerId, string definitionId, int x, int y,
            bool rotated = false, int quantity = 1, decimal? condition = null)
    {
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        var item = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: condition ?? rule.MaximumCondition, location: RunItemTransfer.Container(
                        definition: rule, containerId: containerId, x: x, y: y, rotated: rotated),
                storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue(customMessage: definitionId);
        return item.Id;
    }

    /// <summary>Creates one new stash item of the definition and returns its ID.</summary>
    internal static long Fresh(FoundationSession session, string definitionId)
    {
        long id = session.Inventory.NextItemId;
        Phase07RolesTests.Stock(session: session, definition: definitionId, quantity: 1);
        return id;
    }

    /// <summary>Sets one item's Condition through the inventory edit seam.</summary>
    internal static void Condition(FoundationSession session, long itemId, decimal condition)
    {
        session.TryEditInventory(edit: (inventory, _, _) => inventory.Find(itemId: itemId) is { } item
                ? inventory.WithItems(items: inventory.Items.Replace(oldValue: item,
                        newValue: item with { Condition = condition })) : null).ShouldBeTrue();
    }

    /// <summary>Replaces the survivor's activity record with one of the kind and DecidedAt.</summary>
    internal static void Record(FoundationSession session, string survivorId, RunCampPeople.ActivityKind kind,
            decimal? decidedAt, string? targetId = null)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray rows = Phase07SafetyTests.Activities(root: root);
            JsonNode? previous = rows.FirstOrDefault(predicate: row => Phase07ReservesTests.Same(
                    left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivorId));
            if (previous is not null)
            {
                _ = rows.Remove(item: previous);
            }

            JsonNode row = Phase07SafetyTests.ActivityRow(id: survivorId, kind: kind, target: targetId, cargo: []);
            row["DecidedAt"] = decidedAt;
            rows.Add(item: row);
        });
    }

    /// <summary>Lists every item ID in ascending order.</summary>
    internal static long[] Identities(RunInventory inventory)
    {
        return [.. inventory.Items.Select(selector: item => item.Id).Order()];
    }

    /// <summary>Sums the quantity of every definition across the whole inventory.</summary>
    internal static ImmutableDictionary<string, int> Totals(RunInventory inventory)
    {
        return inventory.Items.GroupBy(keySelector: item => item.DefinitionId, comparer: StringComparer.Ordinal)
                .ToImmutableDictionary(keySelector: group => group.Key,
                        elementSelector: group => group.Sum(selector: item => item.Quantity),
                        keyComparer: StringComparer.Ordinal);
    }

    /// <summary>Plans the worker's changes over the current publication.</summary>
    internal static ImmutableArray<RunCampEquipment.Change> PlanOf(FoundationSession session, bool stash)
    {
        return Phase07RefillTests.Under(session: session, action: root => RunCampEquipment.Plan(
                inventory: root.Inventory, definitions: root.Definitions,
                survivor: Phase07SafetyTests.Find(root: root, id: Worker), cargo: [], includeStash: stash));
    }

    /// <summary>Lists the slots of a plan in order.</summary>
    internal static string[] Slots(ImmutableArray<RunCampEquipment.Change> plan)
    {
        return [.. plan.Select(selector: change => change.Slot)];
    }

    private static RunCampPolicy.Outcome? Decide(FoundationSession session)
    {
        FoundationSession.RunPublication root = Phase07ReservesTests.Root(session: session);
        var context = new RunCampPolicy.Context(candidate: RunCampPolicy.Of(root: root),
                interval: Phase07ReservesTests.Interval(root: root), night: false, nightfallAt: null);
        return RunCampDuty.Upkeep.Equipment(context: context, survivor: Phase07SafetyTests.Find(root: root,
                id: Worker), activity: Phase07ReservesTests.Activity(session: session, survivorId: Worker));
    }

    private static (long containerId, int x, int y) Cell(FoundationSession session, long itemId)
    {
        var cell = (RunInventory.ContainerCell)session.Inventory.Find(itemId: itemId).ShouldNotBeNull().Location;
        return (cell.ContainerId, cell.X, cell.Y);
    }

    private static FoundationSession Role(string role, ImmutableArray<RunDefinitions.StartingStack> stash)
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: stash);
        if (Phase07SafetyTests.Same(left: role, right: Local))
        {
            Phase07GatherTests.Barren(session: session);
        }

        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 0, role: role);
        return session;
    }

    private static FoundationSession Warrior(ImmutableArray<RunDefinitions.StartingStack> stash, string? left,
            string? right)
    {
        FoundationSession session = Role(role: Melee, stash: stash);
        Record(session: session, survivorId: Worker, kind: RunCampPeople.ActivityKind.Guarding, decidedAt: null);
        foreach ((string slot, string? definition) in new[] { ("left-hand", left), ("right-hand", right) })
        {
            if (definition is not null)
            {
                _ = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: slot,
                        definitionId: definition);
            }
        }

        return session;
    }

    private static bool Unchanged(FoundationSession session)
    {
        RunInventory before = session.Inventory;
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1);
        }

        return ReferenceEquals(objA: session.Inventory, objB: before);
    }

    private static bool GuardSwapsAfter(long sinceDecision)
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: Stash(Bat));
        session.Step(elapsedMilliseconds: 25_000);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 0, role: Melee);
        _ = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "left-hand", definitionId: Club);
        _ = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "right-hand", definitionId: "IT-03");
        Record(session: session, survivorId: Worker, kind: RunCampPeople.ActivityKind.Guarding,
                decidedAt: Phase07ReservesTests.Now(session: session) + 1 - sinceDecision);
        session.Step(elapsedMilliseconds: 1);
        bool collecting = Phase07ReservesTests.Activity(session: session, survivorId: Worker).DecidedAt
                == Phase07ReservesTests.Now(session: session);
        bool swapped = Phase07ReservesTests.Same(left: session.Inventory.Equipped(survivorId: Worker,
                slot: "right-hand")?.DefinitionId, right: Bat);
        collecting.ShouldBe(expected: swapped);
        return swapped;
    }

    private static bool DangerBlocks(long standIn)
    {
        FoundationSession session = Role(role: Local, stash: Stash(Field));
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: standIn);
        bool decided = Decide(session: session) is not null;
        Record(session: session, survivorId: Worker, kind: RunCampPeople.ActivityKind.CollectingEquipment,
                decidedAt: Phase07ReservesTests.Now(session: session), targetId: RunWorld.StashId);
        FoundationSession.RunPublication root = Phase07ReservesTests.Root(session: session);
        RunCamp.Bundle acted = RunCampDuty.Upkeep.Act(root: root, interval: Phase07ReservesTests.Interval(root: root));
        bool swapped = !ReferenceEquals(objA: acted.Inventory, objB: root.Inventory);
        decided.ShouldBe(expected: swapped);
        return !swapped;
    }

    private static bool ReachSwaps(long x)
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: Stash(Field));
        Phase07GatherTests.Barren(session: session);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: x, role: Local);
        session.Step(elapsedMilliseconds: 1);
        return Slot(session: session, slot: "backpack") is not null;
    }

    private static bool SevereRefused(int money)
    {
        FoundationSession session = Role(role: Local, stash: Stash(Plated));
        long field = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: Field);
        for (int index = 0; index < 12; index++)
        {
            _ = Into(session: session, containerId: field, definitionId: "IT-10", x: index % 5, y: index / 5 * 2,
                    quantity: 5);
        }

        int[] stacks = [.. Enumerable.Range(start: 0, count: 5).Select(selector: index => Math.Min(val1: 100,
                val2: money - index * 100))];
        for (int index = 0; index < stacks.Length; index++)
        {
            _ = Into(session: session, containerId: field, definitionId: "IT-01", x: 2 + index % 3,
                    y: 4 + index / 3, quantity: stacks[index]);
        }

        decimal weight = RunLocomotion.Load(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: Worker).Weight;
        weight.ShouldBe(expected: 28m - (500 - money) * 0.001m);
        session.Step(elapsedMilliseconds: 1);
        bool refused = Slot(session: session, slot: "body-armor") is null;
        if (!refused)
        {
            RunLocomotion.Load(inventory: session.Inventory, definitions: session.Definitions, survivorId: Worker)
                    .Weight.ShouldBe(expected: weight + 7);
        }

        return refused;
    }

    private static int BatConditionsRank(decimal first, decimal second)
    {
        FoundationSession session = Warrior(stash: Stash(Bat, Bat), left: Club, right: Club);
        long[] bats = [.. Phase07SaleTests.DirectStash(session: session, definitionId: Bat)
                .Select(selector: item => item.Id).Order()];
        Condition(session: session, itemId: bats[0], condition: first);
        Condition(session: session, itemId: bats[1], condition: second);
        long chosen = PlanOf(session: session, stash: true).First().ItemId;
        return Array.IndexOf(array: bats, value: chosen);
    }

    private static void EmptyBackpackMovesNothing()
    {
        FoundationSession session = Role(role: Local, stash: Stash(Field));
        long small = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: Small);
        RunInventory before = session.Inventory;
        session.Step(elapsedMilliseconds: 1);
        session.Inventory.Find(itemId: small).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.StashCell>();
        session.Inventory.Items.Select(selector: item => item.Location).OfType<RunInventory.ContainerCell>()
                .Select(selector: cell => cell.ContainerId).ShouldNotContain(expected: small);
        foreach (RunInventory.Item item in before.Items.Where(predicate: item => item.Id != small
                && item.Location is RunInventory.ContainerCell))
        {
            session.Inventory.Find(itemId: item.Id).ShouldNotBeNull().Location.ShouldBe(expected: item.Location);
        }
    }

    private static FoundationSession Contested()
    {
        FoundationSession session = Phase07ReservesTests.Start(stash: Stash(Bat, Club));
        Phase07ReservesTests.Place(session: session, survivorId: Phase07ReservesTests.Owner, x: 0);
        _ = Phase07ReservesTests.Wear(session: session, survivorId: Phase07ReservesTests.Owner, slot: "backpack",
                definitionId: Small);
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 0, role: Melee);
        var stash = new RunExternalAccess.Target(kind: RunWorld.Access.Stash, id: RunWorld.StashId);
        session.ItemActions.Submit(controller: Phase07ReservesTests.Control(), sequence: 1,
                request: new RunItemActions.Select(target: stash)).Status
                .ShouldBe(expected: RunItemActions.Status.Ready);
        return session;
    }

    private static void LeasedMidTripIsUntouched()
    {
        FoundationSession session = Phase07ReservesTests.Start();
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 20_000, role: Melee);
        session.Step(elapsedMilliseconds: 1000);
        Phase07ReservesTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.CollectingEquipment);
        _ = Phase07ReservesTests.Join(session: session);
        ImmutableArray<RunInventory.Item> carried = session.Inventory.CarriedBy(survivorId: Worker);
        for (int step = 0; step < 15; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        session.Inventory.CarriedBy(survivorId: Worker).ShouldBe(expected: carried);
    }

    private static void ManualChoiceIsReplaced()
    {
        FoundationSession session = Role(role: Melee, stash: Stash(Bat, Club));
        long bat = Phase07ReservesTests.Lowest(session: session, definitionId: Bat).Id;
        session.Step(elapsedMilliseconds: 1);
        long decided = Phase07ReservesTests.Now(session: session);
        Slot(session: session, slot: "left-hand").ShouldBe(expected: bat);
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.Deposit(inventory: inventory,
                definitions: definitions, expected: inventory.PathTo(itemId: bat).ShouldNotBeNull()) is { } freed
                ? RunStash.EquipNew(inventory: freed, definitions: definitions, population: population,
                        survivorId: Worker, slot: "left-hand", definitionId: "IT-03") : null).ShouldBeTrue();
        long knife = Slot(session: session, slot: "left-hand").ShouldNotBeNull();
        Phase07SafetyTests.StepTo(session: session, elapsed: decided + 19_999);
        Slot(session: session, slot: "left-hand").ShouldBe(expected: knife);
        session.Step(elapsedMilliseconds: 1);
        Slot(session: session, slot: "left-hand").ShouldBe(expected: bat);
        session.Inventory.Find(itemId: knife).ShouldNotBeNull().Location.ShouldBeOfType<RunInventory.StashCell>();
    }

    private static (long small, long field, long[] kept) FullField(FoundationSession session)
    {
        long small = Phase07ReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: Small);
        long field = Into(session: session, containerId: small, definitionId: Field, x: 0, y: 0);
        _ = Into(session: session, containerId: field, definitionId: Phase07ReservesTests.Bow, x: 0, y: 0);
        _ = Into(session: session, containerId: field, definitionId: Phase07ReservesTests.Bow, x: 2, y: 0);
        _ = Into(session: session, containerId: field, definitionId: Bat, x: 4, y: 0);
        _ = Into(session: session, containerId: field, definitionId: Phase07ReservesTests.Bow, x: 0, y: 4,
                rotated: true);
        _ = Into(session: session, containerId: field, definitionId: "IT-03", x: 4, y: 4);
        long[] kept =
        [
            Into(session: session, containerId: small, definitionId: Phase07ReservesTests.Berries, x: 3, y: 0,
                    quantity: 2),
            Into(session: session, containerId: small, definitionId: "IT-03", x: 3, y: 1),
        ];
        foreach ((string slot, int x, int y) in new[] { ("torso-clothing", 0, 0), ("torso-clothing", 1, 0),
                ("legs", 0, 0), ("legs", 1, 0), ("legs", 0, 1), ("legs", 1, 1) })
        {
            _ = Phase07RefillTests.Put(session: session, definitionId: "IT-01", quantity: 1, slot: slot, x: x, y: y);
        }

        return (small, field, kept);
    }

    private static void RestoreMatchesTwin()
    {
        FoundationSession restored = Trip();
        FoundationSession twin = Trip();
        byte[] first = restored.CaptureRunSnapshot();
        restored.TryRestoreRunSnapshot(data: first, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: first);
        for (int step = 0; step < 12; step++)
        {
            restored.Step(elapsedMilliseconds: 1000);
            twin.Step(elapsedMilliseconds: 1000);
        }

        Phase07RefillTests.Hands(inventory: restored.Inventory, id: Worker).ShouldBe(
                expected: Phase07RefillTests.Hands(inventory: twin.Inventory, id: Worker));
        Slot(session: restored, slot: "left-hand").ShouldNotBeNull();
        Phase07ReservesTests.Activity(session: restored, survivorId: Worker).DecidedAt.ShouldBe(
                expected: Phase07ReservesTests.Activity(session: twin, survivorId: Worker).DecidedAt);
    }

    private static FoundationSession Trip()
    {
        FoundationSession session = Phase07ReservesTests.Start();
        Phase07ReservesTests.Place(session: session, survivorId: Worker, x: 20_000, role: Melee);
        session.Step(elapsedMilliseconds: 2000);
        return session;
    }
}
