using System;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that things of an older save (<see cref="RunSavedLayout"/>) never stop a run and that a player can take them
/// out. Each test saves a run of the shipped game and opens it with other item definitions, as after an update.
/// </summary>
[Trait("Tier", "1")]
public sealed class OldLayoutTests
{
    /// <summary>
    /// Issue 39: a gatherer stands at the stash with berries whose size or stack limit is another one than in the save.
    /// The step never throws. The berries go into the stash where the present size fits, and without any room they stay
    /// carried and on the record. Each row has the present footprint, the present stack limit, and what the stash holds
    /// in the end.
    /// </summary>
    [Theory]
    [InlineData("a larger size", 2, 1, 10, 14)]
    [InlineData("a size without room", 11, 11, 10, 10)]
    [InlineData("a higher stack limit", 1, 1, 20, 14)]
    [InlineData("a lower stack limit", 1, 1, 3, 14)]
    public void Issue39_GathererWithAChangedFootprint_KeepsWorking(string change, int width, int height, int stack,
            int stored)
    {
        FoundationSession older = CampRolesTests.Camp();
        CampRolesTests.NoFood(session: older);
        CampRolesTests.Stock(session: older, definition: "IT-08", quantity: 10);
        (long berries, _, _) = CampRolesTests.Gatherer(session: older);
        CampRolesTests.Seed(session: older, id: Third, role: "gatherer", kind: CampActivityKind.Delivering,
                cargo: [berries]);
        FoundationSession session = Opened(older: older, present: Present(changes: Resized(id: "IT-08",
                width: width, height: height, stack: stack)));
        int most = 0;
        for (int step = 0; step < 20; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            most = Math.Max(val1: most, val2: RunStash.StashQuantity(inventory: session.Inventory,
                    definitionId: "IT-08"));
        }

        most.ShouldBe(expected: stored, customMessage: change);
        CampRolesTests.Activity(session: session, id: Third).Cargo.Contains(item: berries).ShouldBe(
                expected: stored == 10, customMessage: change);
    }

    /// <summary>
    /// Issue 39: the club of a warrior is longer than in the save, and the warrior becomes a gatherer at the stash. The
    /// club goes into the stash with its present size.
    /// </summary>
    [Fact]
    public void Issue39_RoleGearWithAChangedFootprint_IsStored()
    {
        FoundationSession older = CampRolesTests.Camp();
        long club = CampRolesTests.Warrior(session: older, id: Third);
        CampRecruitTests.Edit(session: older, edit: root => CampSafetyTests.People(root: root, name: "JobChanges").Add(
                item: Third));
        CampRecruitTests.Assign(session: older, role: "gatherer", ids: Third);
        FoundationSession session = Opened(older: older, present: Present(changes: Resized(id: "IT-04", width: 1,
                height: 5)));
        for (int step = 0; step < 20 && !CampRolesTests.Stashed(session: session, itemId: club); step++)
        {
            session.Step(elapsedMilliseconds: 250);
        }

        SurvivorsInventoryTests.Find(session: session, id: club).Location.ShouldBeOfType<StashCell>().Footprint
                .Height.ShouldBeOneOf(expected: [1, 5]);
    }

