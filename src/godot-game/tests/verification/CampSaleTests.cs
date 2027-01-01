using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves stash food sales at the main building: exact terms, stash-only effects and one commit.</summary>
[Trait("Tier", "1")]
public sealed class CampSaleTests
{
    /// <summary>A visible quote sells stash food once and adds exact proceeds to the stash only.</summary>
    [Fact]
    public void Sell_VisibleQuote_CommitsFoodAndProceedsOnce()
    {
        FoundationSession session = Start();
        InventoryItem[] carried = NonStash(session: session);
        long revision = session.Snapshot.Revision;
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 4, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Stock(session: session, food: "IT-08").ShouldBe(expected: 16);
        StashMoney(session: session).ShouldBe(expected: 2004);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        CampEvent sale = Events(session: session).Single();
        sale.Kind.ShouldBe(expected: CampEventKind.SaleProceeds);
        sale.Subject.ShouldBe(expected: SurvivorsMeleeTests.Owner);
        NonStash(session: session).ShouldBe(expected: carried);
    }

    /// <summary>Every whole quantity from one through the actual stash stock sells; outside it nothing moves.</summary>
    [Fact]
    public void Phase07_E019_SaleAcceptsOneThroughActualStashStock()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        StashMoney(session: session).ShouldBe(expected: 2001);
        Sell(session: session, sequence: 2, food: "IT-08", quantity: 19, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Stock(session: session, food: "IT-08").ShouldBe(expected: 0);
        StashMoney(session: session).ShouldBe(expected: 2020);
        Sell(session: session, sequence: 3, food: "IT-09", quantity: 1, unitPrice: 2)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        StashMoney(session: session).ShouldBe(expected: 2022);
        Sell(session: session, sequence: 4, food: "IT-10", quantity: 1, unitPrice: 4)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        StashMoney(session: session).ShouldBe(expected: 2026);
        RunPublication before = CampSeamTests.Root(session: session);
        Sell(session: session, sequence: 5, food: "IT-09", quantity: 0, unitPrice: 2)
                .ShouldBe(expected: (CampActionStatus.InvalidQuantity, false));
        Sell(session: session, sequence: 6, food: "IT-09", quantity: 10, unitPrice: 2)
                .ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
        FoundationSession full = Start();
        int pages = FillStashWithMoney(session: full);
        Sell(session: full, sequence: 1, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        full.Inventory.StashPageCount.ShouldBe(expected: pages + 1);
        InventoryItem minted = full.Inventory.Items.Single(predicate: item =>
                item.Location is StashCell { Page: var page } && page == pages);
        minted.DefinitionId.ShouldBe(expected: "IT-01");
        minted.Quantity.ShouldBe(expected: 1);
        ((StashCell)minted.Location).ShouldBe(expected: RunItemTransfer.Stash(
                definition: full.Definitions.Items["IT-01"], page: pages, x: 0, y: 0));
    }

    /// <summary>No stock sells nothing, an empty request is invalid, and a moneyless stash gains a new stack.</summary>
    [Fact]
    public void Phase07_E021_EmptyStashFoodSellsNothing()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 20, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunInventory inventory = session.Inventory;
        Sell(session: session, sequence: 2, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        using var empty = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: 3,
                kind: "camp-sell", request: empty.RootElement)
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        InventoryItem[] stashMoney = DirectStash(session: session, definitionId: "IT-01");
        session.TryEditInventory(edit: (current, _, _) => current.WithItems(items: current.Items.RemoveRange(
                items: stashMoney))).ShouldBeTrue();
        StashMoney(session: session).ShouldBe(expected: 0);
        long next = session.Inventory.NextItemId;
        Sell(session: session, sequence: 4, food: "IT-09", quantity: 3, unitPrice: 2)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        InventoryItem money = DirectStash(session: session, definitionId: "IT-01").Single();
        (money.Id, money.Quantity).ShouldBe(expected: (next, 6));
    }

