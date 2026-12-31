using System;
using System.Linq;
using System.Threading.Tasks;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the current authority for nearby inventory access and item actions.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsAccessTests
{
    /// <summary>Nearby results include exact 3 u and 4 u boundaries and distinct equal-looking targets.</summary>
    [Fact]
    public void Phase06_E064_ListUsesTheInclusiveWorldRanges()
    {
        WorldAnchor[] anchors =
        [
            Anchor(id: RunWorld.StashId, kind: WorldAccess.Stash, x: -4000),
            Anchor(id: "pile", kind: WorldAccess.Pile, x: -5000),
            Anchor(id: "corpse", kind: WorldAccess.Corpse, x: -5000),
            Anchor(id: "outside", kind: WorldAccess.Pile, x: -4999),
        ];
        FoundationSession session = Start(anchors: anchors);
        ItemActionController controller = Controller(session: session);
        ItemActionView view = session.ItemActions.Read(controller: controller).ShouldNotBeNull();
        view.Nearby.Any(predicate: target => StringComparer.Ordinal.Equals(x: target.Id, y: RunWorld.StashId))
                .ShouldBeTrue();
        view.Nearby.Any(predicate: target => target.Id is "pile").ShouldBeTrue();
        view.Nearby.Any(predicate: target => target.Id is "corpse").ShouldBeTrue();
        view.Nearby.Any(predicate: target => target.Id is "outside").ShouldBeFalse();
        view.Nearby.Count(predicate: target => target.Kind == WorldAccess.Npc).ShouldBe(expected: 5);
        view.Nearby.Select(selector: target => target.Kind).Distinct().ShouldBe(expected: [WorldAccess.Stash,
            WorldAccess.Npc, WorldAccess.Pile, WorldAccess.Corpse]);
        ItemActionView selected = Select(session: session, controller: controller, sequence: 1,
                kind: WorldAccess.Stash, id: RunWorld.StashId);
        selected.External.ShouldNotBeEmpty();
        selected.External.All(predicate: item => ((StashCell)item.Location).Page == 0).ShouldBeTrue();
    }

    /// <summary>A new controller revokes an NPC grant and hides its inventory from all losing actions.</summary>
    [Fact]
    public void Phase06_E065_TakeoverRevokesANearbyInventory()
    {
        FoundationSession session = Start();
        ItemActionController local = Controller(session: session);
        ItemActionView before = Select(session: session, controller: local, sequence: 1,
                kind: WorldAccess.Npc, id: "survivor-02");
        InventoryItem boots = before.External.Single(predicate: item => item.DefinitionId is "IT-17");
        ItemPath source = Path(session: session, item: boots);
        ReserveGuest(session: session);
        FoundationSnapshot snapshot = session.Snapshot;
        var request = new PlaceItemRequest(expected: source, destination:
                new Equipment(survivorId: "survivor-01", slot: "boots"), token: 1);
        ItemActionOutcome lost = session.ItemActions.Submit(controller: local, sequence: 2, request: request);
        lost.Status.ShouldBe(expected: ItemActionStatus.AccessLost);
        ItemActionView corrected = lost.View.ShouldNotBeNull();
        corrected.Selection.ShouldBeNull();
        corrected.External.ShouldBeEmpty();
        corrected.Availability.ShouldBe(expected: ItemActionStatus.AccessLost);
        corrected.Nearby.Any(predicate: target => target.Id is "survivor-02").ShouldBeFalse();
        corrected.Nearby.Any(predicate: target => target.Id is "survivor-03").ShouldBeTrue();
        corrected.Personal.Any(predicate: item => item.Id == boots.Id).ShouldBeFalse();
        var guessedDestination = new PlaceItemRequest(expected: Path(session: session,
                item: corrected.Personal[0]), destination: new Equipment(
                        survivorId: "survivor-02", slot: "torso-clothing"));
        session.ItemActions.Submit(controller: local, sequence: 3, request: guessedDestination)
                .Status.ShouldBe(expected: ItemActionStatus.AccessLost);
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        ItemActionView guest = session.ItemActions.Read(controller: Controller(session: session,
                binding: "guest")).ShouldNotBeNull();
        guest.Personal.Any(predicate: item => item.Id == boots.Id).ShouldBeTrue();
        (session.Snapshot.Revision - snapshot.Revision).ShouldBe(expected: 1);
    }

    /// <summary>Zero permitted targets has an explicit result and cannot create inventory or a remote scope.</summary>
    [Fact]
    public void Phase06_E066_NoReachableTargetsPreservesThePublication()
    {
        var barrier = new WorldBlocker(id: "barrier", minimum: new WorldPoint(x: -8000, y: -1),
                maximum: new WorldPoint(x: -8000, y: 1));
        FoundationSession session = Start(anchors: [Anchor(id: RunWorld.StashId, kind: WorldAccess.Stash,
                x: -4000)], blockers: [barrier]);
        ItemActionController controller = Controller(session: session);
        ItemActionView view = session.ItemActions.Read(controller: controller).ShouldNotBeNull();
        view.Nearby.ShouldBeEmpty();
        view.Availability.ShouldBe(expected: ItemActionStatus.NoTargets);
        FoundationSnapshot snapshot = session.Snapshot;
        session.ItemActions.Submit(controller: controller, sequence: 1, request: new SelectTargetRequest(target:
                new ExternalAccessTarget(kind: WorldAccess.Stash, id: RunWorld.StashId))).Status
                .ShouldBe(expected: ItemActionStatus.AccessLost);
        session.Snapshot.ShouldBeSameAs(expected: snapshot);
    }

    /// <summary>Closing and replay preserve the item. Only an explicit, reachable drop can move it to a pile.</summary>
    [Fact]
    public void Phase06_E067_CancellingAndImplicitGroundPlacementNeverDropAnItem()
    {
        FoundationSession session = Start(anchors: [Anchor(id: "pile", kind: WorldAccess.Pile, x: -7500)]);
        ItemActionController controller = Controller(session: session);
        Select(session: session, controller: controller, sequence: 1, kind: WorldAccess.Pile, id: "pile");
        var close = new CloseTargetRequest(token: 1);
        FoundationSnapshot before = session.Snapshot;
        session.ItemActions.Submit(controller: controller, sequence: 2, request: close).Status
                .ShouldBe(expected: ItemActionStatus.Ready);
        session.ItemActions.Submit(controller: controller, sequence: 2, request: close).Replayed.ShouldBeTrue();
        ItemPath source = Path(session: session, item: session.Inventory.Items[0]);
        var implicitDrop = new PlaceItemRequest(expected: source,
                destination: new Ground(pileId: "pile"));
        session.ItemActions.Submit(controller: controller, sequence: 3, request: implicitDrop).Status
                .ShouldBe(expected: ItemActionStatus.Incompatible);
        var fabricated = new DropItemRequest(expected: source, pileId: "invented");
        session.ItemActions.Submit(controller: controller, sequence: 4, request: fabricated).Status
                .ShouldBe(expected: ItemActionStatus.AccessLost);
        session.Snapshot.ShouldBeSameAs(expected: before);
        var explicitDrop = new DropItemRequest(expected: source, pileId: "pile");
        session.ItemActions.Submit(controller: controller, sequence: 5, request: explicitDrop).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        session.Inventory.Find(itemId: source.Item.Id).ShouldNotBeNull().Location.ShouldBe(expected:
                new Ground(pileId: "pile"));
        session.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 0);
    }

    /// <summary>Overlapping piles use an explicit selection, and earlier scopes cannot consume its items.</summary>
    [Fact]
    public void Phase06_E068_OnlyTheLatestSelectedOverlappingTargetIsVisible()
    {
        FoundationSession session = Start(anchors:
                [Anchor(id: "b", kind: WorldAccess.Pile, x: -7500),
                    Anchor(id: "a", kind: WorldAccess.Pile, x: -7500)]);
        ItemPath first = GroundMoney(session: session, pile: "a");
        ItemPath second = GroundMoney(session: session, pile: "b");
        ItemActionController controller = Controller(session: session);
        ItemActionView a = Select(session: session, controller: controller, sequence: 1,
                kind: WorldAccess.Pile, id: "a");
        a.Nearby.Where(predicate: target => target.Kind == WorldAccess.Pile)
                .Select(selector: target => target.Id).ShouldBe(expected: ["a", "b"]);
        a.External.Single().Id.ShouldBe(expected: first.Item.Id);
        ItemActionView b = Select(session: session, controller: controller, sequence: 2,
                kind: WorldAccess.Pile, id: "b");
        b.External.Single().Id.ShouldBe(expected: second.Item.Id);
        ItemActionOutcome stale = session.ItemActions.Submit(controller: controller, sequence: 3,
                request: PickUp(session: session, source: first, owner: "survivor-01", token: 1));
        stale.Status.ShouldBe(expected: ItemActionStatus.AccessLost);
        stale.View.ShouldNotBeNull().External.Single().Id.ShouldBe(expected: second.Item.Id);
        RunWorld removed = World(anchors: [Anchor(id: "a", kind: WorldAccess.Pile, x: -7500)]);
        session.TryReplaceRunWorld(candidate: removed).ShouldBeTrue();
        session.ItemActions.Submit(controller: controller, sequence: 4,
                request: PickUp(session: session, source: second, owner: "survivor-01", token: 2))
                .View.ShouldNotBeNull().Selection.ShouldBeNull();
        session.Inventory.Find(itemId: second.Item.Id).ShouldBeSameAs(expected: second.Item);
    }

    /// <summary>Exact subunit reach and integral sequences reject adjacent invalid numbers.</summary>
    [Fact]
    public void Phase06_E069_ReachAndSequenceDoNotRoundOrWrap()
    {
        FoundationSession session = Start(anchors: [Anchor(id: "edge", kind: WorldAccess.Pile, x: -6200,
                y: 2400), Anchor(id: "outside", kind: WorldAccess.Pile, x: -6200, y: 2401)]);
        ItemActionController controller = Controller(session: session);
        var select = new SelectTargetRequest(target: new ExternalAccessTarget(kind: WorldAccess.Pile,
                id: "edge"));
        var forged = new ItemActionController(sessionId: controller.SessionId,
                bindingId: controller.BindingId, generation: controller.Generation + 1);
        session.ItemActions.Submit(controller: forged, sequence: 1, request: select).View.ShouldBeNull();
        session.ItemActions.Submit(controller: controller, sequence: long.MinValue, request: select).Status
                .ShouldBe(expected: ItemActionStatus.StaleRequest);
        session.ItemActions.Submit(controller: controller, sequence: long.MaxValue, request: select).Status
                .ShouldBe(expected: ItemActionStatus.Ready);
        session.ItemActions.Submit(controller: controller, sequence: long.MaxValue - 1, request: select).Status
                .ShouldBe(expected: ItemActionStatus.StaleRequest);
        session.ItemActions.Read(controller: controller).ShouldNotBeNull().Nearby
                .Any(predicate: target => target.Id is "outside").ShouldBeFalse();
    }

    /// <summary>Two valid controllers contest one real item and see only their permitted correction.</summary>
    [Fact]
    public async Task Phase06_E078_CompetingControllersCommitTheItemExactlyOnce()
    {
        FoundationSession session = Start(anchors: [Anchor(id: "pile", kind: WorldAccess.Pile, x: -8000)]);
        ItemPath source = GroundMoney(session: session, pile: "pile");
        ReserveGuest(session: session);
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        ItemActionController local = Controller(session: session);
        ItemActionController guest = Controller(session: session, binding: "guest");
        Select(session: session, controller: local, sequence: 1, kind: WorldAccess.Pile, id: "pile");
        Select(session: session, controller: guest, sequence: 1, kind: WorldAccess.Pile, id: "pile");
        PlaceItemRequest localRequest = PickUp(session: session, source: source, owner: "survivor-01", token: 1);
        PlaceItemRequest guestRequest = PickUp(session: session, source: source, owner: "survivor-02", token: 1);
        long revision = session.Snapshot.Revision;
        Task<ItemActionOutcome> hostResult = Task.Run(function: () => session.ItemActions.Submit(
                controller: local, sequence: 2, request: localRequest));
        Task<ItemActionOutcome> guestResult = Task.Run(function: () => session.ItemActions.Submit(
                controller: guest, sequence: 2, request: guestRequest));
        ItemActionOutcome[] results = await Task.WhenAll(tasks: [hostResult, guestResult]);
        results.Count(predicate: result => result.Status == ItemActionStatus.Applied).ShouldBe(expected: 1);
        ItemActionView loser = results.Single(predicate: result => result.Status
                == ItemActionStatus.StaleItem).View.ShouldNotBeNull();
        loser.External.ShouldBeEmpty();
        loser.Personal.Any(predicate: item => item.Id == source.Item.Id).ShouldBeFalse();
        loser.Revision.ShouldBe(expected: revision + 1);
        session.Inventory.Items.Single(predicate: item => item.Id == source.Item.Id).Quantity
                .ShouldBe(expected: source.Item.Quantity);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
    }

    /// <summary>A recorded success or rejection cannot be replaced by changing the payload at that sequence.</summary>
    [Fact]
    public void Phase06_E079_ReplayedAndRejectedSequencesCannotCommitAnotherItem()
    {
        FoundationSession session = Start(anchors: [Anchor(id: "pile", kind: WorldAccess.Pile, x: -8000)]);
        ItemActionController controller = Controller(session: session);
        ItemPath first = Path(session: session, item: session.Inventory.Items[0]);
        ItemPath second = Path(session: session, item: session.Inventory.Items[1]);
        var bad = new DropItemRequest(expected: first, pileId: "missing");
        var good = new DropItemRequest(expected: first, pileId: "pile");
        session.ItemActions.Submit(controller: controller, sequence: 1, request: bad).Status
                .ShouldBe(expected: ItemActionStatus.AccessLost);
        session.ItemActions.Submit(controller: controller, sequence: 1, request: good).Status
                .ShouldBe(expected: ItemActionStatus.AccessLost);
        session.ItemActions.Submit(controller: controller, sequence: 2, request: good).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        FoundationSnapshot committed = session.Snapshot;
        var changed = new DropItemRequest(expected: second, pileId: "pile");
        ItemActionOutcome replay = session.ItemActions.Submit(controller: controller, sequence: 2,
                request: changed);
        replay.Replayed.ShouldBeTrue();
        replay.Status.ShouldBe(expected: ItemActionStatus.Applied);
        session.Snapshot.ShouldBeSameAs(expected: committed);
        session.Inventory.Find(itemId: second.Item.Id).ShouldBeSameAs(expected: second.Item);
    }

    private static FoundationSession Start(WorldAnchor[]? anchors = null, WorldBlocker[]? blockers = null)
    {
        return new FoundationSession(sessionId: "session", playerId: "host", actorId: "actor", secret: "session",
                world: World(anchors: anchors ?? [], blockers: blockers));
    }

    private static RunWorld World(WorldAnchor[] anchors, WorldBlocker[]? blockers = null)
    {
        return new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [], blockers: blockers ?? [], hostiles: [], anchors: anchors);
    }

    private static WorldAnchor Anchor(string id, WorldAccess kind, long x, long y = 0)
    {
        return new WorldAnchor(id: id, contact: new WorldPoint(x: x, y: y), kind: kind);
    }

    private static ItemActionController Controller(FoundationSession session, string binding = "local")
    {
        ControlLease lease = session.Population.FindLease(bindingId: binding).ShouldNotBeNull();
        return new ItemActionController(sessionId: lease.SessionId, bindingId: binding,
                generation: lease.Generation);
    }

    private static ItemActionView Select(FoundationSession session, ItemActionController controller,
            long sequence, WorldAccess kind, string id)
    {
        var request = new SelectTargetRequest(target: new ExternalAccessTarget(kind: kind, id: id));
        ItemActionOutcome result = session.ItemActions.Submit(controller: controller, sequence: sequence,
                request: request);
        result.Status.ShouldBe(expected: ItemActionStatus.Ready);
        return result.View.ShouldNotBeNull();
    }

    private static ItemPath Path(FoundationSession session, InventoryItem item)
    {
        return session.Inventory.PathTo(itemId: item.Id).ShouldNotBeNull();
    }

    private static ItemPath GroundMoney(FoundationSession session, string pile)
    {
        InventoryItem item = session.Inventory.Items.First(predicate: candidate => candidate.DefinitionId
                is "IT-01" && candidate.Location is StashCell);
        ItemPath source = Path(session: session, item: item);
        session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Drop(inventory: inventory,
                expected: source, pileId: pile)).ShouldBeTrue();
        return session.Inventory.PathTo(itemId: item.Id).ShouldNotBeNull();
    }

    private static PlaceItemRequest PickUp(FoundationSession session, ItemPath source, string owner,
            long token)
    {
        InventoryItem shirt = session.Inventory.Equipped(survivorId: owner, slot: "torso-clothing")
                .ShouldNotBeNull();
        return new PlaceItemRequest(expected: source, destination: RunItemTransfer.Container(
                definition: session.Definitions.Items[source.Item.DefinitionId], containerId: shirt.Id, x: 0, y: 0),
                token: token, container: Path(session: session, item: shirt));
    }

    private static void ReserveGuest(FoundationSession session)
    {
        SurvivorsDeathTests.Remember(session: session, player: "guest-player", survivor: "survivor-02");
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "Guest")
                .ShouldBeTrue();
    }
}