    /// <summary>
    /// A camp with every job goes on for a day and a night in a game where the goods are larger, the stacks lower, and
    /// the stash and the containers smaller. No step throws, all gear and all money are still there, and a worker has
    /// stored goods. Food goes down by one for each meal and wood never, so a loss in any step is seen. Both can grow.
    /// </summary>
    [Fact]
    public void OldLayout_OneCampDay_NeverStops()
    {
        FoundationSession older = CampCoherenceTests.Populated(read: CampCoherenceTests.Packaged);
        long[] gear = Gear(session: older);
        int money = Quantity(session: older, id: "IT-01");
        long next = older.Inventory.NextItemId;
        FoundationSession session = Opened(older: older, present: Present(stash: new GridSize(width: 8, height: 8),
                changes:
                [
                    Resized(id: "IT-01", stack: 100), Resized(id: "IT-02", width: 1, height: 3, stack: 20),
                    Resized(id: "IT-04", width: 1, height: 4), Resized(id: "IT-07", width: 2, height: 5),
                    Resized(id: "IT-08", width: 1, height: 2, stack: 6), Resized(id: "IT-09", width: 2, stack: 3),
                    Resized(id: "IT-10", width: 1, height: 1, stack: 4), Resized(id: "IT-27", width: 2, stack: 7),
                    Resized(id: "IT-28", width: 1, height: 2, stack: 8), Resized(id: "IT-29", width: 2, stack: 5),
                    Resized(id: "IT-11", storage: new GridSize(width: 1, height: 1)),
                    Resized(id: "IT-12", storage: new GridSize(width: 2, height: 1)),
                    Resized(id: "IT-23", height: 4, storage: new GridSize(width: 3, height: 3)),
                ]));
        session.Inventory.SavedLayout.ShouldNotBeNull().LegacyStash.ShouldBeTrue();
        long[] stored = [.. session.Inventory.InStash.Select(selector: item => item.Id)];
        foreach (long step in CampCoherenceTests.Schedule(from: CampCoherenceTests.Elapsed(session: session),
                to: 901_000))
        {
            (int food, int wood) = (Food(session: session), Quantity(session: session, id: "IT-27"));
            decimal? before = CampCoherenceTests.Elapsed(session: session);
            session.Step(elapsedMilliseconds: step);
            int meals = session.Population.Survivors.Count(predicate: row => row.EatAt > before);
            Food(session: session).ShouldBeGreaterThanOrEqualTo(expected: food - meals);
            Quantity(session: session, id: "IT-27").ShouldBeGreaterThanOrEqualTo(expected: wood);
        }

        Gear(session: session).Intersect(second: gear).ShouldBe(expected: gear);
        Quantity(session: session, id: "IT-01").ShouldBe(expected: money);
        session.Inventory.InStash.ShouldContain(elementPredicate: item => !stored.Contains(value: item.Id));
        session.Inventory.NextItemId.ShouldBeGreaterThan(expected: next);
    }

    /// <summary>A loaded run without old things has no saved rules, also after a day of work.</summary>
    [Fact]
    public void OrdinaryRun_HasNoLayout_AndNoCost()
    {
        FoundationSession session = CampCoherenceTests.Restore(data: CampCoherenceTests.Populated(
                read: CampCoherenceTests.Packaged).CaptureRunSnapshot(), read: CampCoherenceTests.Packaged);
        foreach (long step in CampCoherenceTests.Schedule(from: CampCoherenceTests.Elapsed(session: session),
                to: 901_000))
        {
            session.Step(elapsedMilliseconds: step);
            session.Inventory.SavedLayout.ShouldBeNull();
        }
    }

    /// <summary>The old gear of somebody who dies lies on the corpse as it was, also what is in the backpack.</summary>
    [Fact]
    public void Death_MovesOldGear_ToTheCorpse()
    {
        FoundationSession older = Older();
        SurvivorsMeleeTests.Enemy(session: older, id: "enemy", x: -7500, health: 1);
        long club = SurvivorsMeleeTests.Equip(session: older, id: "IT-04", slot: "left-hand", owner: "enemy").Id;
        long pack = SurvivorsMeleeTests.Equip(session: older, id: "IT-23", slot: "backpack", owner: "enemy").Id;
        InventoryItem money = CampSaleTests.Carry(session: older, definitionId: "IT-01", quantity: 5, owner: "enemy",
                slot: "backpack", x: 3, y: 3);
        FoundationSession session = Opened(older: older, present: Present(changes: [SmallPack, Resized(id: "IT-04",
                width: 1, height: 4)]));
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        SurvivorsInventoryTests.Find(session: session, id: club).Location.ShouldBeOfType<CorpseEquipment>();
        SurvivorsInventoryTests.Find(session: session, id: pack).Location.ShouldBeOfType<CorpseEquipment>();
        SurvivorsInventoryTests.Find(session: session, id: money.Id).ShouldBe(expected: money);
        Marks(session: session).ShouldBe(expected: [club, pack]);
    }