    /// <summary>A sale draws stacks in ID order and proceeds top up existing stacks before free cells.</summary>
    [Fact]
    public void Phase07_E022_SaleDrawsStacksInIdOrderAndTopsUpFirst()
    {
        FoundationSession session = Start();
        InventoryItem[] berries = [.. DirectStash(session: session, definitionId: "IT-08")
                .OrderBy(keySelector: item => item.Id)];
        berries.Length.ShouldBe(expected: 2);
        SurvivorsInventoryTests.Reverse(session: session);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 12, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        session.Inventory.Find(itemId: berries[0].Id).ShouldBeNull();
        InventoryItem rest = session.Inventory.Find(itemId: berries[1].Id).ShouldNotBeNull();
        (rest.Quantity, rest.Location).ShouldBe(expected: (8, berries[1].Location));
        FoundationSession topped = Start();
        InventoryItem partial = SurvivorsInventoryTests.Seed(session: topped, definitionId: "IT-01", quantity: 495);
        StashCell free = FirstFreeCell(session: topped, definitionId: "IT-01");
        long next = topped.Inventory.NextItemId;
        Sell(session: topped, sequence: 1, food: "IT-08", quantity: 7, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        topped.Inventory.Find(itemId: partial.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 500);
        InventoryItem change = topped.Inventory.Find(itemId: next).ShouldNotBeNull();
        (change.DefinitionId, change.Quantity, change.Location).ShouldBe(expected: ("IT-01", 2, free));
        StashMoney(session: topped).ShouldBe(expected: 2502);
    }

    /// <summary>A repeated sale replays its receipt, also after a snapshot round trip, and sells no more.</summary>
    [Fact]
    public void Phase07_E024_RepeatedSaleCommitsOnce()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunInventory inventory = session.Inventory;
        long revision = session.Snapshot.Revision;
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        session.Snapshot.Revision.ShouldBe(expected: revision);
        Events(session: session).Count(predicate: item => item.Kind == CampEventKind.SaleProceeds)
                .ShouldBe(expected: 1);
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        Near(session: session);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (17, 2003));
        Events(session: session).Count(predicate: item => item.Kind == CampEventKind.SaleProceeds)
                .ShouldBe(expected: 1);
        Sell(session: session, sequence: 2, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (14, 2006));
        Events(session: session).Count(predicate: item => item.Kind == CampEventKind.SaleProceeds)
                .ShouldBe(expected: 2);
    }

    /// <summary>A sale changes only the selected stash food and stash money, and never sells out of reach.</summary>
    [Fact]
    public void Phase07_E020_SaleTouchesOnlySelectedStashFood()
    {
        FoundationSession session = Start();
        _ = Carry(session: session, definitionId: "IT-08", quantity: 5);
        _ = Carry(session: session, definitionId: "IT-01", quantity: 9, x: 1);
        _ = Carry(session: session, definitionId: "IT-08", quantity: 6, owner: "survivor-03");
        InventoryItem[] carried = NonStash(session: session);
        InventoryItem[] others = OtherStash(session: session);
        int money = StashMoney(session: session);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (17, money + 3));
        NonStash(session: session).ShouldBe(expected: carried);
        OtherStash(session: session).ShouldBe(expected: others);
        (CampPaymentTests.Carried(session: session), CampPaymentTests.HudMoney(session: session))
                .ShouldBe(expected: (9L, 9L));
        long sequence = 1;
        foreach (string food in new[] { "IT-01", "IT-02", "IT-11" })
        {
            sequence++;
            Sell(session: session, sequence: sequence, food: food, quantity: 1, unitPrice: 1)
                    .ShouldBe(expected: (CampActionStatus.NotEligible, false), customMessage: food);
        }

        Away(session: session);
        RunPublication before = CampSeamTests.Root(session: session);
        Sell(session: session, sequence: 9, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.OutOfReach, false));
        CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
    }

    /// <summary>Inexact or malformed terms are rejected; accepted sales add exactly quantity times price.</summary>
    [Fact]
    public void Phase07_E023_SaleTermsAreExactIntegers()
    {
        FoundationSession session = Start();
        RunInventory inventory = session.Inventory;
        long sequence = 0;
        foreach (decimal quantity in new[] { 2.5m, 0m, -1m, 2147483648m })
        {
            sequence++;
            Sell(session: session, sequence: sequence, food: "IT-08", quantity: quantity, unitPrice: 1)
                    .ShouldBe(expected: (CampActionStatus.InvalidQuantity, false));
        }

        string overlong = string.Empty.PadRight(totalWidth: 129, paddingChar: 'F');
        foreach (string json in new[]
        {
            """{"Food":"IT-08","Quantity":1,"UnitPrice":1.5}""", """{"Food":"IT-08","Quantity":1,"UnitPrice":"1"}""",
            """{"Food":"IT-08","Quantity":1}""", """{"Food":"IT-08","Quantity":1,"UnitPrice":1,"Extra":0}""",
            """{"Food":"IT-08","Food":"IT-09","Quantity":1,"UnitPrice":1}""",
            """{"Food":"","Quantity":1,"UnitPrice":1}""", """{"Food":null,"Quantity":1,"UnitPrice":1}""",
            $$"""{"Food":"{{overlong}}","Quantity":1,"UnitPrice":1}""",
        })
        {
            sequence++;
            SellRaw(session: session, sequence: sequence, json: json)
                    .ShouldBe(expected: (CampActionStatus.InvalidAction, false), customMessage: json);
        }

        Sell(session: session, sequence: ++sequence, food: "IT-08", quantity: 1, unitPrice: 2)
                .ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        Sell(session: session, sequence: ++sequence, food: "it-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.NotEligible, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        foreach ((string food, int quantity, int price) in new[] { ("IT-08", 7, 1), ("IT-09", 3, 2), ("IT-10", 2, 4),
            ("IT-28", 2, 1) })
        {
            int money = StashMoney(session: session);
            Sell(session: session, sequence: ++sequence, food: food, quantity: quantity, unitPrice: price)
                    .ShouldBe(expected: (CampActionStatus.Accepted, false));
            StashMoney(session: session).ShouldBe(expected: money + quantity * price);
        }
    }

    /// <summary>Last stash stock raced by two sellers, or by a seller and a withdrawal, moves once.</summary>
    [Fact]
    public async Task Phase07_E025_CompetingSaleAndWithdrawalCommitOnce()
    {
        FoundationSession session = LastStack();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.CanReach(bindingId: "guest", kind: WorldAccess.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        Task<(CampActionStatus, bool)> host = Task.Run(function: () => Sell(session: session, sequence: 2,
                food: "IT-08", quantity: 10, unitPrice: 1));
        Task<(CampActionStatus, bool)> other = Task.Run(function: () => Sell(session: session, sequence: 1,
                food: "IT-08", quantity: 10, unitPrice: 1, controller: guest));
        (CampActionStatus, bool)[] results = await Task.WhenAll(tasks: [host, other]);
        results.Select(selector: result => result.Item1).ShouldBe(
                expected: [CampActionStatus.Accepted, CampActionStatus.StaleQuote], ignoreOrder: true);
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (0, 2020));
        await SaleRacesWithdrawal();
    }

    /// <summary>Sale rows list each food with its price; stock and reach decide the status.</summary>
    [Fact]
    public void SaleEligibility_StockAndReach_ReportEachFood()
    {
        FoundationSession session = Start();
        SaleRows(session: session).ShouldBe(expected:
        [
            ("IT-08", 1, CampActionStatus.Accepted), ("IT-09", 2, CampActionStatus.Accepted),
            ("IT-10", 4, CampActionStatus.Accepted), ("IT-28", 1, CampActionStatus.Accepted),
        ]);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 20, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        SaleRows(session: session).Select(selector: row => row.status).ShouldBe(expected:
                [CampActionStatus.NotEligible, CampActionStatus.Accepted, CampActionStatus.Accepted,
                    CampActionStatus.Accepted]);
        Away(session: session);
        SaleRows(session: session).ShouldBe(expected:
        [
            ("IT-08", 1, CampActionStatus.OutOfReach), ("IT-09", 2, CampActionStatus.OutOfReach),
            ("IT-10", 4, CampActionStatus.OutOfReach), ("IT-28", 1, CampActionStatus.OutOfReach),
        ]);
    }

    /// <summary>Starts a combat session with every starting survivor at the main building.</summary>
    internal static FoundationSession Start()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: RunWorld.Foundation);
        Near(session: session);
        return session;
    }

    /// <summary>Moves the stash anchor onto the local survivor's contact point unless it already reaches.</summary>
    internal static void Near(FoundationSession session)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor owner = SurvivorsMeleeTests.Survivor(session: session);
        if (!CampEconomyActions.AtMainBuilding(root: root, survivor: owner))
        {
            MoveStash(session: session, contact: root.World.ActorContact(survivor: owner));
        }
    }

    /// <summary>Moves the stash anchor five units beyond the local survivor.</summary>
    internal static void Away(FoundationSession session)
    {
        WorldPoint contact = CampSeamTests.Root(session: session).World.ActorContact(
                survivor: SurvivorsMeleeTests.Survivor(session: session));
        MoveStash(session: session, contact: new WorldPoint(x: contact.X + 5000, y: contact.Y));
    }

    /// <summary>Stores a new item in a cell of the owner's equipped container.</summary>
    internal static InventoryItem Carry(FoundationSession session, string definitionId, int quantity,
            string owner = SurvivorsMeleeTests.Owner, string slot = "torso-clothing", int x = 0, int y = 0)
    {
        InventoryItem container = session.Inventory.Equipped(survivorId: owner, slot: slot).ShouldNotBeNull();
        ItemDefinition rule = session.Definitions.Items[definitionId];
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: rule.MaximumCondition, location: RunItemTransfer.Container(
                        definition: rule, containerId: container.Id, x: x, y: y), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item;
    }

    /// <summary>Submits one camp sale with the given terms through the real camp command.</summary>
    internal static (CampActionStatus, bool) Sell(FoundationSession session, long sequence, string food,
            decimal quantity, int unitPrice, ItemActionController? controller = null)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Food = food,
            Quantity = quantity,
            UnitPrice = unitPrice,
        });
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: "camp-sell", request: request);
    }

    /// <summary>Reads the money held directly in stash cells.</summary>
    internal static int StashMoney(FoundationSession session)
    {
        return RunStash.StashQuantity(inventory: session.Inventory,
                definitionId: session.Definitions.Camp.Jobs.MoneyItemId);
    }

    /// <summary>Reads the committed camp events.</summary>
    internal static ImmutableArray<CampEvent> Events(FoundationSession session)
    {
        return CampSeamTests.Root(session: session).Camp.Events;
    }

    /// <summary>Reads one food's direct stash stock.</summary>
    internal static int Stock(FoundationSession session, string food)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: food);
    }

    /// <summary>Lists the items of one definition held directly in stash cells.</summary>
    internal static InventoryItem[] DirectStash(FoundationSession session, string definitionId)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is StashCell
                && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: definitionId))];
    }

    /// <summary>Lists every item outside stash cells in ID order.</summary>
    internal static InventoryItem[] NonStash(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is not StashCell)
                .OrderBy(keySelector: item => item.Id)];
    }

    private static (CampActionStatus, bool) SellRaw(FoundationSession session, long sequence, string json)
    {
        using var request = JsonDocument.Parse(json: json);
        return RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                kind: "camp-sell", request: request.RootElement);
    }

    private static InventoryItem[] OtherStash(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is StashCell
                && item.DefinitionId is not "IT-08" and not "IT-01").OrderBy(keySelector: item => item.Id)];
    }

    private static (string? target, int? price, CampActionStatus status)[] SaleRows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: CampSeamTests.Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session)).Where(predicate: row => row.Kind is "camp-sell")
                .Select(selector: row => (row.TargetId, row.Price, row.Status))];
    }

    private static FoundationSession LastStack()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 10, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        DirectStash(session: session, definitionId: "IT-08").Single().Quantity.ShouldBe(expected: 10);
        return session;
    }

    private static int AllBerries(FoundationSession session)
    {
        return session.Inventory.Items.Where(predicate: item => item.DefinitionId is "IT-08")
                .Sum(selector: item => item.Quantity);
    }

    private static async Task SaleRacesWithdrawal()
    {
        FoundationSession session = LastStack();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.CanReach(bindingId: "guest", kind: WorldAccess.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        var stash = new ExternalAccessTarget(kind: WorldAccess.Stash, id: RunWorld.StashId);
        session.ItemActions.Submit(controller: guest, sequence: 1, request: new SelectTargetRequest(target: stash))
                .Status.ShouldBe(expected: ItemActionStatus.Ready);
        ItemPath source = session.Inventory.PathTo(itemId: DirectStash(session: session,
                definitionId: "IT-08").Single().Id).ShouldNotBeNull();
        long revision = session.Snapshot.Revision;
        Task<(CampActionStatus, bool)> sale = Task.Run(function: () => Sell(session: session, sequence: 2,
                food: "IT-08", quantity: 10, unitPrice: 1));
        Task<ItemActionOutcome> withdrawal = Task.Run(function: () => session.ItemActions.Submit(
                controller: guest, sequence: 2, request: new QuickTransferRequest(expected: source, token: 1,
                        direction: QuickTransferDirection.Withdraw)));
        (CampActionStatus status, _) = await sale;
        ItemActionOutcome transfer = await withdrawal;
        bool sold = status == CampActionStatus.Accepted;
        bool withdrew = transfer.Status == ItemActionStatus.Applied;
        sold.ShouldNotBe(expected: withdrew);
        if (sold)
        {
            transfer.Status.ShouldBe(expected: ItemActionStatus.StaleItem);
        }
        else
        {
            status.ShouldBe(expected: CampActionStatus.StaleQuote);
        }

        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        (AllBerries(session: session) + (sold ? 10 : 0)).ShouldBe(expected: 10);
        StashMoney(session: session).ShouldBe(expected: sold ? 2020 : 2010);
    }

    private static void MoveStash(FoundationSession session, WorldPoint contact)
    {
        RunWorld world = CampSeamTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: [.. world.Anchors.Select(selector: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                        ? new WorldAnchor(id: anchor.Id, contact: contact, kind: anchor.Kind) : anchor)]))
                .ShouldBeTrue();
    }

    private static int FillStashWithMoney(FoundationSession session)
    {
        int pages = session.Inventory.StashPageCount;
        session.TryEditInventory(edit: (inventory, definitions, _) =>
        {
            ItemDefinition money = definitions.Items["IT-01"];
            RunInventory current = inventory;
            while (InventoryCellSearch.FindStashCell(inventory: current, definition: money) is { } cell
                    && cell.Page < pages)
            {
                current = current.WithItems(items: current.Items.Add(item: new InventoryItem(id: current.NextItemId,
                        definitionId: money.Id, quantity: 500, condition: null, location: cell, storageGrid: null)),
                        nextItemId: current.NextItemId + 1);
            }

            return current;
        }).ShouldBeTrue();
        session.Inventory.StashPageCount.ShouldBe(expected: pages);
        return pages;
    }

    private static StashCell FirstFreeCell(FoundationSession session, string definitionId)
    {
        ItemDefinition rule = session.Definitions.Items[definitionId];
        GridCell[] occupied = [.. session.Inventory.Items.Select(selector: item => item.Location)
                .OfType<StashCell>()];
        for (int page = 0; page < session.Inventory.StashPageCount; page++)
        {
            for (int y = 0; y < session.Inventory.StashGrid.Height; y++)
            {
                for (int x = 0; x < session.Inventory.StashGrid.Width; x++)
                {
                    StashCell cell = RunItemTransfer.Stash(definition: rule, page: page, x: x, y: y);
                    if (!occupied.Any(predicate: other => RunItemTransfer.Overlaps(first: cell, second: other)))
                    {
                        return cell;
                    }
                }
            }
        }

        throw new InvalidOperationException(message: "No free stash cell.");
    }
}
