using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Model = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies what a click on an item does and the requests of a Ctrl click against the real host.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsInventoryClickTests
{
    /// <summary>A plain double click opens any container and consumes only own food, nothing else.</summary>
    [Fact]
    public void Click_PlainDoubleClick_OpensContainersAndConsumesOwnFood()
    {
        const InventoryModelItemPressBranch Plain = InventoryModelItemPressBranch.Drag;
        InventoryModelItem bag = Item(storage: 4);
        InventoryInputRules.Click(item: bag, external: false, branch: Plain, doubled: true)
                .ShouldBe(expected: InventoryModelItemClickAction.Open);
        InventoryInputRules.Click(item: bag, external: true, branch: Plain, doubled: true)
                .ShouldBe(expected: InventoryModelItemClickAction.Open);
        InventoryInputRules.Click(item: Item(food: true), external: false, branch: Plain, doubled: true)
                .ShouldBe(expected: InventoryModelItemClickAction.Consume);
        InventoryInputRules.Click(item: Item(food: true), external: true, branch: Plain, doubled: true)
                .ShouldBe(expected: InventoryModelItemClickAction.None);
        InventoryInputRules.Click(item: Item(), external: false, branch: Plain, doubled: true)
                .ShouldBe(expected: InventoryModelItemClickAction.None);
    }

    /// <summary>A single plain click does nothing, on a container and on food alike.</summary>
    [Fact]
    public void Click_PlainSingleClick_DoesNothing()
    {
        foreach (InventoryModelItem item in (InventoryModelItem[])[Item(storage: 4), Item(food: true), Item()])
        {
            foreach (bool external in (bool[])[false, true])
            {
                InventoryInputRules.Click(item: item, external: external, branch: InventoryModelItemPressBranch.Drag,
                        doubled: false).ShouldBe(expected: InventoryModelItemClickAction.None);
            }
        }
    }

    /// <summary>
    /// The second press completes a double click only when the system reports one and the press just before it was a
    /// plain click on the same item: no drag, no Ctrl or Shift press and no click on another item.
    /// </summary>
    [Fact]
    public void Doubled_PressBefore_MustBePlainClickOnSameItem()
    {
        InventoryModelItemPress first = Press();
        first.Branch.ShouldBe(expected: InventoryModelItemPressBranch.Drag);
        InventoryModelItemClick click = Clicked(sequence: first.Sequence);
        InventoryInputRules.Doubled(flagged: true, item: 25, previous: first, click: click).ShouldBeTrue();
        InventoryInputRules.Doubled(flagged: false, item: 25, previous: first, click: click).ShouldBeFalse();
        InventoryInputRules.Doubled(flagged: true, item: 26, previous: first, click: click).ShouldBeFalse();
        InventoryInputRules.Doubled(flagged: true, item: 25, previous: null, click: null).ShouldBeFalse();
        InventoryInputRules.Doubled(flagged: true, item: 25, previous: first, click: null).ShouldBeFalse();
        InventoryInputRules.Doubled(flagged: true, item: 25, previous: first,
                click: Clicked(sequence: first.Sequence - 1)).ShouldBeFalse();
        foreach (InventoryModelItemPress other in (InventoryModelItemPress[])[first with { CtrlHeld = true },
            first with { ShiftHeld = true }, first with { Right = true }, first with { Pending = 7 }])
        {
            InventoryInputRules.Doubled(flagged: true, item: 25, previous: other, click: click).ShouldBeFalse();
        }
    }

    /// <summary>
    /// No other press opens or consumes, not even a double click; a Ctrl press that moved nothing reports its reason at
    /// every click.
    /// </summary>
    [Fact]
    public void Click_ModifiedPress_NeverOpensOrConsumes()
    {
        foreach (InventoryModelItemPressBranch branch in Enum.GetValues<InventoryModelItemPressBranch>()
                .Where(predicate: value => value is not InventoryModelItemPressBranch.Drag))
        {
            InventoryModelItemClickAction expected = branch is InventoryModelItemPressBranch.NoMove
                    ? InventoryModelItemClickAction.NoMove : InventoryModelItemClickAction.None;
            foreach (bool doubled in (bool[])[false, true])
            {
                InventoryInputRules.Click(item: Item(storage: 4), external: false, branch: branch, doubled: doubled)
                        .ShouldBe(expected: expected);
                InventoryInputRules.Click(item: Item(food: true), external: false, branch: branch, doubled: doubled)
                        .ShouldBe(expected: expected);
            }
        }
    }

    /// <summary>An item goes to a free slot it fits, and an item for either hand prefers the right one.</summary>
    [Fact]
    public void FreeSlot_EitherHand_PrefersRightThenLeft()
    {
        InventoryModelItem knife = Item(slot: "either-logical-hand");
        InventoryInputRules.FreeSlot(item: knife, free: Model.Slots).ShouldBe(expected: "right-hand");
        InventoryInputRules.FreeSlot(item: knife, free: ["face", "left-hand"]).ShouldBe(expected: "left-hand");
        InventoryInputRules.FreeSlot(item: knife, free: ["face"]).ShouldBeNull();
        InventoryInputRules.FreeSlot(item: Item(slot: "face"), free: Model.Slots).ShouldBe(expected: "face");
        InventoryInputRules.FreeSlot(item: Item(), free: Model.Slots).ShouldBeNull();
    }

    /// <summary>The reason tells a taken slot from an item that no place takes or that is worn already.</summary>
    [Fact]
    public void NoMoveReason_TakenSlotOrNoDestination_TellsThemApart()
    {
        InventoryModelItem hat = Item(slot: "headwear");
        InventoryInputRules.NoMoveReason(item: hat).ShouldBe(expected: "NoFreeSlot");
        InventoryInputRules.NoMoveReason(item: Item()).ShouldBe(expected: "NoDestination");
        InventoryModelItem worn = hat with
        {
            Location = new InventoryModelLocation(kind: "equipment", targetId: "survivor-01", slot: "headwear"),
        };
        InventoryInputRules.NoMoveReason(item: worn).ShouldBe(expected: "NoDestination");
    }

    /// <summary>The equip request equals the request of a drag onto the slot, and the host applies it.</summary>
    [Fact]
    public void Equip_CarriedKnife_SendsDragRequestAndHostApplies()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        (InventoryItem bag, InventoryItem knife) = Carried(session: session, id: "IT-03");
        InventoryModelItem item = Read(session: session, id: knife.Id, grid: bag.Id);
        string slot = InventoryInputRules.FreeSlot(item: item, free: Model.Slots).ShouldNotBeNull();
        InventoryModelCommand equip = InventoryRequests.Equip(item: item, slot: slot,
                owner: SurvivorsMeleeTests.Owner);
        var workspace = new Model();
        workspace.Show(external: false);
        workspace.Begin(item: item, external: false, token: 0, split: false).ShouldBeTrue();
        InventoryModelCommand drag = workspace.CheckSlot(slot: slot, owner: SurvivorsMeleeTests.Owner,
                kind: "equipment", occupied: null, token: 0).Action.ShouldNotBeNull();
        equip.Kind.ShouldBe(expected: "place");
        equip.Request.GetRawText().ShouldBe(expected: drag.Request.GetRawText());
        equip.CarriesExternalToken.ShouldBeFalse();
        Submit(session: session, sequence: 1, command: equip).ShouldBe(expected: "Applied");
        session.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner, slot: "right-hand")
                .ShouldNotBeNull().Id.ShouldBe(expected: knife.Id);
    }

    /// <summary>
    /// A drop that names the open pile, with the id the external view carries, lands in that pile; the plain drop of
    /// the item menu still names none.
    /// </summary>
    [Fact]
    public void Drop_OpenPile_NamesPileAndHostAccepts()
    {
        const string PileId = "pile";
        FoundationSession session = SurvivorsMeleeTests.Start(world: new RunWorld(origin: default,
                groundContactSubunits: 0, mainBuilding: default, ranges: RunWorld.DefaultRanges, defenses: [],
                blockers: [], hostiles: [], anchors: [new WorldAnchor(id: PileId,
                        contact: new WorldPoint(x: -7500, y: 0), kind: WorldAccess.Pile)]));
        (InventoryItem bag, InventoryItem knife) = Carried(session: session, id: "IT-03");
        InventoryModelItem item = Read(session: session, id: knife.Id, grid: bag.Id);
        InventoryRequests.Drop(item: item).Request.GetProperty(propertyName: "TargetId").ValueKind
                .ShouldBe(expected: JsonValueKind.Null);
        Submit(session: session, sequence: 1, command: InventoryRequests.SelectTarget(target: ("Pile", PileId)))
                .ShouldBe(expected: "Ready");
        (string kind, string id) target = InventoryReadback.ExternalTarget(header: Views(session: session)
                .Single(predicate: view => view.scope is "external").header);
        target.ShouldBe(expected: ("Pile", PileId));
        InventoryModelCommand drop = InventoryRequests.Drop(item: item, pile: target.id);
        drop.Kind.ShouldBe(expected: "drop");
        drop.Request.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: PileId);
        Submit(session: session, sequence: 2, command: drop).ShouldBe(expected: "Applied");
        session.Inventory.Find(itemId: knife.Id).ShouldNotBeNull().Location.ShouldBeOfType<Ground>()
                .PileId.ShouldBe(expected: PileId);
    }

    /// <summary>
    /// A dragged item that the survivor carries can be released over the ground, and then it is dropped there. A part
    /// of a stack and an item of the nearby pane cannot.
    /// </summary>
    [Fact]
    public void Ground_DraggedOwnItem_IsDropped()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        (InventoryItem bag, InventoryItem knife) = Carried(session: session, id: "IT-03");
        InventoryModelItem item = Read(session: session, id: knife.Id, grid: bag.Id);
        var workspace = new Model();
        workspace.Show(external: false);
        workspace.CheckGround().ShouldBeNull();
        workspace.Begin(item: item, external: false, token: 0, split: false).ShouldBeTrue();
        InventoryModelCommand drop = workspace.Release(placement: workspace.CheckGround().ShouldNotBeNull())
                .ShouldNotBeNull();
        workspace.Drag.ShouldBeNull();
        Submit(session: session, sequence: 1, command: drop).ShouldBe(expected: "Applied");
        session.Inventory.Find(itemId: knife.Id).ShouldNotBeNull().Location.ShouldBeOfType<Ground>();

        workspace.Begin(item: item, external: true, token: 3, split: false).ShouldBeTrue();
        workspace.CheckGround().ShouldBeNull();
        workspace.Cancel();
        workspace.Begin(item: Item(), external: false, token: 0, split: true).ShouldBeTrue();
        workspace.CheckGround().ShouldBeNull();
        workspace.Amount(text: "1").ShouldBeTrue();
        workspace.CheckGround().ShouldBeNull();
    }

    /// <summary>
    /// The own inventory shows a nearby one while loot is in reach. The stash or a survivor beside the player does not
    /// open with it, only with Interact.
    /// </summary>
    [Fact]
    public void Nearby_LootInReach_OpensWithTheOwnInventory()
    {
        (string kind, string id)[] others = [("Stash", "stash"), ("Npc", "survivor-02")];
        InventoryInputRules.ShowsNearby(command: InputWorkspaceCommand.Interact, nearby: []).ShouldBeTrue();
        InventoryInputRules.ShowsNearby(command: InputWorkspaceCommand.Inventory, nearby: []).ShouldBeFalse();
        InventoryInputRules.ShowsNearby(command: InputWorkspaceCommand.Inventory, nearby: others).ShouldBeFalse();
        foreach (string kind in new[] { "Pile", "Corpse" })
        {
            InventoryInputRules.ShowsNearby(command: InputWorkspaceCommand.Inventory, nearby: [.. others, (kind, "x")])
                    .ShouldBeTrue();
            InventoryInputRules.Offered(loot: true, nearby: [.. others, (kind, "x")]).ShouldBe(
                    expected: [(kind, "x")]);
            InventoryInputRules.Offered(loot: false, nearby: [.. others, (kind, "x")]).ShouldBe(
                    expected: [.. others, (kind, "x")]);
        }
    }

    private static InventoryModelItem Item(int? storage = null, bool food = false, string slot = "")
    {
        return new InventoryModelItem(id: 25, stamp: "stamp", definition: "IT", name: "Item", icon: "", quantity: 2,
                maxStack: 5, weight: 1, condition: null, maximumCondition: null, width: 1, height: 1,
                storageWidth: storage, storageHeight: storage, equipmentSlot: slot, food: food, rotatable: false,
                location: new InventoryModelLocation(kind: "container", gridId: 7, x: 0, y: 0));
    }

    private static InventoryModelItemPress Press()
    {
        return new InventoryModelItemPress(sequence: 6, item: 25, external: false, right: false, ctrlFlag: false,
                ctrlHeld: false, shiftFlag: false, shiftHeld: false, drawnToken: 0, externalToken: null, pending: null,
                externalPending: false, externalKind: null, freeSlot: null, equipped: false, doubled: false);
    }

    private static InventoryModelItemClick Clicked(long sequence)
    {
        return new InventoryModelItemClick(sequence: sequence, item: 25, action: InventoryModelItemClickAction.None);
    }

    private static string Submit(FoundationSession session, long sequence, InventoryModelCommand command)
    {
        (string status, _, _) = session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (SurvivorsMeleeTests.Owner, 1, sequence), kind: command.Kind, request: command.Request);
        return status;
    }

    private static ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> Views(FoundationSession session, long? grid = null)
    {
        return (session.ReadRunViews(identity: (session.Snapshot.SessionId, "local", "host"), ownGrid: grid)
                ?? throw new InvalidOperationException(message: "WORKSPACE")).views;
    }

    private static InventoryModelItem Read(FoundationSession session, long id, long grid)
    {
        return Views(session: session, grid: grid).Single(predicate: view => view.scope is "own").rows
                .Select(selector: InventoryReadback.ReadItem).Single(predicate: item => item.Id == id);
    }

    /// <summary>Equips a backpack and puts one new item into its first cell.</summary>
    private static (InventoryItem bag, InventoryItem item) Carried(FoundationSession session, string id)
    {
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        ItemDefinition rule = session.Definitions.Items[id];
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: id, quantity: 1,
                condition: rule.MaximumCondition, location: RunItemTransfer.Container(definition: rule,
                        containerId: bag.Id, x: 0, y: 0), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: item.Id + 1)).ShouldBeTrue();
        return (bag, item);
    }
}
