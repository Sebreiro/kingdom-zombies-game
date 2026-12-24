using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves carried-money payment: lease payer only, exact change in place and one charge per command.</summary>
[Trait("Tier", "1")]
public sealed class CampPaymentTests
{
    /// <summary>A price equal to the carried money pays once; one above it changes nothing.</summary>
    [Fact]
    public void Phase07_E012_ExactCarriedMoneyPaysThePrice()
    {
        FoundationSession session = CampSaleTests.Start();
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 12);
        long revision = session.Snapshot.Revision;
        Pay(session: session, sequence: 1, price: 12).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Carried(session: session).ShouldBe(expected: 0);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        CampEvent payment = CampSaleTests.Events(session: session).Single();
        (payment.Kind, payment.Subject).ShouldBe(expected: (CampEventKind.Payment, SurvivorsMeleeTests.Owner));
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 11);
        RunPublication before = CampSeamTests.Root(session: session);
        Pay(session: session, sequence: 2, price: 12).ShouldBe(expected: (CampActionStatus.InsufficientMoney, false));
        CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
        Carried(session: session).ShouldBe(expected: 11);
    }

    /// <summary>Only the payer's carried money pays; stash, NPC, corpse and other-player money never does.</summary>
    [Fact]
    public void Phase07_E013_OnlyThePayersCarriedMoneyCounts()
    {
        FoundationSession session = CampSaleTests.Start();
        _ = SurvivorsDeathTests.Join(session: session);
        string guestSurvivor = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        session.Population.Leases.Where(predicate: lease => StringComparer.Ordinal.Equals(x: lease.SurvivorId,
                y: "survivor-03")).ShouldBeEmpty();
        InventoryItem corpseMoney = CorpseMoney(session: session, quantity: 30);
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 7);
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 4, slot: "legs");
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 50, owner: "survivor-03");
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 40, owner: guestSurvivor);
        InventoryItem[] holdings = Holdings(session: session, guestSurvivor: guestSurvivor,
                corpseMoney: corpseMoney.Id);
        holdings.Sum(selector: item => item.Quantity).ShouldBe(expected: 2120);
        Pay(session: session, sequence: 1, price: 12).ShouldBe(expected: (CampActionStatus.InsufficientMoney, false));
        Holdings(session: session, guestSurvivor: guestSurvivor, corpseMoney: corpseMoney.Id)
                .ShouldBe(expected: holdings);
        Carried(session: session).ShouldBe(expected: 11);
        Pay(session: session, sequence: 2, price: 11).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Carried(session: session).ShouldBe(expected: 0);
        Holdings(session: session, guestSurvivor: guestSurvivor, corpseMoney: corpseMoney.Id)
                .ShouldBe(expected: holdings);
    }

    /// <summary>A payer without carried money or with a negative price is never charged.</summary>
    [Fact]
    public void Phase07_E014_NoCarriedMoneyChargesNothing()
    {
        FoundationSession session = CampSaleTests.Start();
        RunInventory inventory = session.Inventory;
        ImmutableArray<CampEvent> events = CampSaleTests.Events(session: session);
        long revision = session.Snapshot.Revision;
        Carried(session: session).ShouldBe(expected: 0);
        Pay(session: session, sequence: 1, price: 1).ShouldBe(expected: (CampActionStatus.InsufficientMoney, false));
        Pay(session: session, sequence: 2, price: -5).ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        session.Inventory.ShouldBeSameAs(expected: inventory);
        CampSaleTests.Events(session: session).ShouldBe(expected: events);
        session.Snapshot.Revision.ShouldBe(expected: revision);
    }

    /// <summary>A price of 0, the price of unemployment, is accepted: it takes no money and adds no event.</summary>
    [Fact]
    public void Payment_PriceZero_IsAcceptedAndTakesNothing()
    {
        FoundationSession session = CampSaleTests.Start();
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 12);
        ImmutableArray<CampEvent> events = CampSaleTests.Events(session: session);
        Pay(session: session, sequence: 1, price: 0).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Carried(session: session).ShouldBe(expected: 12);
        CampSaleTests.Events(session: session).ShouldBe(expected: events);
    }

    /// <summary>Payment draws stacks in ID order whatever the enumeration order and leaves change in place.</summary>
    [Fact]
    public void Phase07_E015_StacksSpendInIdOrderWithChangeInPlace()
    {
        FoundationSession session = CampSaleTests.Start();
        InventoryItem[] stacks = ThreeStacks(session: session);
        SurvivorsInventoryTests.Reverse(session: session);
        long next = session.Inventory.NextItemId;
        Pay(session: session, sequence: 1, price: 150).ShouldBe(expected: (CampActionStatus.Accepted, false));
        session.Inventory.Find(itemId: stacks[0].Id).ShouldBeNull();
        session.Inventory.Find(itemId: stacks[1].Id).ShouldBe(expected: stacks[1] with { Quantity = 50 });
        session.Inventory.Find(itemId: stacks[2].Id).ShouldBe(expected: stacks[2]);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        Carried(session: session).ShouldBe(expected: 87);
    }

    /// <summary>Charges are exact integers and the payment rule always equals the HUD Money value.</summary>
    [Fact]
    public void Phase07_E016_ChargesAreExactIntegers()
    {
        FoundationSession session = CampSaleTests.Start();
        InventoryItem[] stacks = ThreeStacks(session: session);
        (Carried(session: session), HudMoney(session: session)).ShouldBe(expected: (237L, 237L));
        foreach (int price in new[] { 1, 37, 100, 101, 236, 237 })
        {
            RunInventory spent = RunCampPayment.Spend(inventory: session.Inventory,
                    definitions: session.Definitions, survivorId: SurvivorsMeleeTests.Owner, price: price)
                    .ShouldNotBeNull();
            InventoryItem[] left = [.. spent.CarriedBy(survivorId: SurvivorsMeleeTests.Owner)
                    .Where(predicate: item => item.DefinitionId is "IT-01")];
            left.Where(predicate: item => item.Quantity <= 0).ShouldBeEmpty();
            left.Sum(selector: item => (long)item.Quantity).ShouldBe(expected: 237 - price);
        }

        RunCampPayment.Spend(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: SurvivorsMeleeTests.Owner, price: 238).ShouldBeNull();
        Pay(session: session, sequence: 1, price: 101).ShouldBe(expected: (CampActionStatus.Accepted, false));
        (Carried(session: session), HudMoney(session: session)).ShouldBe(expected: (136L, 136L));
        Pay(session: session, sequence: 2, price: 136).ShouldBe(expected: (CampActionStatus.Accepted, false));
        (Carried(session: session), HudMoney(session: session)).ShouldBe(expected: (0L, 0L));
        stacks.Where(predicate: item => session.Inventory.Find(itemId: item.Id) is not null).ShouldBeEmpty();
        FoundationSession whole = CampSaleTests.Start();
        stacks = ThreeStacks(session: whole);
        Pay(session: whole, sequence: 1, price: 237).ShouldBe(expected: (CampActionStatus.Accepted, false));
        stacks.Where(predicate: item => whole.Inventory.Find(itemId: item.Id) is not null).ShouldBeEmpty();
        (Carried(session: whole), HudMoney(session: whole)).ShouldBe(expected: (0L, 0L));
    }

    /// <summary>A repeated paid command replays its receipt without running the handler or charging again.</summary>
    [Fact]
    public void Phase07_E017_RepeatedPaymentChargesOnce()
    {
        FoundationSession session = CampSaleTests.Start();
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 30);
        int calls = 0;
        Func<RunPublication, RunSurvivor, PreparedCampAction> prepare = (current, actor) =>
        {
            calls++;
            return PaymentOnly(current: current, actor: actor, price: 12);
        };
        ItemActionController control = SurvivorsMeleeTests.Control();
        session.ApplyCampAction(controller: control, sequence: 1, kind: "camp-build", prepare: prepare)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        session.ApplyCampAction(controller: control, sequence: 1, kind: "camp-build", prepare: prepare)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        session.ApplyCampAction(controller: control, sequence: 1, kind: "camp-upgrade", prepare: prepare)
                .ShouldBe(expected: (CampActionStatus.StaleRequest, false));
        (calls, Carried(session: session)).ShouldBe(expected: (1, 18L));
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        session.ApplyCampAction(controller: control, sequence: 1, kind: "camp-build", prepare: prepare)
                .ShouldBe(expected: (CampActionStatus.Accepted, true));
        (calls, Carried(session: session)).ShouldBe(expected: (1, 18L));
        CampSaleTests.Events(session: session).Count(predicate: item => item.Kind == CampEventKind.Payment)
                .ShouldBe(expected: 1);
    }

    /// <summary>Concurrent payers spend only their own money, and a payment racing a deposit commits once.</summary>
    [Fact]
    public async Task Phase07_E018_ConcurrentPayersSpendOnlyTheirOwnMoney()
    {
        FoundationSession session = CampSaleTests.Start();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string guestSurvivor = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 30);
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 20, owner: guestSurvivor);
        long revision = session.Snapshot.Revision;
        Task<(CampActionStatus, bool)> host = Task.Run(function: () => Pay(session: session, sequence: 1, price: 12));
        Task<(CampActionStatus, bool)> other = Task.Run(function: () => Pay(session: session, sequence: 1, price: 12,
                controller: guest));
        (CampActionStatus, bool)[] results = await Task.WhenAll(tasks: [host, other]);
        results.ShouldBe(expected: [(CampActionStatus.Accepted, false), (CampActionStatus.Accepted, false)]);
        (Carried(session: session), Carried(session: session, survivorId: guestSurvivor))
                .ShouldBe(expected: (18L, 8L));
        session.Snapshot.Revision.ShouldBe(expected: revision + 2);
        CampSaleTests.Events(session: session).Where(predicate: item => item.Kind == CampEventKind.Payment)
                .Select(selector: item => item.Subject).ShouldBe(expected: [SurvivorsMeleeTests.Owner, guestSurvivor],
                        ignoreOrder: true);
        await PaymentRacesDeposit();
    }

    /// <summary>Money spread over a backpack, the shirt and the trousers sums to the HUD Money value.</summary>
    [Fact]
    public void CarriedMoney_SpreadAcrossContainers_MatchesHudMoney()
    {
        FoundationSession session = CampSaleTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 5, slot: "backpack");
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 7);
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 9, slot: "legs");
        (Carried(session: session), HudMoney(session: session)).ShouldBe(expected: (21L, 21L));
    }

    /// <summary>A rejected or candidate-less preparation is returned unchanged and charges nothing.</summary>
    [Fact]
    public void Charge_RejectedPreparation_ChargesNothing()
    {
        FoundationSession session = CampSaleTests.Start();
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 20);
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor owner = SurvivorsMeleeTests.Survivor(session: session);
        PreparedCampAction[] preparations =
        [
            new(status: CampActionStatus.NotEligible, candidate: null),
            new(status: CampActionStatus.NotEligible, candidate: new CampCandidate(camp: root.Camp)),
            new(status: CampActionStatus.Accepted, candidate: null),
        ];
        foreach (PreparedCampAction prepared in preparations)
        {
            RunCampPayment.Charge(current: root, payer: owner, price: 5, prepared: prepared)
                    .ShouldBeSameAs(expected: prepared);
        }

        session.ApplyCampAction(controller: SurvivorsMeleeTests.Control(), sequence: 1, kind: "camp-build",
                prepare: (current, actor) => RunCampPayment.Charge(current: current, payer: actor, price: 5,
                        prepared: preparations[1])).ShouldBe(expected: (CampActionStatus.NotEligible, false));
        CampSeamTests.Root(session: session).ShouldBeSameAs(expected: root);
        Carried(session: session).ShouldBe(expected: 20);
    }

    /// <summary>Commits a payment-only effect through the real receipt-fenced camp command.</summary>
    internal static (CampActionStatus, bool) Pay(FoundationSession session, long sequence, int price,
            string kind = "camp-build", ItemActionController? controller = null)
    {
        return session.ApplyCampAction(controller: controller ?? SurvivorsMeleeTests.Control(), sequence: sequence,
                kind: kind, prepare: (current, actor) => PaymentOnly(current: current, actor: actor, price: price));
    }

    /// <summary>Reads the payment rule's carried money for one survivor.</summary>
    internal static long Carried(FoundationSession session, string survivorId = SurvivorsMeleeTests.Owner)
    {
        return RunCampPayment.CarriedMoney(inventory: session.Inventory, definitions: session.Definitions,
                survivorId: survivorId);
    }

    /// <summary>Reads the local survivor's Money from the delivered HUD status scope.</summary>
    internal static long HudMoney(FoundationSession session)
    {
        (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)> views) = session.ReadRunViews(identity:
                        (session.Snapshot.SessionId, "local", "host"))
                        ?? throw new InvalidOperationException(message: "CURRENT_RUN_VIEW");
        (_, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) = views.Single(
                predicate: row => StringComparer.Ordinal.Equals(x: row.scope, y: "status"));
        var view = new FoundationRunView(revision: revision, epoch: generation, token: token, header: header,
                rows: rows);
        return FoundationHudState.Read(view: view, survivor: SurvivorsMeleeTests.Owner, generation: 1)
                .ShouldNotBeNull().Money;
    }

    private static PreparedCampAction PaymentOnly(RunPublication current,
            RunSurvivor actor, int price)
    {
        return RunCampPayment.Charge(current: current, payer: actor, price: price, prepared: new PreparedCampAction(
                status: CampActionStatus.Accepted, candidate: new CampCandidate(camp: current.Camp)));
    }

    private static async Task PaymentRacesDeposit()
    {
        FoundationSession session = CampSaleTests.Start();
        InventoryItem money = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 12);
        ItemActionController control = SurvivorsMeleeTests.Control();
        var stash = new ExternalAccessTarget(kind: WorldAccess.Stash, id: RunWorld.StashId);
        session.ItemActions.Submit(controller: control, sequence: 1, request: new SelectTargetRequest(target: stash))
                .Status.ShouldBe(expected: ItemActionStatus.Ready);
        ItemPath source = session.Inventory.PathTo(itemId: money.Id).ShouldNotBeNull();
        long revision = session.Snapshot.Revision;
        Task<(CampActionStatus, bool)> payment = Task.Run(function: () => Pay(session: session, sequence: 1,
                price: 12));
        Task<ItemActionOutcome> deposit = Task.Run(function: () => session.ItemActions.Submit(
                controller: control, sequence: 2, request: new QuickTransferRequest(expected: source,
                        token: 1, direction: QuickTransferDirection.Deposit)));
        (CampActionStatus status, _) = await payment;
        ItemActionOutcome transfer = await deposit;
        bool paid = status == CampActionStatus.Accepted;
        bool deposited = transfer.Status == ItemActionStatus.Applied;
        paid.ShouldNotBe(expected: deposited);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        (Carried(session: session) + CampSaleTests.StashMoney(session: session))
                .ShouldBe(expected: paid ? 2000 : 2012);
    }

    private static InventoryItem[] ThreeStacks(FoundationSession session)
    {
        return
        [
            CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 100),
            CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 100, x: 1),
            CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 37, slot: "legs"),
        ];
    }

    private static InventoryItem CorpseMoney(FoundationSession session, int quantity)
    {
        SurvivorsMeleeTests.Enemy(session: session, id: "victim", x: -7500, health: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: "victim");
        InventoryItem money = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: quantity,
                owner: "victim", slot: "backpack");
        DamageHit hit = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.Single();
        (hit.TargetId, hit.Lethal).ShouldBe(expected: ("victim", true));
        session.Inventory.PathTo(itemId: money.Id).ShouldNotBeNull().Root
                .ShouldBeOfType<CorpseEquipment>();
        return money;
    }

    private static InventoryItem[] Holdings(FoundationSession session, string guestSurvivor, long corpseMoney)
    {
        return
        [
            .. CampSaleTests.DirectStash(session: session, definitionId: "IT-01").OrderBy(keySelector: item =>
                    item.Id),
            .. session.Inventory.CarriedBy(survivorId: "survivor-03").Where(predicate: item =>
                    item.DefinitionId is "IT-01"),
            .. session.Inventory.CarriedBy(survivorId: guestSurvivor).Where(predicate: item =>
                    item.DefinitionId is "IT-01"),
            session.Inventory.Find(itemId: corpseMoney).ShouldNotBeNull(),
        ];
    }
}