    /// <summary>
    /// The marks are in the next save too. After the last one is gone the run has no saved rules, and the next save
    /// calls nothing old.
    /// </summary>
    [Fact]
    public void Marks_SurviveASave()
    {
        FoundationSession older = Older();
        long bow = Placed(session: older, id: "IT-07", x: 8, y: 6).Id;
        long club = Placed(session: older, id: "IT-04", x: 7, y: 7).Id;
        RunDefinitions present = Present(changes: [LongBow, Resized(id: "IT-04", width: 1, height: 4)]);
        FoundationSession session = Opened(older: Opened(older: older, present: present), present: present);
        Marks(session: session).ShouldBe(expected: [bow, club]);
        MovedTo(session: session, id: bow, x: 0, y: 0).ShouldBeTrue();
        session = Opened(older: session, present: present);
        Marks(session: session).ShouldBe(expected: [club]);
        MovedTo(session: session, id: club, x: 2, y: 0).ShouldBeTrue();
        session.Inventory.SavedLayout.ShouldBeNull();
        Encoding.UTF8.GetString(bytes: session.CaptureRunSnapshot()).ShouldNotContain(expected: "\"Legacy\":true");
        Opened(older: session, present: present).Inventory.SavedLayout.ShouldBeNull();
    }

    /// <summary>
    /// A larger present stash is there after the first edit. A smaller one comes when the last thing outside of it is
    /// gone, and until then new things go only inside of it.
    /// </summary>
    [Fact]
    public void Stash_PresentGridLarger_IsUsed()
    {
        FoundationSession older = Older();
        long money = Placed(session: older, id: "IT-01", x: 9, y: 9).Id;
        var large = new GridSize(width: 12, height: 12);
        FoundationSession session = Opened(older: older, present: Present(stash: large));
        session.Inventory.StashGrid.ShouldBe(expected: new GridSize(width: 10, height: 10));
        MovedTo(session: session, id: money, x: 0, y: 0).ShouldBeTrue();
        session.Inventory.StashGrid.ShouldBe(expected: large);
        MovedTo(session: session, id: money, x: 11, y: 11).ShouldBeTrue();

        var small = new GridSize(width: 8, height: 8);
        session = Opened(older: older, present: Present(stash: small));
        long arrows = Placed(session: session, id: "IT-02", quantity: 5).Id;
        SurvivorsInventoryTests.Reject(session: session, edit: () => MovedTo(session: session, id: arrows, x: 8, y: 0));
        session.Inventory.StashGrid.ShouldBe(expected: new GridSize(width: 10, height: 10));
        MovedTo(session: session, id: money, x: 7, y: 7).ShouldBeTrue();
        session.Inventory.StashGrid.ShouldBe(expected: small);
        session.Inventory.SavedLayout.ShouldBeNull();
    }

    internal static readonly ItemDefinition LongBow = Resized(id: "IT-07", width: 2, height: 5);
    internal static readonly ItemDefinition SmallPack = Resized(id: "IT-23",
            storage: new GridSize(width: 2, height: 2));

