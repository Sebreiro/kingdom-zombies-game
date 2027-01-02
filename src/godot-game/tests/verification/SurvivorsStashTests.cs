using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the production stash's placement, navigation and transfer outcomes.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsStashTests
{
    /// <summary>Fresh setup chooses an earlier page that can fit the item legally rotated.</summary>
    [Fact]
    public void Phase06_E070_StartupUsesTheEarliestFittingOrientation()
    {
        FoundationSession session = Start(stacks:
                [Stack(id: "IT-01", quantity: 4, count: 9), Stack(id: "IT-07"),
                    Stack(id: "IT-04")]);
        InventoryItem sword = session.Inventory.Items.Single(predicate: item => item.DefinitionId is "IT-04");
        var cell = (StashCell)sword.Location;
        (cell.Page, cell.X, cell.Y, cell.Rotated).ShouldBe(expected: (0, 1, 2, true));
        InventoryItem[] stacks = [.. session.Inventory.Items.Where(predicate: item => item.DefinitionId
                is "IT-01")];
        stacks.Select(selector: item => item.Id).ShouldBe(expected: Enumerable.Range(start: 25, count: 9)
                .Select(selector: id => (long)id));
        stacks.All(predicate: item => item.Quantity == 4).ShouldBeTrue();
        session.Inventory.StashPageCount.ShouldBe(expected: 2);
        RunInventoryRules.IsValid(inventory: session.Inventory, definitions: session.Definitions,
                population: session.Population).ShouldBeTrue();
    }

    /// <summary>Depositing into a full stash publishes one new page and the exact affected cells.</summary>
    [Fact]
    public void Phase06_E071_FullExistingPagesCreateOnePageOnCommit()
    {
        FoundationSession session = Start(stacks: [Stack(id: "IT-01", quantity: 500, count: 64)]);
        ItemPath source = Seed(session: session, id: "IT-01", quantity: 7,
                location: Pocket(session: session, id: "IT-01"));
        Open(session: session).StashPageCount.ShouldBe(expected: 4);
        long revision = session.Snapshot.Revision;
        ItemActionOutcome result = Quick(session: session, source: source, sequence: 2);
        result.Status.ShouldBe(expected: ItemActionStatus.Applied);
        ItemActionView corrected = result.View.ShouldNotBeNull();
        corrected.StashPageCount.ShouldBe(expected: 5);
        corrected.StashPageNumber.ShouldBe(expected: 5);
        corrected.Revision.ShouldBe(expected: revision + 1);
        corrected.External.Single().Quantity.ShouldBe(expected: 7);
        corrected.External.Single().Id.ShouldBe(expected: source.Item.Id);
        StashPageEffect effect = result.StashEffect.ShouldNotBeNull();
        effect.PageNumber.ShouldBe(expected: 5);
        effect.ChangedCells.AsEnumerable().ShouldBe(expected: [(0, 0)]);
        effect.MorePages.ShouldBe(expected: 0);
        session.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The answer of an old action names a cell outside of the present stash grid, as after a smaller grid. The run
    /// loads and saves. A cell that no grid can have is refused.
    /// </summary>
    [Theory]
    [InlineData(63, true)]
    [InlineData(64, false)]
    public void OldAnswer_CellOutsideOfTheGrid_LoadsUpToTheLargestGrid(int x, bool loads)
    {
        FoundationSession session = Start(stacks: [Stack(id: "IT-01", quantity: 500, count: 64)]);
        ItemPath source = Seed(session: session, id: "IT-01", quantity: 7,
                location: Pocket(session: session, id: "IT-01"));
        _ = Open(session: session);
        _ = Quick(session: session, source: source, sequence: 2);
        JsonNode root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull();
        JsonNode cell = root["ItemReceipts"].ShouldNotBeNull().AsArray().Select(selector: row => row?["StashEffect"])
                .OfType<JsonNode>().Single()["ChangedCells"].ShouldNotBeNull()[0].ShouldNotBeNull();
        cell["X"] = x;
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBe(expected: loads, customMessage: error);
        if (loads)
        {
            CampOrderTests.RoundTrip(session: session);
        }
    }

    /// <summary>Two authorized depositors reuse the same new page without overlaps or copies.</summary>
    [Fact]
    public async Task Phase06_E072_CompetingDepositsShareOneNewPage()
    {
        FoundationSession session = Start(stacks: [Stack(id: "IT-01", quantity: 500, count: 16)]);
        SurvivorsDeathTests.Remember(session: session, player: "guest-player", survivor: "survivor-02");
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "Guest")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        ItemPath first = Seed(session: session, id: "IT-01", quantity: 500,
                location: Pocket(session: session, id: "IT-01"));
        ItemPath second = Seed(session: session, id: "IT-01", quantity: 500,
                location: Pocket(session: session, id: "IT-01", owner: "survivor-02"));
        Open(session: session);
        Open(session: session, binding: "guest");
        long revision = session.Snapshot.Revision;
        Task<ItemActionOutcome> host = Task.Run(function: () => Quick(session: session, source: first,
                sequence: 2));
        Task<ItemActionOutcome> guest = Task.Run(function: () => Quick(session: session, source: second,
                sequence: 2, binding: "guest"));
        ItemActionOutcome[] results = await Task.WhenAll(tasks: [host, guest]);
        results.All(predicate: result => result.Status == ItemActionStatus.Applied).ShouldBeTrue();
        session.Snapshot.Revision.ShouldBe(expected: revision + 2);
        session.Inventory.StashPageCount.ShouldBe(expected: 2);
        InventoryItem[] deposits = [.. session.Inventory.Items.Where(predicate: item =>
                item.Location is StashCell { Page: 1 }).OrderBy(keySelector: item =>
                        ((StashCell)item.Location).X)];
        deposits.Select(selector: item => ((StashCell)item.Location).X).ShouldBe(expected: [0, 1]);
        deposits.Select(selector: item => item.Id).Order().ShouldBe(expected: [first.Item.Id, second.Item.Id]);
        deposits.Sum(selector: item => item.Quantity).ShouldBe(expected: 1000);
    }

    /// <summary>An empty stash has one usable page and browsing cannot allocate an absent page.</summary>
    [Fact]
    public void Phase06_E073_EmptyStashAndMissingPagesAreDistinct()
    {
        FoundationSession session = Start(stacks: []);
        ItemActionView empty = Open(session: session);
        empty.StashPageCount.ShouldBe(expected: 1);
        empty.StashPageNumber.ShouldBe(expected: 1);
        empty.External.ShouldBeEmpty();
        FoundationSnapshot snapshot = session.Snapshot;
        ItemActionOutcome absent = Submit(session: session, sequence: 2,
                request: new BrowsePageRequest(token: 1, pageNumber: 2));
        absent.Status.ShouldBe(expected: ItemActionStatus.InvalidPage);
        absent.View.ShouldNotBeNull().StashPageNumber.ShouldBe(expected: 1);
        session.Snapshot.ShouldBeSameAs(expected: snapshot);
        session.Inventory.StashPageCount.ShouldBe(expected: 1);
    }

    /// <summary>Quick withdrawal uses real storage and retries cannot spend or refill a second stack.</summary>
    [Fact]
    public void Phase06_E075_QuickWithdrawalUsesPocketsAndCannotReplay()
    {
        FoundationSession session = Start(stacks: [Stack(id: "IT-02", quantity: 5, count: 2)]);
        ItemPath hand = Seed(session: session, id: "IT-02", quantity: 1,
                location: new Equipment(survivorId: "survivor-01", slot: "left-hand"));
        ItemPath carried = Seed(session: session, id: "IT-02", quantity: 27,
                location: Pocket(session: session, id: "IT-02", slot: "legs"));
        ItemActionView stash = Open(session: session);
        ItemPath first = Path(session: session, id: stash.External[0].Id);
        ItemPath second = Path(session: session, id: stash.External[1].Id);
        ItemActionOutcome withdrawal = Quick(session: session, source: first, sequence: 2,
                direction: QuickTransferDirection.Withdraw);
        withdrawal.Status.ShouldBe(expected: ItemActionStatus.Applied);
        InventoryItem moved = session.Inventory.Find(itemId: first.Item.Id).ShouldNotBeNull();
        moved.Quantity.ShouldBe(expected: 2);
        moved.Location.ShouldBe(expected: Pocket(session: session, id: "IT-02", rotated: true));
        session.Inventory.Find(itemId: carried.Item.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 30);
        session.Inventory.Find(itemId: hand.Item.Id).ShouldBeSameAs(expected: hand.Item);
        FoundationSnapshot snapshot = session.Snapshot;
        Quick(session: session, source: second, sequence: 2, direction: QuickTransferDirection.Withdraw)
                .Replayed.ShouldBeTrue();
        session.Snapshot.ShouldBeSameAs(expected: snapshot);
        session.Inventory.Find(itemId: second.Item.Id).ShouldBeSameAs(expected: second.Item);
    }

    /// <summary>Stack-first placement uses stable page order and reports every affected page.</summary>
    [Fact]
    public void Phase06_E076_CompatibleStacksWinBeforeFreeCellsAndUseStablePageOrder()
    {
        FoundationSession session = Start(stacks: []);
        ItemPath second = Seed(session: session, id: "IT-01", quantity: 498,
                location: Stash(session: session, id: "IT-01", page: 1), pageCount: 2);
        ItemPath first = Seed(session: session, id: "IT-01", quantity: 499,
                location: Stash(session: session, id: "IT-01", x: 1));
        ItemPath source = Seed(session: session, id: "IT-01", quantity: 2,
                location: Pocket(session: session, id: "IT-01"));
        Open(session: session);
        ItemActionOutcome browse = Submit(session: session, sequence: 2,
                request: new BrowsePageRequest(token: 1, pageNumber: 2));
        browse.View.ShouldNotBeNull().StashPageNumber.ShouldBe(expected: 2);
        ItemActionOutcome result = Quick(session: session, source: source, sequence: 3, token: 2);
        result.Status.ShouldBe(expected: ItemActionStatus.Applied);
        result.View.ShouldNotBeNull().StashPageNumber.ShouldBe(expected: 1);
        session.Inventory.Find(itemId: source.Item.Id).ShouldBeNull();
        session.Inventory.Find(itemId: first.Item.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 500);
        session.Inventory.Find(itemId: second.Item.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 499);
        StashPageEffect effect = result.StashEffect.ShouldNotBeNull();
        effect.PageNumber.ShouldBe(expected: 1);
        effect.ChangedCells.AsEnumerable().ShouldBe(expected: [(1, 0)]);
        effect.MorePages.ShouldBe(expected: 1);
        session.Inventory.StashPageCount.ShouldBe(expected: 2);
    }

    /// <summary>Integral page and quantity bounds are checked before any split or allocation.</summary>
    [Fact]
    public void Phase06_E077_PageAndQuantityBoundsDoNotWrapOrTruncate()
    {
        FoundationSession session = Start(stacks: []);
        ItemPath source = Seed(session: session, id: "IT-01", quantity: 3,
                location: Pocket(session: session, id: "IT-01"), pageCount: int.MaxValue);
        Open(session: session);
        FoundationSnapshot before = session.Snapshot;
        long sequence = 1;
        foreach (decimal badPage in new[] { -1m, 0m, 1.5m, int.MaxValue + 1m, decimal.MaxValue })
        {
            Submit(session: session, sequence: ++sequence, request: new BrowsePageRequest(token: 1,
                    pageNumber: badPage)).Status.ShouldBe(expected: ItemActionStatus.InvalidPage);
        }

        ItemActionView maximum = Submit(session: session, sequence: ++sequence,
                request: new BrowsePageRequest(token: 1, pageNumber: int.MaxValue)).View.ShouldNotBeNull();
        maximum.StashPageNumber.ShouldBe(expected: int.MaxValue);
        maximum.External.ShouldBeEmpty();
        long token = sequence;
        StashCell destination = Stash(session: session, id: "IT-01", page: int.MaxValue - 1);
        foreach (decimal badAmount in new[] { -1m, 0m, 1.5m, 3m, decimal.MaxValue })
        {
            Submit(session: session, sequence: ++sequence, request: new PlaceItemRequest(expected: source,
                    destination: destination, token: token, amount: badAmount)).Status
                    .ShouldBe(expected: ItemActionStatus.Incompatible);
        }

        session.Snapshot.ShouldBeSameAs(expected: before);
        Submit(session: session, sequence: ++sequence, request: new PlaceItemRequest(expected: source,
                destination: destination, token: token, amount: 1)).Status
                .ShouldBe(expected: ItemActionStatus.Applied);
        session.Inventory.StashPageCount.ShouldBe(expected: int.MaxValue);
        session.Inventory.Find(itemId: source.Item.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        session.Inventory.Items.Single(predicate: item => item.Location == destination).Quantity
                .ShouldBe(expected: 1);
    }

    /// <summary>A partial merge remains detached when the remainder cannot fit any carried grid.</summary>
    [Fact]
    public void QuickWithdrawal_NoRoom_RejectsWithoutPartialMerge()
    {
        FoundationSession session = Start(stacks: [Stack(id: "IT-02", quantity: 5)]);
        ItemPath arrows = Seed(session: session, id: "IT-02", quantity: 29,
                location: Pocket(session: session, id: "IT-02", rotated: true));
        _ = Seed(session: session, id: "IT-18", quantity: 1,
                location: Pocket(session: session, id: "IT-18", slot: "legs"));
        ItemPath source = Path(session: session, id: Open(session: session).External.Single().Id);
        FoundationSnapshot snapshot = session.Snapshot;
        ItemActionOutcome rejected = Quick(session: session, source: source, sequence: 2,
                direction: QuickTransferDirection.Withdraw);
        rejected.Status.ShouldBe(expected: ItemActionStatus.Capacity);
        session.Snapshot.ShouldBeSameAs(expected: snapshot);
        session.Inventory.Find(itemId: arrows.Item.Id).ShouldBeSameAs(expected: arrows.Item);
        session.Inventory.Find(itemId: source.Item.Id).ShouldBeSameAs(expected: source.Item);
        session.Inventory.Equipped(survivorId: "survivor-01", slot: "right-hand").ShouldBeNull();
    }

    /// <summary>A first backpack goes onto the back, and a second one into the storage that it brought.</summary>
    [Theory]
    [InlineData("IT-23")]
    [InlineData("IT-24")]
    public void QuickWithdrawal_BackpackTooLargeForPockets_GoesOntoTheFreeBack(string id)
    {
        FoundationSession session = Start(stacks: []);
        Open(session: session);
        (long worn, ItemActionStatus first) = Take(session: session, id: id, sequence: 2);
        first.ShouldBe(expected: ItemActionStatus.Applied);
        (long stored, ItemActionStatus second) = Take(session: session, id: id, sequence: 3);
        second.ShouldBe(expected: ItemActionStatus.Applied);
        session.Inventory.Equipped(survivorId: "survivor-01", slot: "backpack").ShouldNotBeNull()
                .Id.ShouldBe(expected: worn);
        session.Inventory.Find(itemId: stored).ShouldNotBeNull().Location.ShouldBeOfType<ContainerCell>()
                .ContainerId.ShouldBe(expected: worn);
    }

    /// <summary>A weapon too large for the pockets fills the free hands, right first, and replaces none.</summary>
    [Fact]
    public void QuickWithdrawal_WeaponTooLargeForPockets_FillsFreeHandsThenRejects()
    {
        FoundationSession session = Start(stacks: []);
        Open(session: session);
        (long right, ItemActionStatus first) = Take(session: session, id: "IT-06", sequence: 2);
        first.ShouldBe(expected: ItemActionStatus.Applied);
        (long left, ItemActionStatus second) = Take(session: session, id: "IT-06", sequence: 3);
        second.ShouldBe(expected: ItemActionStatus.Applied);
        (long refused, ItemActionStatus third) = Take(session: session, id: "IT-06", sequence: 4);
        third.ShouldBe(expected: ItemActionStatus.Capacity);
        session.Inventory.Equipped(survivorId: "survivor-01", slot: "right-hand").ShouldNotBeNull()
                .Id.ShouldBe(expected: right);
        session.Inventory.Equipped(survivorId: "survivor-01", slot: "left-hand").ShouldNotBeNull()
                .Id.ShouldBe(expected: left);
        session.Inventory.Find(itemId: refused).ShouldNotBeNull().Location
                .ShouldBe(expected: Stash(session: session, id: "IT-06"));
    }

    /// <summary>A contested last stash item appears only in the winner's personal inventory.</summary>
    [Fact]
    public async Task QuickWithdrawal_ContestedLastStashItem_PublishesOneOwner()
    {
        FoundationSession session = Start(stacks: [Stack(id: "IT-01", quantity: 11)]);
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "Guest")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        ItemPath source = Path(session: session, id: Open(session: session).External.Single().Id);
        Open(session: session, binding: "guest");
        long revision = session.Snapshot.Revision;
        Task<ItemActionOutcome> host = Task.Run(function: () => Quick(session: session, source: source,
                sequence: 2, direction: QuickTransferDirection.Withdraw));
        Task<ItemActionOutcome> guest = Task.Run(function: () => Quick(session: session, source: source,
                sequence: 2, binding: "guest", direction: QuickTransferDirection.Withdraw));
        ItemActionOutcome[] results = await Task.WhenAll(tasks: [host, guest]);
        ItemActionView winner = results.Single(predicate: result => result.Status == ItemActionStatus.Applied)
                .View.ShouldNotBeNull();
        ItemActionView loser = results.Single(predicate: result => result.Status
                == ItemActionStatus.StaleItem).View.ShouldNotBeNull();
        winner.Personal.Single(predicate: item => item.Id == source.Item.Id).Quantity.ShouldBe(expected: 11);
        loser.Personal.Any(predicate: item => item.Id == source.Item.Id).ShouldBeFalse();
        winner.External.ShouldBeEmpty();
        loser.External.ShouldBeEmpty();
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
    }

    private static FoundationSession Start(ImmutableArray<StartingStack> stacks)
    {
        RunDefinitions baseline = RunDefinitions.Default;
        var settings = new InventorySettings(stashGrid: new GridSize(width: 4, height: 4),
                maximumContainerLevels: 3, quickSlotCount: 4, localUnits: 3, stashUnits: 4);
        var start = new StartSettings(survivorCount: 8, role: "unassigned",
                outfit: baseline.StartingOutfit, stash: stacks);
        var survivors = new SurvivorSettings(maximumHealth: 100, maximumStamina: 100,
                refugeUnits: 12, dangerUnits: 12);
        var definitions = new RunDefinitions(start: start, survivors: survivors, inventory: settings,
                items: baseline.Items);
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [], blockers: [], hostiles: [],
                anchors: [new WorldAnchor(id: RunWorld.StashId, contact: new WorldPoint(x: -4000, y: 0),
                        kind: WorldAccess.Stash)]);
        return new FoundationSession(sessionId: "stash-session", playerId: "host", actorId: "actor",
                secret: "stash-session", world: world, definitions: definitions);
    }

    private static ItemActionView Open(FoundationSession session, string binding = "local")
    {
        var target = new ExternalAccessTarget(kind: WorldAccess.Stash, id: RunWorld.StashId);
        ItemActionOutcome result = Submit(session: session, sequence: 1,
                request: new SelectTargetRequest(target: target), binding: binding);
        result.Status.ShouldBe(expected: ItemActionStatus.Ready);
        return result.View.ShouldNotBeNull();
    }

    private static ItemActionOutcome Submit(FoundationSession session, long sequence,
            ItemActionRequest request, string binding = "local")
    {
        ControlLease lease = session.Population.FindLease(bindingId: binding).ShouldNotBeNull();
        var controller = new ItemActionController(sessionId: lease.SessionId, bindingId: binding,
                generation: lease.Generation);
        return session.ItemActions.Submit(controller: controller, sequence: sequence, request: request);
    }

    private static ItemActionOutcome Quick(FoundationSession session, ItemPath source,
            long sequence, long token = 1, string binding = "local",
            QuickTransferDirection direction = QuickTransferDirection.Deposit)
    {
        return Submit(session: session, sequence: sequence, request: new QuickTransferRequest(
                expected: source, token: token, direction: direction), binding: binding);
    }

    /// <summary>Puts one item on the open stash page and withdraws it with Ctrl + click.</summary>
    private static (long item, ItemActionStatus status) Take(FoundationSession session, string id, long sequence)
    {
        ItemPath source = Seed(session: session, id: id, quantity: 1, location: Stash(session: session, id: id));
        return (source.Item.Id, Quick(session: session, source: source, sequence: sequence,
                direction: QuickTransferDirection.Withdraw).Status);
    }

    private static ItemPath Seed(FoundationSession session, string id, int quantity,
            InventoryLocation location, int? pageCount = null)
    {
        long itemId = session.Inventory.NextItemId;
        ItemDefinition rule = session.Definitions.Items[id];
        var item = new InventoryItem(id: itemId, definitionId: id, quantity: quantity,
                condition: rule.MaximumCondition, location: location, storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => new RunInventory(items: inventory.Items.Add(item: item),
                stashGrid: inventory.StashGrid, stashPageCount: pageCount ?? inventory.StashPageCount,
                nextItemId: itemId + 1, quickReferences: inventory.QuickReferences)).ShouldBeTrue();
        return Path(session: session, id: itemId);
    }

    private static ItemPath Path(FoundationSession session, long id)
    {
        return session.Inventory.PathTo(itemId: id).ShouldNotBeNull();
    }

    private static ContainerCell Pocket(FoundationSession session, string id,
            string owner = "survivor-01", string slot = "torso-clothing", bool rotated = false)
    {
        InventoryItem container = session.Inventory.Equipped(survivorId: owner, slot: slot).ShouldNotBeNull();
        return RunItemTransfer.Container(definition: session.Definitions.Items[id], containerId: container.Id,
                x: 0, y: 0, rotated: rotated);
    }

    private static StashCell Stash(FoundationSession session, string id, int page = 0, int x = 0)
    {
        return RunItemTransfer.Stash(definition: session.Definitions.Items[id], page: page, x: x, y: 0);
    }

    private static StartingStack Stack(string id, int quantity = 1, int count = 1)
    {
        return new StartingStack(itemId: id, quantity: quantity, count: count);
    }
}
