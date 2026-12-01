using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves stash food sales at the main building: exact terms, stash-only effects and one commit.</summary>
[Trait("Tier", "1")]
public sealed class Phase07SaleTests
{
    /// <summary>A visible quote sells stash food once and adds exact proceeds to the stash only.</summary>
    [Fact]
    public void Sell_VisibleQuote_CommitsFoodAndProceedsOnce()
    {
        FoundationSession session = Start();
        RunInventory.Item[] carried = NonStash(session: session);
        long revision = session.Snapshot.Revision;
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 4, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Stock(session: session, food: "IT-08").ShouldBe(expected: 16);
        StashMoney(session: session).ShouldBe(expected: 204);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        RunCamp.Event sale = Events(session: session).Single();
        sale.Kind.ShouldBe(expected: RunCamp.EventKind.SaleProceeds);
        sale.Subject.ShouldBe(expected: Phase06MeleeTests.Owner);
        NonStash(session: session).ShouldBe(expected: carried);
    }

    /// <summary>Every whole quantity from one through the actual stash stock sells; outside it nothing moves.</summary>
    [Fact]
    public void Phase07_E019_SaleAcceptsOneThroughActualStashStock()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        StashMoney(session: session).ShouldBe(expected: 201);
        Sell(session: session, sequence: 2, food: "IT-08", quantity: 19, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Stock(session: session, food: "IT-08").ShouldBe(expected: 0);
        StashMoney(session: session).ShouldBe(expected: 220);
        Sell(session: session, sequence: 3, food: "IT-09", quantity: 1, unitPrice: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        StashMoney(session: session).ShouldBe(expected: 222);
        Sell(session: session, sequence: 4, food: "IT-10", quantity: 1, unitPrice: 4)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        StashMoney(session: session).ShouldBe(expected: 226);
        FoundationSession.RunPublication before = Phase07CampSeamTests.Root(session: session);
        Sell(session: session, sequence: 5, food: "IT-09", quantity: 0, unitPrice: 2)
                .ShouldBe(expected: (RunCamp.Status.InvalidQuantity, false));
        Sell(session: session, sequence: 6, food: "IT-09", quantity: 10, unitPrice: 2)
                .ShouldBe(expected: (RunCamp.Status.StaleQuote, false));
        Phase07CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
        FoundationSession full = Start();
        int pages = FillStashWithMoney(session: full);
        Sell(session: full, sequence: 1, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        full.Inventory.StashPageCount.ShouldBe(expected: pages + 1);
        RunInventory.Item minted = full.Inventory.Items.Single(predicate: item =>
                item.Location is RunInventory.StashCell { Page: var page } && page == pages);
        minted.DefinitionId.ShouldBe(expected: "IT-01");
        minted.Quantity.ShouldBe(expected: 1);
        ((RunInventory.StashCell)minted.Location).ShouldBe(expected: RunItemTransfer.Stash(
                definition: full.Definitions.Items["IT-01"], page: pages, x: 0, y: 0));
    }

    /// <summary>No stock sells nothing, an empty request is invalid, and a moneyless stash gains a new stack.</summary>
    [Fact]
    public void Phase07_E021_EmptyStashFoodSellsNothing()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 20, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunInventory inventory = session.Inventory;
        Sell(session: session, sequence: 2, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.StaleQuote, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        using var empty = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: 3,
                kind: "camp-sell", request: empty.RootElement)
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        RunInventory.Item[] stashMoney = DirectStash(session: session, definitionId: "IT-01");
        session.TryEditInventory(edit: (current, _, _) => current.WithItems(items: current.Items.RemoveRange(
                items: stashMoney))).ShouldBeTrue();
        StashMoney(session: session).ShouldBe(expected: 0);
        long next = session.Inventory.NextItemId;
        Sell(session: session, sequence: 4, food: "IT-09", quantity: 3, unitPrice: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunInventory.Item money = DirectStash(session: session, definitionId: "IT-01").Single();
        (money.Id, money.Quantity).ShouldBe(expected: (next, 6));
    }

    /// <summary>A sale draws stacks in ID order and proceeds top up existing stacks before free cells.</summary>
    [Fact]
    public void Phase07_E022_SaleDrawsStacksInIdOrderAndTopsUpFirst()
    {
        FoundationSession session = Start();
        RunInventory.Item[] berries = [.. DirectStash(session: session, definitionId: "IT-08")
                .OrderBy(keySelector: item => item.Id)];
        berries.Length.ShouldBe(expected: 2);
        Phase06InventoryTests.Reverse(session: session);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 12, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Inventory.Find(itemId: berries[0].Id).ShouldBeNull();
        RunInventory.Item rest = session.Inventory.Find(itemId: berries[1].Id).ShouldNotBeNull();
        (rest.Quantity, rest.Location).ShouldBe(expected: (8, berries[1].Location));
        FoundationSession topped = Start();
        RunInventory.Item partial = Phase06InventoryTests.Seed(session: topped, definitionId: "IT-01", quantity: 95);
        RunInventory.StashCell free = FirstFreeCell(session: topped, definitionId: "IT-01");
        long next = topped.Inventory.NextItemId;
        Sell(session: topped, sequence: 1, food: "IT-08", quantity: 7, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        topped.Inventory.Find(itemId: partial.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 100);
        RunInventory.Item change = topped.Inventory.Find(itemId: next).ShouldNotBeNull();
        (change.DefinitionId, change.Quantity, change.Location).ShouldBe(expected: ("IT-01", 2, free));
        StashMoney(session: topped).ShouldBe(expected: 302);
    }

    /// <summary>A repeated sale replays its receipt, also after a snapshot round trip, and sells no more.</summary>
    [Fact]
    public void Phase07_E024_RepeatedSaleCommitsOnce()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunInventory inventory = session.Inventory;
        long revision = session.Snapshot.Revision;
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        session.Snapshot.Revision.ShouldBe(expected: revision);
        Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.SaleProceeds)
                .ShouldBe(expected: 1);
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        Near(session: session);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (17, 203));
        Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.SaleProceeds)
                .ShouldBe(expected: 1);
        Sell(session: session, sequence: 2, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (14, 206));
        Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.SaleProceeds)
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
        RunInventory.Item[] carried = NonStash(session: session);
        RunInventory.Item[] others = OtherStash(session: session);
        int money = StashMoney(session: session);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 3, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (17, money + 3));
        NonStash(session: session).ShouldBe(expected: carried);
        OtherStash(session: session).ShouldBe(expected: others);
        (Phase07PaymentTests.Carried(session: session), Phase07PaymentTests.HudMoney(session: session))
                .ShouldBe(expected: (9L, 9L));
        long sequence = 1;
        foreach (string food in new[] { "IT-01", "IT-02", "IT-11" })
        {
            sequence++;
            Sell(session: session, sequence: sequence, food: food, quantity: 1, unitPrice: 1)
                    .ShouldBe(expected: (RunCamp.Status.NotEligible, false), customMessage: food);
        }

        Away(session: session);
        FoundationSession.RunPublication before = Phase07CampSeamTests.Root(session: session);
        Sell(session: session, sequence: 9, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.OutOfReach, false));
        Phase07CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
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
                    .ShouldBe(expected: (RunCamp.Status.InvalidQuantity, false));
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
                    .ShouldBe(expected: (RunCamp.Status.InvalidAction, false), customMessage: json);
        }

        Sell(session: session, sequence: ++sequence, food: "IT-08", quantity: 1, unitPrice: 2)
                .ShouldBe(expected: (RunCamp.Status.StaleQuote, false));
        Sell(session: session, sequence: ++sequence, food: "it-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.NotEligible, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        foreach ((string food, int quantity, int price) in new[] { ("IT-08", 7, 1), ("IT-09", 3, 2), ("IT-10", 2, 4) })
        {
            int money = StashMoney(session: session);
            Sell(session: session, sequence: ++sequence, food: food, quantity: quantity, unitPrice: price)
                    .ShouldBe(expected: (RunCamp.Status.Accepted, false));
            StashMoney(session: session).ShouldBe(expected: money + quantity * price);
        }
    }

    /// <summary>Last stash stock raced by two sellers, or by a seller and a withdrawal, moves once.</summary>
    [Fact]
    public async Task Phase07_E025_CompetingSaleAndWithdrawalCommitOnce()
    {
        FoundationSession session = LastStack();
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        session.CanReach(bindingId: "guest", kind: RunWorld.Access.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        Task<(RunCamp.Status, bool)> host = Task.Run(function: () => Sell(session: session, sequence: 2,
                food: "IT-08", quantity: 10, unitPrice: 1));
        Task<(RunCamp.Status, bool)> other = Task.Run(function: () => Sell(session: session, sequence: 1,
                food: "IT-08", quantity: 10, unitPrice: 1, controller: guest));
        (RunCamp.Status, bool)[] results = await Task.WhenAll(tasks: [host, other]);
        results.Select(selector: result => result.Item1).ShouldBe(
                expected: [RunCamp.Status.Accepted, RunCamp.Status.StaleQuote], ignoreOrder: true);
        (Stock(session: session, food: "IT-08"), StashMoney(session: session)).ShouldBe(expected: (0, 220));
        await SaleRacesWithdrawal();
    }

    /// <summary>Sale rows list each food with its price; stock and reach decide the status.</summary>
    [Fact]
    public void SaleEligibility_StockAndReach_ReportEachFood()
    {
        FoundationSession session = Start();
        SaleRows(session: session).ShouldBe(expected:
        [
            ("IT-08", 1, RunCamp.Status.Accepted), ("IT-09", 2, RunCamp.Status.Accepted),
            ("IT-10", 4, RunCamp.Status.Accepted),
        ]);
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 20, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        SaleRows(session: session).Select(selector: row => row.status).ShouldBe(expected:
                [RunCamp.Status.NotEligible, RunCamp.Status.Accepted, RunCamp.Status.Accepted]);
        Away(session: session);
        SaleRows(session: session).ShouldBe(expected:
        [
            ("IT-08", 1, RunCamp.Status.OutOfReach), ("IT-09", 2, RunCamp.Status.OutOfReach),
            ("IT-10", 4, RunCamp.Status.OutOfReach),
        ]);
        RunCampActions.Eligibility[] economy = [.. RunCampActions.Eligibilities(
                root: Phase07CampSeamTests.Root(session: session), actor: Phase06MeleeTests.Survivor(session: session))
                .Where(predicate: row => row.Kind is "camp-recruit" or "camp-role")];
        economy.Select(selector: row => (row.Kind, row.TargetId, row.Price, row.Status)).ShouldBe(expected:
        [
            ("camp-recruit", null, null, RunCamp.Status.Unavailable),
            ("camp-role", null, null, RunCamp.Status.Unavailable),
        ]);
    }

    /// <summary>Starts a combat session with every starting survivor at the main building.</summary>
    internal static FoundationSession Start()
    {
        FoundationSession session = Phase06MeleeTests.Start(world: RunWorld.Foundation);
        Near(session: session);
        return session;
    }

    /// <summary>Moves the stash anchor onto the local survivor's contact point unless it already reaches.</summary>
    internal static void Near(FoundationSession session)
    {
        FoundationSession.RunPublication root = Phase07CampSeamTests.Root(session: session);
        RunPopulation.Survivor owner = Phase06MeleeTests.Survivor(session: session);
        if (!RunCampActions.AtMainBuilding(root: root, survivor: owner))
        {
            MoveStash(session: session, contact: root.World.ActorContact(survivor: owner));
        }
    }

    /// <summary>Moves the stash anchor five units beyond the local survivor.</summary>
    internal static void Away(FoundationSession session)
    {
        RunWorld.Point contact = Phase07CampSeamTests.Root(session: session).World.ActorContact(
                survivor: Phase06MeleeTests.Survivor(session: session));
        MoveStash(session: session, contact: new RunWorld.Point(x: contact.X + 5000, y: contact.Y));
    }

    /// <summary>Stores a new item in a cell of the owner's equipped container.</summary>
    internal static RunInventory.Item Carry(FoundationSession session, string definitionId, int quantity,
            string owner = Phase06MeleeTests.Owner, string slot = "torso-clothing", int x = 0, int y = 0)
    {
        RunInventory.Item container = session.Inventory.Equipped(survivorId: owner, slot: slot).ShouldNotBeNull();
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        var item = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: rule.MaximumCondition, location: RunItemTransfer.Container(
                        definition: rule, containerId: container.Id, x: x, y: y), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item;
    }

    /// <summary>Submits one camp sale with the given terms through the real camp command.</summary>
    internal static (RunCamp.Status, bool) Sell(FoundationSession session, long sequence, string food,
            decimal quantity, int unitPrice, RunItemActions.Controller? controller = null)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Food = food,
            Quantity = quantity,
            UnitPrice = unitPrice,
        });
        return RunCampActions.Submit(session: session, controller: controller ?? Phase06MeleeTests.Control(),
                sequence: sequence, kind: "camp-sell", request: request);
    }

    /// <summary>Reads the money held directly in stash cells.</summary>
    internal static int StashMoney(FoundationSession session)
    {
        return RunStash.StashQuantity(inventory: session.Inventory,
                definitionId: session.Definitions.Camp.Jobs.MoneyItemId);
    }

    /// <summary>Reads the committed camp events.</summary>
    internal static ImmutableArray<RunCamp.Event> Events(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session).Camp.Events;
    }

    /// <summary>Reads one food's direct stash stock.</summary>
    internal static int Stock(FoundationSession session, string food)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: food);
    }

    /// <summary>Lists the items of one definition held directly in stash cells.</summary>
    internal static RunInventory.Item[] DirectStash(FoundationSession session, string definitionId)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is RunInventory.StashCell
                && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: definitionId))];
    }

    /// <summary>Lists every item outside stash cells in ID order.</summary>
    internal static RunInventory.Item[] NonStash(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is not RunInventory.StashCell)
                .OrderBy(keySelector: item => item.Id)];
    }

    private static (RunCamp.Status, bool) SellRaw(FoundationSession session, long sequence, string json)
    {
        using var request = JsonDocument.Parse(json: json);
        return RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: sequence,
                kind: "camp-sell", request: request.RootElement);
    }

    private static RunInventory.Item[] OtherStash(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is RunInventory.StashCell
                && item.DefinitionId is not "IT-08" and not "IT-01").OrderBy(keySelector: item => item.Id)];
    }

    private static (string? target, int? price, RunCamp.Status status)[] SaleRows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: Phase07CampSeamTests.Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session)).Where(predicate: row => row.Kind is "camp-sell")
                .Select(selector: row => (row.TargetId, row.Price, row.Status))];
    }

    private static FoundationSession LastStack()
    {
        FoundationSession session = Start();
        Sell(session: session, sequence: 1, food: "IT-08", quantity: 10, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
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
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        session.CanReach(bindingId: "guest", kind: RunWorld.Access.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        var stash = new RunExternalAccess.Target(kind: RunWorld.Access.Stash, id: RunWorld.StashId);
        session.ItemActions.Submit(controller: guest, sequence: 1, request: new RunItemActions.Select(target: stash))
                .Status.ShouldBe(expected: RunItemActions.Status.Ready);
        RunInventory.ItemPath source = session.Inventory.PathTo(itemId: DirectStash(session: session,
                definitionId: "IT-08").Single().Id).ShouldNotBeNull();
        long revision = session.Snapshot.Revision;
        Task<(RunCamp.Status, bool)> sale = Task.Run(function: () => Sell(session: session, sequence: 2,
                food: "IT-08", quantity: 10, unitPrice: 1));
        Task<RunItemActions.Outcome> withdrawal = Task.Run(function: () => session.ItemActions.Submit(
                controller: guest, sequence: 2, request: new RunItemActions.QuickTransfer(expected: source, token: 1,
                        direction: RunItemActions.QuickDirection.Withdraw)));
        (RunCamp.Status status, _) = await sale;
        RunItemActions.Outcome transfer = await withdrawal;
        bool sold = status == RunCamp.Status.Accepted;
        bool withdrew = transfer.Status == RunItemActions.Status.Applied;
        sold.ShouldNotBe(expected: withdrew);
        if (sold)
        {
            transfer.Status.ShouldBe(expected: RunItemActions.Status.StaleItem);
        }
        else
        {
            status.ShouldBe(expected: RunCamp.Status.StaleQuote);
        }

        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        (AllBerries(session: session) + (sold ? 10 : 0)).ShouldBe(expected: 10);
        StashMoney(session: session).ShouldBe(expected: sold ? 220 : 210);
    }

    private static void MoveStash(FoundationSession session, RunWorld.Point contact)
    {
        RunWorld world = Phase07CampSeamTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: [.. world.Anchors.Select(selector: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                        ? new RunWorld.Anchor(id: anchor.Id, contact: contact, kind: anchor.Kind) : anchor)]))
                .ShouldBeTrue();
    }

    private static int FillStashWithMoney(FoundationSession session)
    {
        int pages = session.Inventory.StashPageCount;
        session.TryEditInventory(edit: (inventory, definitions, _) =>
        {
            RunInventory current = inventory;
            while (true)
            {
                RunInventory next = RunStash.AddStartingStack(inventory: current,
                        definition: definitions.Items["IT-01"], quantity: 100);
                if (next.StashPageCount > pages)
                {
                    return current;
                }

                current = next;
            }
        }).ShouldBeTrue();
        session.Inventory.StashPageCount.ShouldBe(expected: pages);
        return pages;
    }

    private static RunInventory.StashCell FirstFreeCell(FoundationSession session, string definitionId)
    {
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        RunInventory.GridCell[] occupied = [.. session.Inventory.Items.Select(selector: item => item.Location)
                .OfType<RunInventory.StashCell>()];
        for (int page = 0; page < session.Inventory.StashPageCount; page++)
        {
            for (int y = 0; y < session.Inventory.StashGrid.Height; y++)
            {
                for (int x = 0; x < session.Inventory.StashGrid.Width; x++)
                {
                    RunInventory.StashCell cell = RunItemTransfer.Stash(definition: rule, page: page, x: x, y: y);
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