    /// <summary>Starts a camp of the shipped game with an empty stash.</summary>
    internal static FoundationSession Older()
    {
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: RunWorld.Foundation, definitions: Present(), authoredCamp: true);
    }

    /// <summary>Adds an item to the first stash page.</summary>
    internal static InventoryItem Placed(FoundationSession session, string id, int quantity = 1, int x = 0, int y = 0)
    {
        ItemDefinition rule = session.Definitions.Items[id];
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: id, quantity: quantity,
                condition: rule.MaximumCondition, location: RunItemTransfer.Stash(definition: rule, page: 0,
                        x: x, y: y), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: item.Id + 1)).ShouldBeTrue();
        return item;
    }

    /// <summary>Moves an item with its present size to a cell of its stash page, or of the first one.</summary>
    internal static bool MovedTo(FoundationSession session, long id, int x, int y)
    {
        InventoryItem item = SurvivorsInventoryTests.Find(session: session, id: id);
        return SurvivorsInventoryTests.Move(session: session, source: item, target: SurvivorsInventoryTests.Cell(
                session: session, item: item, page: 0, x: x, y: y));
    }

    internal static long[] Marks(FoundationSession session)
    {
        return [.. session.Inventory.SavedLayout.ShouldNotBeNull().Items.Keys.Order()];
    }

    /// <summary>Gives a definition with another size, stack limit or storage.</summary>
    internal static ItemDefinition Resized(string id, int? width = null, int? height = null, int? stack = null,
            GridSize? storage = null)
    {
        ItemDefinition old = RunDefinitions.Default.Items[id];
        return new ItemDefinition(id: old.Id, footprint: new GridSize(width: width ?? old.Footprint.Width,
                height: height ?? old.Footprint.Height), maxStack: stack ?? old.MaxStack,
                weightKilograms: old.WeightKilograms, rotatable: old.Rotatable, slot: old.Slot,
                storage: storage ?? old.Storage, maximumCondition: old.MaximumCondition, appearance: old.Appearance);
    }

    /// <summary>Gives the shipped definitions with these changed items and another stash or depth.</summary>
    internal static RunDefinitions Present(GridSize? stash = null, int? levels = null,
            params ItemDefinition[] changes)
    {
        RunDefinitions shipped = RunDefinitions.Default;
        return new RunDefinitions(start: new StartSettings(survivorCount: shipped.SurvivorCount,
                role: shipped.InitialRole, outfit: shipped.StartingOutfit,
                stash: [], respawnDelay: shipped.RespawnDelay), survivors: new SurvivorSettings(
                        maximumHealth: shipped.MaximumHealth, maximumStamina: shipped.MaximumStamina,
                        refugeUnits: shipped.Ranges.RefugeUnits, dangerUnits: shipped.Ranges.DangerUnits,
                        locomotion: shipped.Locomotion, vitals: shipped.Vitals),
                inventory: new InventorySettings(stashGrid: stash ?? shipped.StashGrid,
                        maximumContainerLevels: levels ?? shipped.MaximumContainerLevels,
                        quickSlotCount: shipped.QuickSlotCount, localUnits: 3, stashUnits: 4,
                        lootEmptyDelay: shipped.LootEmptyDelay),
                items: changes.Aggregate(seed: shipped.Items, func: (all, row) => all.SetItem(key: row.Id, value: row)),
                food: shipped.Food, combat: shipped.Combat, camp: shipped.Camp);
    }

    /// <summary>Saves a run and opens it in a game with these definitions.</summary>
    internal static FoundationSession Opened(FoundationSession older, RunDefinitions present)
    {
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor",
                secret: "combat", world: RunWorld.Foundation, definitions: present, authoredCamp: true);
        session.TryRestoreRunSnapshot(data: older.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        return session;
    }

    private const string Third = "survivor-03";

    private static long[] Gear(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => session.Definitions.Items[item.DefinitionId]
                .MaxStack == 1).Select(selector: item => item.Id).Order()];
    }

    private static int Food(FoundationSession session)
    {
        return session.Inventory.Items.Where(predicate: item => session.Definitions.Food.ContainsKey(
                key: item.DefinitionId)).Sum(selector: item => item.Quantity);
    }

    private static int Quantity(FoundationSession session, string id)
    {
        return session.Inventory.Items.Where(predicate: item => StringComparer.Ordinal.Equals(x: item.DefinitionId,
                y: id)).Sum(selector: item => item.Quantity);
    }
}
