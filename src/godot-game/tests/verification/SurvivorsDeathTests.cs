using System.Linq;
using System.Threading.Tasks;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the host's death ownership and exact empty-loot lifetime.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsDeathTests
{
    /// <summary>A real lethal attack leaves the former survivor with no carried roots.</summary>
    [Fact]
    public void Phase06_E104_AdjacentActualBelongingsMoveToOneCorpse()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = Join(session: session);
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        InventoryItem ammo = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand",
                quantity: 3);
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        InventoryItem pouch = Store(session: session, id: "IT-22", container: bag, quantity: 1, x: 0);
        InventoryItem money = Store(session: session, id: "IT-01", container: pouch, quantity: 47, x: 0);
        InventoryItem berries = Store(session: session, id: "IT-08", container: pouch, quantity: 4, x: 1);
        session.TryEditInventory(edit: (inventory, definitions, _) => RunQuickReferences.Assign(inventory: inventory,
                definitions: definitions, survivorId: SurvivorsMeleeTests.Owner, slot: 1, itemId: berries.Id))
                .ShouldBeTrue();
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                aim: new CombatAim(x: 10000, y: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7000);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 5, stamina: 100).ShouldBeTrue();
        long[] union = [.. session.Inventory.Items.Select(selector: item => item.Id)];
        long[] owned = [.. session.Inventory.CarriedBy(survivorId: SurvivorsMeleeTests.Owner)
                .Select(selector: item => item.Id).Order()];
        long revision = session.Snapshot.Revision;
        DamageHit hit = session.AttackUncontrolled(survivorId: "enemy", sequence: 1).Hits.Single();
        hit.Lethal.ShouldBeTrue();
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        session.Inventory.CarriedBy(survivorId: SurvivorsMeleeTests.Owner).ShouldBeEmpty();
        session.Population.FindLease(bindingId: "local").ShouldBeNull();
        session.ItemActions.Read(controller: SurvivorsMeleeTests.Control()).ShouldBeNull();
        session.Inventory.QuickReferences.ShouldBeEmpty();
        LootDeath death = Loot(session: session).Deaths[SurvivorsMeleeTests.Owner];
        ItemActionView corpse = Open(session: session, controller: guest, id: death.CorpseId);
        corpse.External.Select(selector: item => item.Id).ShouldBe(expected: owned);
        session.Inventory.Items.Select(selector: item => item.Id).ShouldBe(expected: union);
        session.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 159);
        session.Inventory.Find(itemId: ammo.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        session.Inventory.Find(itemId: money.Id).ShouldBeSameAs(expected: money);
        session.Inventory.Find(itemId: berries.Id).ShouldBeSameAs(expected: berries);
        session.Inventory.PathTo(itemId: money.Id).ShouldNotBeNull().Root.ShouldBe(expected:
                new CorpseEquipment(corpseId: death.CorpseId, slot: "backpack"));
    }

    /// <summary>Empty corpses expire at the deadline, while a broken belonging prevents expiry.</summary>
    [Fact]
    public void Phase06_E105_EmptyAndNonemptyCorpsesHaveDifferentLifetimes()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "empty", x: -7500, health: 1);
        SurvivorsMeleeTests.Enemy(session: session, id: "full", x: -7400, health: 1);
        InventoryItem broken = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand",
                owner: "full", condition: 0);
        Kill(session: session, victim: "empty");
        session.Step(elapsedMilliseconds: 700);
        Kill(session: session, victim: "full", sequence: 2);
        string empty = Loot(session: session).Deaths["empty"].CorpseId;
        string full = Loot(session: session).Deaths["full"].CorpseId;
        session.Step(elapsedMilliseconds: 179299);
        Loot(session: session).Targets[empty].EmptySince.ShouldBe(expected: 0);
        Loot(session: session).Targets[full].EmptySince.ShouldBeNull();
        session.Step(elapsedMilliseconds: 1);
        Loot(session: session).Targets.ContainsKey(key: empty).ShouldBeFalse();
        session.Step(elapsedMilliseconds: 360000);
        ItemActionView contents = Open(session: session, controller: SurvivorsMeleeTests.Control(), id: full);
        contents.External.Single().Id.ShouldBe(expected: broken.Id);
        contents.External.Single().Condition.ShouldBe(expected: 0);
    }

    /// <summary>Two controllers contest the last hostile belonging and only one receives it.</summary>
    [Fact]
    public async Task Phase06_E106_LastCorpseTransferCommitsOnce()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = Join(session: session);
        ItemActionController host = SurvivorsMeleeTests.Control();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500, health: 1);
        InventoryItem item = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand",
                owner: "enemy", condition: 12.5m);
        Kill(session: session, victim: "enemy");
        string corpse = Loot(session: session).Deaths["enemy"].CorpseId;
        _ = Open(session: session, controller: host, id: corpse);
        _ = Open(session: session, controller: guest, id: corpse);
        ItemPath source = Path(session: session, itemId: item.Id);
        PlaceItemRequest first = HandPlacement(source: source, owner: SurvivorsMeleeTests.Owner);
        PlaceItemRequest second = HandPlacement(source: source, owner: "survivor-02");
        Task<ItemActionOutcome> left = Task.Run(function: () => session.ItemActions.Submit(controller: host,
                sequence: 2, request: first), cancellationToken: TestContext.Current.CancellationToken);
        Task<ItemActionOutcome> right = Task.Run(function: () => session.ItemActions.Submit(controller: guest,
                sequence: 2, request: second), cancellationToken: TestContext.Current.CancellationToken);
        ItemActionOutcome[] results = await Task.WhenAll(tasks: [left, right]);
        results.Count(predicate: result => result.Status == ItemActionStatus.Applied).ShouldBe(expected: 1);
        results.Single(predicate: result => result.Status == ItemActionStatus.StaleItem).View
                .ShouldNotBeNull().External.ShouldBeEmpty();
        session.Inventory.Items.Single(predicate: record => record.Id == item.Id).Condition
                .ShouldBe(expected: 12.5m);
        Loot(session: session).Targets[corpse].EmptySince.ShouldBe(expected: 0);
    }

    /// <summary>A real explicit drop creates and reuses one physical pile at the same contact.</summary>
    [Fact]
    public void Phase06_E107_ExplicitDropCreatesARealPileWithActualRoots()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController controller = SurvivorsMeleeTests.Control();
        Loot(session: session).Targets.ShouldBeEmpty();
        InventoryItem shirt = session.Inventory.Items[0];
        InventoryItem pants = session.Inventory.Items[1];
        Drop(session: session, source: Path(session: session, itemId: shirt.Id), sequence: 1);
        string pile = Loot(session: session).Targets.Single().Key;
        Loot(session: session).Targets[pile].EmptySince.ShouldBeNull();
        Drop(session: session, source: Path(session: session, itemId: pants.Id), sequence: 2);
        Loot(session: session).Targets.Single().Key.ShouldBe(expected: pile);
        ItemActionView contents = Open(session: session, controller: controller, id: pile, sequence: 3,
                kind: WorldAccess.Pile);
        contents.External.Select(selector: item => item.Id).ShouldBe(expected: [shirt.Id, pants.Id]);
        session.Step(elapsedMilliseconds: 180000);
        Loot(session: session).Targets.Single().Key.ShouldBe(expected: pile);
    }

    /// <summary>A repeated lethal command cannot resurrect an expired corpse or duplicate its death receipt.</summary>
    [Fact]
    public void Phase06_E108_ExpiredCorpseDoesNotReappearFromItsLethalReceipt()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500, health: 1);
        Kill(session: session, victim: "enemy");
        LootDeath receipt = Loot(session: session).Deaths.Single().Value;
        session.Step(elapsedMilliseconds: 180000);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Replayed.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 0);
        Loot(session: session).Targets.ShouldBeEmpty();
        Loot(session: session).Deaths.Single().Value.ShouldBeSameAs(expected: receipt);
        session.Inventory.Items.Any(predicate: item => item.Location is CorpseEquipment)
                .ShouldBeFalse();
    }

    /// <summary>Refilling before expiry cancels the clock, and re-emptying starts a new interval.</summary>
    [Fact]
    public void Phase06_E109_RefillingAndReEmptyingRespectTheHostOrder()
    {
        var anchor = new WorldAnchor(id: "old-pile", contact: new WorldPoint(x: -8000, y: 0),
                kind: WorldAccess.Pile);
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [], blockers: [], hostiles: [], anchors: [anchor]);
        FoundationSession session = SurvivorsMeleeTests.Start(world: world);
        ItemActionController host = SurvivorsMeleeTests.Control();
        InventoryItem shirt = session.Inventory.Items[0];
        session.Step(elapsedMilliseconds: 179999);
        Drop(session: session, source: Path(session: session, itemId: shirt.Id), sequence: 1, pile: "old-pile");
        session.Step(elapsedMilliseconds: 1);
        Loot(session: session).Targets["old-pile"].EmptySince.ShouldBeNull();
        _ = Open(session: session, controller: host, id: "old-pile", sequence: 2, kind: WorldAccess.Pile);
        ItemPath dropped = Path(session: session, itemId: shirt.Id);
        var take = new PlaceItemRequest(expected: dropped, token: 2,
                destination: new Equipment(survivorId: SurvivorsMeleeTests.Owner, slot: "torso-clothing"));
        session.ItemActions.Submit(controller: host, sequence: 3, request: take).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        Loot(session: session).Targets["old-pile"].EmptySince.ShouldBe(expected: 180000);
        session.Step(elapsedMilliseconds: 179999);
        Loot(session: session).Targets.ContainsKey(key: "old-pile").ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        ItemActionOutcome stale = session.ItemActions.Submit(controller: host, sequence: 4, request: take);
        stale.Status.ShouldBe(expected: ItemActionStatus.AccessLost);
        stale.View.ShouldNotBeNull().Selection.ShouldBeNull();
        Loot(session: session).Targets.ShouldBeEmpty();
    }

    /// <summary>A swept lethal impact and its empty expiry preserve their fractional authoritative time.</summary>
    [Fact]
    public void Phase06_E110_FractionalProjectileDeathAndExpiryUseOnePublication()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -5499.5m, health: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand");
        BowShots.Loose(session: session, aim: new CombatAim(x: 10000, y: SurvivorsMeleeTests.LevelAim)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 91);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        LootDeath death = Loot(session: session).Deaths.Single().Value;
        death.At.ShouldBe(expected: BowShots.FullDraw + 90.02m);
        Loot(session: session).Targets[death.CorpseId].EmptySince.ShouldBe(expected: death.At);
        SurvivorsMeleeTests.Survivor(session: session, id: "enemy").Health.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 179999);
        Loot(session: session).Targets.ContainsKey(key: death.CorpseId).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        Loot(session: session).Targets.ShouldBeEmpty();
    }

    internal static LootState Loot(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: current => current?.Loot).ShouldNotBeNull();
    }

    /// <summary>
    /// Lets the run remember a survivor for a player that it does not know yet, by default the first free one. The
    /// player then gets exactly this one when it joins, as after an earlier visit. A test of the draw, or of the kind
    /// of an entry, must not use it.
    /// </summary>
    internal static void Remember(FoundationSession session, string player, string? survivor = null)
    {
        if (session.Persistence.Links.Find(player: player) is null
                && (survivor ?? session.Population.Candidates().FirstOrDefault()?.Id) is { } wanted)
        {
            session.Persistence.Links = session.Persistence.Links.With(player: player, survivor: wanted);
        }
    }

    internal static ItemActionController Join(FoundationSession session, string binding = "guest")
    {
        Remember(session: session, player: binding + "-player");
        session.AddParticipant(bindingId: binding, playerId: binding + "-player", actorId: binding + "-actor",
                label: binding).ShouldBeTrue();
        session.MarkReady(bindingId: binding).ShouldBeTrue();
        return new ItemActionController(sessionId: "combat", bindingId: binding,
                generation: session.Population.FindLease(bindingId: binding).ShouldNotBeNull().Generation);
    }

    private static void Kill(FoundationSession session, string victim, long sequence = 1)
    {
        DamageHit hit = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence).Hits.Single();
        hit.TargetId.ShouldBe(expected: victim);
        hit.Lethal.ShouldBeTrue();
    }

    private static ItemActionView Open(FoundationSession session, ItemActionController controller, string id,
            long sequence = 1, WorldAccess kind = WorldAccess.Corpse)
    {
        var target = new ExternalAccessTarget(kind: kind, id: id);
        ItemActionOutcome result = session.ItemActions.Submit(controller: controller, sequence: sequence,
                request: new SelectTargetRequest(target: target));
        result.Status.ShouldBe(expected: ItemActionStatus.Ready);
        return result.View.ShouldNotBeNull();
    }

    private static ItemPath Path(FoundationSession session, long itemId)
    {
        return session.Inventory.PathTo(itemId: itemId).ShouldNotBeNull();
    }

    private static PlaceItemRequest HandPlacement(ItemPath source, string owner)
    {
        return new PlaceItemRequest(expected: source, token: 1,
                destination: new Equipment(survivorId: owner, slot: "left-hand"));
    }

    private static void Drop(FoundationSession session, ItemPath source, long sequence,
            string? pile = null)
    {
        session.ItemActions.Submit(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                request: new DropItemRequest(expected: source, pileId: pile)).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
    }

    private static InventoryItem Store(FoundationSession session, string id, InventoryItem container,
            int quantity, int x)
    {
        ItemDefinition rule = session.Definitions.Items[id];
        ContainerCell pocket = RunItemTransfer.Container(definition: rule,
                containerId: container.Id, x: x, y: 0);
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: id, quantity: quantity,
                condition: rule.MaximumCondition, location: pocket, storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item;
    }
}
