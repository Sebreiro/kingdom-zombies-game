using System.Linq;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a player that is down can do with items: it moves its own ones, and it takes nothing from outside and
/// gives nothing away until it stands again.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightDownGearTests
{
    /// <summary>
    /// A move between the player and another place is refused like every other action of a body that is down, and
    /// nothing changes. The same move works when the player stands.
    /// </summary>
    [Theory]
    [InlineData("take", "Stash", RunWorld.StashId)]
    [InlineData("take", "Corpse", Corpse)]
    [InlineData("take", "Pile", Pile)]
    [InlineData("take", "Npc", Person)]
    [InlineData("quick take", "Stash", RunWorld.StashId)]
    [InlineData("quick take", "Corpse", Corpse)]
    [InlineData("quick take", "Pile", Pile)]
    [InlineData("quick take", "Npc", Person)]
    [InlineData("quick give", "Stash", RunWorld.StashId)]
    [InlineData("merge", "Stash", RunWorld.StashId)]
    [InlineData("drop", "Pile", Pile)]
    [InlineData("drop", "Pile", null)]
    public void Down_MoveFromOrToAnotherPlace_IsRefused(string move, string kind, string? id)
    {
        FoundationSession session = Start();
        InventoryItem own = Berries(session: session);
        InventoryItem outside = Outside(session: session, kind: kind, id: id ?? Pile);
        if (id is not null)
        {
            Select(session: session, kind: kind, id: id).ShouldBe(expected: ItemActionStatus.Ready);
        }

        FightDriver.Throw(session: session, id: Owner);
        ItemActionRequest request = Request(session: session, move: move, own: own, outside: outside, pile: id);
        FoundationSnapshot before = session.Snapshot;
        RunInventory items = session.Inventory;
        ItemActionOutcome refused = Submit(session: session, sequence: 2, request: request);
        (refused.Status, refused.Replayed).ShouldBe(expected: (ItemActionStatus.Rejected, false));
        Submit(session: session, sequence: 2, request: request).Status.ShouldBe(expected: ItemActionStatus.Rejected);
        session.Inventory.ShouldBeSameAs(expected: items);
        session.Snapshot.ShouldBeSameAs(expected: before);
        session.Step(elapsedMilliseconds: 1399);
        Submit(session: session, sequence: 3, request: request).Status.ShouldBe(expected: ItemActionStatus.Rejected);
        session.Step(elapsedMilliseconds: 1);
        Submit(session: session, sequence: 4, request: request).Status.ShouldBe(expected: ItemActionStatus.Applied);
    }

    /// <summary>
    /// The player still moves what it carries: to the other hand, into its bag, out of it and to a quick slot.
    /// </summary>
    [Fact]
    public void Down_MoveInsideTheOwnGear_IsAllowed()
    {
        FoundationSession session = Start();
        InventoryItem food = Berries(session: session);
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        FightDriver.Throw(session: session, id: Owner);
        InventoryLocation[] places =
        [
            new Equipment(survivorId: Owner, slot: "right-hand"),
            Cell(session: session, definition: knife.DefinitionId, owner: Owner),
            new Equipment(survivorId: Owner, slot: "left-hand"),
        ];
        long sequence = 0;
        foreach (InventoryLocation place in places)
        {
            ItemPath? inside = place is ContainerCell cell ? Path(session: session, id: cell.ContainerId) : null;
            var request = new PlaceItemRequest(expected: Path(session: session, id: knife.Id), destination: place,
                    container: inside);
            Submit(session: session, sequence: ++sequence, request: request).Status.ShouldBe(
                    expected: ItemActionStatus.Applied);
            session.Inventory.Find(itemId: knife.Id).ShouldNotBeNull().Location.ShouldBe(expected: place);
        }

        Submit(session: session, sequence: ++sequence, request: new AssignItemRequest(expected: Path(session: session,
                id: food.Id), slot: 1)).Status.ShouldBe(expected: ItemActionStatus.Applied);
        session.Inventory.QuickReferences.Values.ShouldContain(expected: food.Id);
    }

    /// <summary>A player that is down can look at a target, but it does not reach out for it.</summary>
    [Fact]
    public void Down_SelectsATargetWithoutReaching()
    {
        FoundationSession session = Start();
        FightDriver.Throw(session: session, id: Owner);
        FoundationSnapshot before = session.Snapshot;
        Select(session: session, kind: "Stash", id: RunWorld.StashId).ShouldBe(expected: ItemActionStatus.Ready);
        session.Snapshot.ShouldBeSameAs(expected: before);
    }

    /// <summary>The refusal brings no new word into a saved run.</summary>
    [Fact]
    public void Down_Refusal_IsSavedAsAnOldOne()
    {
        FoundationSession session = Start();
        InventoryItem own = Berries(session: session);
        FightDriver.Throw(session: session, id: Owner);
        Submit(session: session, sequence: 1, request: new DropItemRequest(expected: Path(session: session,
                id: own.Id))).Status.ShouldBe(expected: ItemActionStatus.Rejected);
        session.ItemActions.CaptureReceipts().Single().Status.ShouldBe(expected: ItemActionStatus.Incompatible);
    }

    private const string Owner = SurvivorsMeleeTests.Owner;
    private const string Person = "survivor-02";
    private const string Corpse = "nearby-corpse";
    private const string Pile = "nearby-pile";

    private static FoundationSession Start()
    {
        return SurvivorsMeleeTests.Start(world: new RunWorld(origin: default, groundContactSubunits: 0,
                mainBuilding: default, ranges: RunWorld.DefaultRanges, defenses: [], blockers: [], hostiles: [],
                anchors:
                [
                    Anchor(id: RunWorld.StashId, x: -5500, kind: WorldAccess.Stash),
                    Anchor(id: Corpse, x: -7900, kind: WorldAccess.Corpse),
                    Anchor(id: Pile, x: -7800, kind: WorldAccess.Pile),
                ]));
    }

    private static WorldAnchor Anchor(string id, long x, WorldAccess kind)
    {
        return new WorldAnchor(id: id, contact: new WorldPoint(x: x, y: 0), kind: kind);
    }

    /// <summary>Gives the player a bag with one berry in it.</summary>
    private static InventoryItem Berries(FoundationSession session)
    {
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        var berries = new InventoryItem(id: session.Inventory.NextItemId, definitionId: "IT-08", quantity: 1,
                condition: null, location: RunItemTransfer.Container(definition: session.Definitions.Items["IT-08"],
                        containerId: bag.Id, x: 0, y: 0), storageGrid: null);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(
                item: berries), nextItemId: berries.Id + 1)).ShouldBeTrue();
        return berries;
    }

    /// <summary>Gives a free place in the bag of the person.</summary>
    private static ContainerCell Cell(FoundationSession session, string definition, string owner)
    {
        return RunItemTransfer.Container(definition: session.Definitions.Items[definition], containerId:
                session.Inventory.Equipped(survivorId: owner, slot: "backpack").ShouldNotBeNull().Id, x: 1, y: 0);
    }

    /// <summary>Gives a stack of berries in the place, which comes from the stash.</summary>
    private static InventoryItem Outside(FoundationSession session, string kind, string id)
    {
        InventoryItem berries = session.Inventory.Items.First(predicate: item => item.DefinitionId is "IT-08"
                && item.Location is StashCell);
        ItemPath source = Path(session: session, id: berries.Id);
        if (kind is "Npc")
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: id);
            session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Move(inventory: inventory,
                    expected: source, destination: Cell(session: session, definition: "IT-08", owner: id)))
                    .ShouldBeTrue();
        }
        else if (kind is not "Stash")
        {
            session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Drop(inventory: inventory,
                    expected: source, pileId: id)).ShouldBeTrue();
        }

        return session.Inventory.Find(itemId: berries.Id).ShouldNotBeNull();
    }

    private static ItemActionRequest Request(FoundationSession session, string move, InventoryItem own,
            InventoryItem outside, string? pile)
    {
        ItemPath mine = Path(session: session, id: own.Id);
        ItemPath other = Path(session: session, id: outside.Id);
        return move switch
        {
            "take" => new PlaceItemRequest(expected: other, token: 1, destination: Cell(session: session,
                    definition: outside.DefinitionId, owner: Owner), container: Path(session: session,
                            id: mine.Items[1].Id)),
            "quick take" => new QuickTransferRequest(expected: other, token: 1,
                    direction: QuickTransferDirection.Withdraw),
            "quick give" => new QuickTransferRequest(expected: mine, token: 1,
                    direction: QuickTransferDirection.Deposit),
            "merge" => new MergeItemRequest(expected: other, target: mine, token: 1, amount: 1),
            _ => new DropItemRequest(expected: mine, pileId: pile),
        };
    }

    private static ItemActionStatus Select(FoundationSession session, string kind, string id)
    {
        WorldAccess access = kind switch
        {
            "Stash" => WorldAccess.Stash,
            "Corpse" => WorldAccess.Corpse,
            "Npc" => WorldAccess.Npc,
            _ => WorldAccess.Pile,
        };
        return Submit(session: session, sequence: 1, request: new SelectTargetRequest(target:
                new ExternalAccessTarget(kind: access, id: id))).Status;
    }

    private static ItemActionOutcome Submit(FoundationSession session, long sequence, ItemActionRequest request)
    {
        return session.ItemActions.Submit(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                request: request);
    }

    private static ItemPath Path(FoundationSession session, long id)
    {
        return session.Inventory.PathTo(itemId: id).ShouldNotBeNull();
    }
}
