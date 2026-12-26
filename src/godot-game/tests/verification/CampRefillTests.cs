using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the shared survivor combat supply operations beside RunCombat (B-19, AC-20): the empty arrow hand refill,
/// stowing, persistent drop piles and the fallback to a carried melee weapon or fists, plus their upkeep wiring.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampRefillTests
{
    /// <summary>The lowest-ID carried reserve stack moves whole into the empty hand beside a held bow.</summary>
    [Fact]
    public void Refill_EmptyArrowHand_MovesTheLowestReserveStack()
    {
        FoundationSession session = CampReservesTests.Start();
        long bow = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        long twelve = Put(session: session, definitionId: Arrows, quantity: 12, slot: "legs", x: 0);
        _ = Put(session: session, definitionId: Arrows, quantity: 30, slot: "legs", x: 1);
        RunInventory refilled = Under(session: session, action: root => RunCombatRefill.Refill(
                inventory: root.Inventory, definitions: root.Definitions, population: root.Population,
                survivorId: Worker, excluded: [])).ShouldNotBeNull();
        InventoryItem hand = refilled.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull();
        hand.Id.ShouldBe(expected: twelve);
        hand.Quantity.ShouldBe(expected: 12);
        refilled.Equipped(survivorId: Worker, slot: "left-hand").ShouldNotBeNull().Id.ShouldBe(expected: bow);
        CarriedArrows(inventory: refilled).ShouldBe(expected: CarriedArrows(inventory: session.Inventory));
        refilled.NextItemId.ShouldBe(expected: session.Inventory.NextItemId);
        RunInventoryRules.IsValid(inventory: refilled, definitions: session.Definitions,
                population: session.Population).ShouldBeTrue();
    }

    /// <summary>No bow, a filled arrow hand, no reserve, a broken bow or an excluded reserve give null.</summary>
    [Fact]
    public void Refill_NothingToDo_ReturnsNull()
    {
        FoundationSession session = CampReservesTests.Start();
        long reserve = Put(session: session, definitionId: Arrows, quantity: 12, slot: "legs", x: 0);
        RefillOf(session: session, excluded: []).ShouldBeNull();
        _ = SurvivorsMeleeTests.Equip(session: session, id: CampReservesTests.Bow, slot: "left-hand", owner: Worker,
                condition: 0);
        RefillOf(session: session, excluded: []).ShouldBeNull();
        FoundationSession usable = CampReservesTests.Start();
        long held = Put(session: usable, definitionId: Arrows, quantity: 12, slot: "legs", x: 0);
        _ = CampReservesTests.Wear(session: usable, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        RefillOf(session: usable, excluded: [held]).ShouldBeNull();
        _ = SurvivorsMeleeTests.Equip(session: usable, id: Arrows, slot: "right-hand", owner: Worker, quantity: 3);
        RefillOf(session: usable, excluded: []).ShouldBeNull();
        FoundationSession empty = CampReservesTests.Start();
        _ = CampReservesTests.Wear(session: empty, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        RefillOf(session: empty, excluded: []).ShouldBeNull();
        session.Inventory.Find(itemId: reserve).ShouldNotBeNull().Quantity.ShouldBe(expected: 12);
    }

    /// <summary>Stowing takes the lowest container ID, then row and column, unrotated first; identity stays.</summary>
    [Fact]
    public void Stow_FreeCell_KeepsIdentityAndCondition()
    {
        FoundationSession session = CampReservesTests.Start();
        long knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "right-hand", owner: Worker,
                condition: 77.5m).Id;
        long club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: Worker,
                condition: 12.25m).Id;
        Stowed(session: session, itemId: club).ShouldBeNull();
        long backpack = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: "IT-23");
        long shirt = session.Inventory.Equipped(survivorId: Worker, slot: "torso-clothing").ShouldNotBeNull().Id;
        RunInventory clubbed = Stowed(session: session, itemId: club).ShouldNotBeNull();
        clubbed.Find(itemId: club).ShouldNotBeNull().Location.ShouldBe(expected: new ContainerCell(
                containerId: backpack, x: 0, y: 0, rotated: false,
                footprint: new GridSize(width: 1, height: 3)));
        clubbed.Find(itemId: club).ShouldNotBeNull().Condition.ShouldBe(expected: 12.25m);
        RunInventory knifed = Stowed(session: session, itemId: knife).ShouldNotBeNull();
        InventoryItem stowed = knifed.Find(itemId: knife).ShouldNotBeNull();
        stowed.Location.ShouldBe(expected: new ContainerCell(containerId: shirt, x: 0, y: 0,
                rotated: true, footprint: new GridSize(width: 2, height: 1)));
        stowed.Condition.ShouldBe(expected: 77.5m);
        knifed.NextItemId.ShouldBe(expected: session.Inventory.NextItemId);
    }

    /// <summary>A bow without arrows is stowed first, then the preferred machete takes the freed hand.</summary>
    [Fact]
    public void Fallback_BowWithoutArrows_EquipsBestCarriedMelee()
    {
        FoundationSession session = CampReservesTests.Start();
        long backpack = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack",
                definitionId: "IT-23");
        long knife = Put(session: session, definitionId: "IT-03", quantity: 1, slot: "backpack", x: 0);
        long machete = Put(session: session, definitionId: "IT-05", quantity: 1, slot: "backpack", x: 1);
        long bow = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "right-hand",
                definitionId: CampReservesTests.Bow);
        CombatRefillResult result = FallbackOf(session: session).ShouldNotBeNull();
        RunInventory inventory = result.Inventory;
        inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBeOfType<ContainerCell>()
                .ContainerId.ShouldBe(expected: backpack);
        inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id.ShouldBe(expected: machete);
        inventory.Find(itemId: knife).ShouldNotBeNull().Location.ShouldBeOfType<ContainerCell>();
        result.World.ShouldBeSameAs(expected: CampReservesTests.Root(session: session).World);
        RunCombatRefill.Ready(inventory: inventory, definitions: session.Definitions, survivorId: Worker)
                .ShouldBeTrue();
    }

    /// <summary>With no fitting cell the bow drops into a new pile at the contact; a pile there is reused.</summary>
    [Fact]
    public void Fallback_NoStowSpace_DropsBowToAPile()
    {
        FoundationSession session = CampReservesTests.Start();
        long bow = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        RunPublication root = CampReservesTests.Root(session: session);
        RunSurvivor owner = CampSafetyTests.Find(root: root, id: Worker);
        var point = new WorldPoint(x: root.World.ActorContact(survivor: owner).X, y: 0);
        CombatRefillResult result = FallbackOf(session: session).ShouldNotBeNull();
        result.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBe(
                expected: new Ground(pileId: "survivor-02.drop.1"));
        result.World.Anchors.ShouldContain(expected: new WorldAnchor(id: "survivor-02.drop.1", contact: point,
                kind: WorldAccess.Pile));
        Hands(inventory: result.Inventory, id: Worker).ShouldBe(expected: [null, null]);
        RunCombatRefill.Ready(inventory: result.Inventory, definitions: session.Definitions, survivorId: Worker)
                .ShouldBeTrue();
        RunWorld piled = root.World.WithAnchors(anchors: root.World.Anchors.Add(item: new WorldAnchor(
                id: "old-pile", contact: point, kind: WorldAccess.Pile)));
        CombatRefillResult reused = RunCombatRefill.DropToPile(inventory: root.Inventory, world: piled,
                loot: root.Loot, owner: owner, itemId: bow).ShouldNotBeNull();
        reused.World.ShouldBeSameAs(expected: piled);
        reused.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBe(
                expected: new Ground(pileId: "old-pile"));
    }

    /// <summary>A broken bat is stowed for a carried club; two broken weapons free the left hand for fists.</summary>
    [Fact]
    public void Fallback_BrokenMeleeWeapon_SwapsUsableCarriedWeapon()
    {
        FoundationSession session = CampReservesTests.Start();
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "backpack", definitionId: "IT-23");
        long club = Put(session: session, definitionId: "IT-04", quantity: 1, slot: "backpack", x: 0);
        long bat = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand", owner: Worker,
                condition: 0).Id;
        RunInventory swapped = FallbackOf(session: session).ShouldNotBeNull().Inventory;
        swapped.Find(itemId: bat).ShouldNotBeNull().Location.ShouldBeOfType<ContainerCell>();
        swapped.Find(itemId: bat).ShouldNotBeNull().Condition.ShouldBe(expected: 0m);
        swapped.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id.ShouldBe(expected: club);
        FoundationSession bare = CampReservesTests.Start();
        long knife = SurvivorsMeleeTests.Equip(session: bare, id: "IT-03", slot: "left-hand", owner: Worker,
                condition: 0).Id;
        long broken = SurvivorsMeleeTests.Equip(session: bare, id: "IT-04", slot: "right-hand", owner: Worker,
                condition: 0).Id;
        RunInventory fists = FallbackOf(session: bare).ShouldNotBeNull().Inventory;
        fists.Equipped(survivorId: Worker, slot: "left-hand").ShouldBeNull();
        fists.Find(itemId: knife).ShouldNotBeNull().Location.ShouldBeOfType<ContainerCell>();
        fists.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id.ShouldBe(expected: broken);
        RunCombatRefill.Ready(inventory: fists, definitions: bare.Definitions, survivorId: Worker).ShouldBeTrue();
    }

    /// <summary>A usable bow with an arrow hand or a usable melee weapon in a hand needs no fallback.</summary>
    [Fact]
    public void Fallback_ReadyLoadout_ReturnsNull()
    {
        FoundationSession archer = CampReservesTests.Start();
        _ = CampReservesTests.Wear(session: archer, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        _ = SurvivorsMeleeTests.Equip(session: archer, id: Arrows, slot: "right-hand", owner: Worker, quantity: 4);
        FallbackOf(session: archer).ShouldBeNull();
        FoundationSession fighter = CampReservesTests.Start();
        _ = CampReservesTests.Wear(session: fighter, survivorId: Worker, slot: "right-hand", definitionId: "IT-04");
        FallbackOf(session: fighter).ShouldBeNull();
    }

    /// <summary>A defending archer without arrows drops its bow into an adopted pile, then uses fists.</summary>
    [Fact]
    public void UpkeepAct_DefendingArcher_FallsBackAndPileIsAdopted()
    {
        ArcherDropPersists();
    }

    /// <summary>
    /// A defending archer aims at the middle of the target body, 1 000 subunits above its feet contact, and its
    /// arrow leaves from the release height above its own feet, so the shot flies close to level.
    /// </summary>
    [Fact]
    public void ActionPhase_DefendingArcher_AimsAtTheBodyCentre()
    {
        RunTrajectoryContact.CentreSubunits.ShouldBe(expected: 1000);
        FoundationSession session = CampReservesTests.Start();
        CampReservesTests.Place(session: session, survivorId: Worker, x: -8000, role: "warrior-archer");
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "right-hand",
                definitionId: Arrows);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -2000);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = CampReservesTests.Root(session: session);
        CampReservesTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: CampActivityKind.Defending);
        (decimal x, decimal y) from = RunCombat.Contact(world: root.World,
                survivor: CampReservesTests.Survivor(session: session, id: Worker));
        (decimal x, decimal y) to = RunCombat.Contact(world: root.World,
                survivor: CampReservesTests.Survivor(session: session, id: "hostile-1"));
        ProjectileArrow arrow = root.Combat.Arrows.ShouldHaveSingleItem();
        (arrow.SourceId, arrow.LaunchedAt).ShouldBe(expected: (Worker, (decimal)root.ElapsedMilliseconds));
        (arrow.Aim.X, arrow.Aim.Y).ShouldBe(expected: ((double)to.x, (double)to.y + 1000));
        arrow.Position.ShouldBe(expected: (from.x, from.y + 1600));
        session.Step(elapsedMilliseconds: 1000);
        ProjectileImpact impact = CampReservesTests.Root(session: session).Combat.Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId).ShouldBe(expected: (ProjectileKind.Survivor, "hostile-1"));
    }

    /// <summary>An authored hunter's spent hand refills each Step; leased and plain survivors never refill.</summary>
    [Fact]
    public void UpkeepAct_HunterArrowHand_RefillsEveryStep()
    {
        FoundationSession session = CampReservesTests.Start();
        CampReservesTests.Place(session: session, survivorId: Worker, x: -8000, role: "hunter");
        _ = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        long first = Put(session: session, definitionId: Arrows, quantity: 5, slot: "legs", x: 0);
        long second = Put(session: session, definitionId: Arrows, quantity: 7, slot: "legs", x: 1);
        _ = CampReservesTests.Wear(session: session, survivorId: Owner, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        long owned = Put(session: session, definitionId: Arrows, quantity: 6, slot: "legs", x: 0, owner: Owner);
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id
                .ShouldBe(expected: first);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: item => item.Id == first))).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull().Id
                .ShouldBe(expected: second);
        session.Inventory.Equipped(survivorId: Owner, slot: "right-hand").ShouldBeNull();
        session.Inventory.Find(itemId: owned).ShouldNotBeNull().Location
                .ShouldBeOfType<ContainerCell>();
        var plain = new FoundationSession(sessionId: CampReservesTests.SessionId, playerId: "host",
                actorId: "actor", secret: CampReservesTests.SessionId, world: RunWorld.Foundation);
        plain.Step(elapsedMilliseconds: 1000);
        _ = CampReservesTests.Wear(session: plain, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        _ = Put(session: plain, definitionId: Arrows, quantity: 5, slot: "legs", x: 0);
        plain.Step(elapsedMilliseconds: 1000);
        plain.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldBeNull();
    }

    internal const string Owner = CampReservesTests.Owner;
    internal const string Worker = CampReservesTests.Worker;
    internal const string Arrows = CampReservesTests.Arrows;

    /// <summary>
    /// Runs the defending-archer drop: the bow lies in an adopted Ground pile after one Step, the first strike uses
    /// fists as soon as they reach the hostile, the session restores, and the pile still holds the bow after 60 s of
    /// Steps.
    /// </summary>
    /// <remarks>
    /// The right side keeps the archer away from the second hostile, and the margin is thin. The archer fights the
    /// first hostile from -2 u, 17 u from the second one at -19 u, and a warrior answers at 15 u
    /// (<c>threatEngagementUnits</c>). With a value of 17 it would kill the second hostile too and haul the bow away.
    /// The second hostile cannot stand farther out: it keeps the camp from hauling only within 12 u of the pile at
    /// -8 u, and it is at 11 u.
    /// </remarks>
    internal static void ArcherDropPersists()
    {
        FoundationSession session = CampReservesTests.Start();
        CampReservesTests.Place(session: session, survivorId: Worker, x: -8000, role: "warrior-archer");
        WarriorAllocationTests.Rows(session: session, sides: [(Worker, SiteSide.Right)]);
        long bow = CampReservesTests.Wear(session: session, survivorId: Worker, slot: "left-hand",
                definitionId: CampReservesTests.Bow);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -2000);
        session.Step(elapsedMilliseconds: 1000);
        CampReservesTests.Activity(session: session, survivorId: Worker).Kind
                .ShouldBe(expected: CampActivityKind.Defending);
        const string Pile = "survivor-02.drop.1";
        session.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBe(
                expected: new Ground(pileId: Pile));
        CampReservesTests.Root(session: session).Loot.Targets.ShouldContainKey(key: Pile);
        LootIds(session: session).Contains(value: Pile, comparer: StringComparer.Ordinal).ShouldBeTrue();
        RunSurvivor striker = CampReservesTests.Survivor(session: session, id: Worker);
        for (int step = 0; step < 10 && striker.StrikeAt is null; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            striker = CampReservesTests.Survivor(session: session, id: Worker);
        }

        CampReservesTests.Survivor(session: session, id: "hostile-1").Health.ShouldBe(expected: 92);
        striker.StrikeAt.ShouldBe(expected: CampReservesTests.Now(session: session));
        (striker.AttackAvailableAt - striker.StrikeAt).ShouldBe(expected: session.Definitions.Combat.Fists.Interval);
        Hands(inventory: session.Inventory, id: Worker).ShouldBe(expected: [null, null]);
        byte[] saved = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        CampSafetyTests.Threat(session: session, id: "hostile-2", x: -19_000);
        for (int step = 0; step < 60; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        session.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBe(
                expected: new Ground(pileId: Pile));
        LootIds(session: session).Contains(value: Pile, comparer: StringComparer.Ordinal).ShouldBeTrue();
    }

    /// <summary>Creates one item at an exact cell of one of the survivor's equipped containers.</summary>
    internal static long Put(FoundationSession session, string definitionId, int quantity, string slot, int x,
            int y = 0, string owner = Worker)
    {
        return CampSaleTests.Carry(session: session, definitionId: definitionId, quantity: quantity, owner: owner,
                slot: slot, x: x, y: y).Id;
    }

    /// <summary>Runs one read under the session's inventory authority.</summary>
    internal static T Under<T>(FoundationSession session, Func<RunPublication, T> action)
    {
        return session.UnderInventoryAuthority(action: root => action(arg: root.ShouldNotBeNull()));
    }

    /// <summary>Sums the worker's carried arrows.</summary>
    internal static int CarriedArrows(RunInventory inventory, string id = Worker)
    {
        return inventory.CarriedBy(survivorId: id).Where(predicate: RunCombatRefill.IsArrow)
                .Sum(selector: item => item.Quantity);
    }

    /// <summary>Lists the public Loot row IDs.</summary>
    internal static string?[] LootIds(FoundationSession session)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Loot")
                .EnumerateArray().Select(selector: row => row.GetProperty(propertyName: "Id").GetString())];
    }

    /// <summary>Lists the item IDs in the survivor's left and right hands.</summary>
    internal static long?[] Hands(RunInventory inventory, string id)
    {
        return [.. RunCombatRefill.Hands.Select(selector: hand => inventory.Equipped(survivorId: id, slot: hand)?.Id)];
    }

    private static RunInventory? RefillOf(FoundationSession session, ImmutableHashSet<long> excluded)
    {
        return Under(session: session, action: root => RunCombatRefill.Refill(inventory: root.Inventory,
                definitions: root.Definitions, population: root.Population, survivorId: Worker, excluded: excluded));
    }

    private static RunInventory? Stowed(FoundationSession session, long itemId)
    {
        return Under(session: session, action: root => RunCombatRefill.Stow(inventory: root.Inventory,
                definitions: root.Definitions, population: root.Population, survivorId: Worker, itemId: itemId));
    }

    private static CombatRefillResult? FallbackOf(FoundationSession session)
    {
        return Under(session: session, action: root => RunCombatRefill.Fallback(current: root,
                survivor: CampSafetyTests.Find(root: root, id: Worker),
                meleePreference: root.Definitions.Camp.Jobs.Equipment.MeleePreference, excluded: []));
    }
}
