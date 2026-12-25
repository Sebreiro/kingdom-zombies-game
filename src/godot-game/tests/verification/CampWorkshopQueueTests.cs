using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the queue of the workshop: a click adds a product, and a click on the queue takes it back (specification
/// 17.9, Workshop). The host decides both.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorkshopQueueTests
{
    /// <summary>
    /// A click puts the product at the end of the queue. It costs no money, no wood and no item, and the workshop
    /// needs no master for it.
    /// </summary>
    [Fact]
    public void Click_JoinsTheEndAndCostsNothing()
    {
        FoundationSession session = AtWorkshop();
        RunInventory before = session.Inventory;
        foreach ((string product, int index) in ((string[])[Club, Axe, Club]).Select(selector: (id, index) => (id,
                index)))
        {
            Craft(session: session, sequence: index + 1, product: product).ShouldBe(
                    expected: (CampActionStatus.Accepted, false));
        }

        Bench(session: session).Queue.ShouldBe(expected: [Club, Axe, Club]);
        CampEquipmentTests.Totals(inventory: session.Inventory).ShouldBe(expected: CampEquipmentTests.Totals(
                inventory: before), ignoreOrder: true);
    }

    /// <summary>
    /// The queue holds eight. The ninth click is refused, and after a click on the queue there is a place again.
    /// </summary>
    [Fact]
    public void NinthClick_IsRefusedUntilAPlaceIsFree()
    {
        FoundationSession session = AtWorkshop();
        for (int index = 1; index <= 8; index++)
        {
            Craft(session: session, sequence: index, product: Arrows).status.ShouldBe(
                    expected: CampActionStatus.Accepted);
        }

        Craft(session: session, sequence: 9, product: Axe).status.ShouldBe(expected: CampActionStatus.QueueFull);
        Bench(session: session).Queue.Length.ShouldBe(expected: 8);
        Rows(session: session).ShouldBe(expected: Enumerable.Repeat(element: CampActionStatus.QueueFull, count: 5));
        TakeBack(session: session, sequence: 10, position: 7, product: Arrows).ShouldBe(
                expected: CampActionStatus.Accepted);
        Craft(session: session, sequence: 11, product: Axe).status.ShouldBe(expected: CampActionStatus.Accepted);
        Bench(session: session).Queue[^1].ShouldBe(expected: Axe);
    }

    /// <summary>
    /// The host refuses a click for another building, for a thing without a recipe, and one that is not complete or
    /// says too much. The queue does not change. The sign @ stands for the id of the workshop.
    /// </summary>
    [Theory]
    [InlineData("{\"Site\":\"main\",\"Product\":\"IT-26\"}", false)]
    [InlineData("{\"Site\":\"right.sawmill.1\",\"Product\":\"IT-26\"}", false)]
    [InlineData("{\"Site\":\"@\",\"Product\":\"IT-20\"}", false)]
    [InlineData("{\"Site\":\"@\"}", true)]
    [InlineData("{\"Site\":\"@\",\"Product\":\"\"}", true)]
    [InlineData("{\"Site\":\"@\",\"Product\":\"IT-26\",\"Quantity\":9}", true)]
    public void Click_WithWrongTerms_IsRefused(string request, bool malformed)
    {
        FoundationSession session = AtWorkshop();
        Send(session: session, sequence: 1, kind: "camp-craft",
                request: request.Replace(oldValue: "@", newValue: Workshop, comparisonType: StringComparison.Ordinal))
                .ShouldBe(expected: (malformed ? CampActionStatus.InvalidAction : CampActionStatus.NotEligible, false));
        Bench(session: session).Empty.ShouldBeTrue();
    }

    /// <summary>
    /// A player must stand at the workshop, for a click on a product and for one on the queue. The spot 3 u beside it
    /// is near enough, and one step further is not.
    /// </summary>
    [Fact]
    public void Click_FromAfar_IsRefused()
    {
        FoundationSession session = AtWorkshop();
        CampReservesTests.Place(session: session, survivorId: Owner, x: 3600);
        Craft(session: session, sequence: 1, product: Axe).status.ShouldBe(expected: CampActionStatus.Accepted);
        CampReservesTests.Place(session: session, survivorId: Owner, x: 3599);
        Craft(session: session, sequence: 2, product: Axe).status.ShouldBe(expected: CampActionStatus.OutOfReach);
        TakeBack(session: session, sequence: 3, position: 0, product: Axe).ShouldBe(
                expected: CampActionStatus.OutOfReach);
        Bench(session: session).Queue.ShouldBe(expected: [Axe]);
        (Rows(session: session).Length, CampRepairTests.Rows(session: session, kind: "camp-uncraft").Length)
                .ShouldBe(expected: (0, 0));
    }

    /// <summary>A destroyed workshop and one that is not built yet take no click.</summary>
    [Fact]
    public void Click_WithoutAStandingWorkshop_IsRefused()
    {
        FoundationSession session = Yard();
        CampReservesTests.Place(session: session, survivorId: Owner, x: 6000);
        CampRepairTests.Seat(session: session, id: Workshop, tier: 0, last: 0, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Construction, tier: 1, paid: 80, total: 50, done: 25), body: CampRepairTests.Body(
                        id: Workshop, x: 6600, completed: false, living: true, health: 150, maximum: 300));
        Craft(session: session, sequence: 1, product: Axe).status.ShouldBe(expected: CampActionStatus.NotEligible);
        CampRepairTests.Destroyed(session: session, id: Workshop, lastTier: 1);
        Craft(session: session, sequence: 2, product: Axe).status.ShouldBe(expected: CampActionStatus.Destroyed);
        TakeBack(session: session, sequence: 3, position: 0, product: Axe).ShouldBe(
                expected: CampActionStatus.Destroyed);
        Rows(session: session).ShouldBeEmpty();
    }

    /// <summary>The same click that arrives twice puts one product into the queue.</summary>
    [Fact]
    public void Click_ThatArrivesTwice_CountsOnce()
    {
        FoundationSession session = AtWorkshop();
        Craft(session: session, sequence: 1, product: Axe).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Craft(session: session, sequence: 1, product: Axe).ShouldBe(expected: (CampActionStatus.Accepted, true));
        Bench(session: session).Queue.ShouldBe(expected: [Axe]);
    }

    /// <summary>
    /// Two players share one queue. A click on a product that another player took back a moment ago takes nothing
    /// else away.
    /// </summary>
    [Fact]
    public void TwoPlayers_ShareOneQueueAndTakeNothingElseBack()
    {
        FoundationSession session = AtWorkshop();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: 7000);
        Craft(session: session, sequence: 1, product: Axe).status.ShouldBe(expected: CampActionStatus.Accepted);
        Craft(session: session, sequence: 1, product: Hammer, controller: guest).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Bench(session: session).Queue.ShouldBe(expected: [Axe, Hammer]);
        TakeBack(session: session, sequence: 2, position: 0, product: Axe, controller: guest).ShouldBe(
                expected: CampActionStatus.Accepted);
        TakeBack(session: session, sequence: 2, position: 0, product: Axe).ShouldBe(
                expected: CampActionStatus.NotEligible);
        Bench(session: session).Queue.ShouldBe(expected: [Hammer]);
    }

    /// <summary>
    /// One place is free, and two players click on a product at the same time. One product joins, and the other click
    /// is told that the queue is full.
    /// </summary>
    [Fact]
    public async Task TwoPlayers_ClickForTheLastPlace_OneGetsIt()
    {
        FoundationSession session = AtWorkshop();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: 7000);
        string[] seven = [.. Enumerable.Repeat(element: Arrows, count: 7)];
        Put(session: session, wood: 0, queue: seven);
        Task<(CampActionStatus status, bool replayed)> host = Task.Run(function: () => Craft(session: session,
                sequence: 1, product: Axe));
        Task<(CampActionStatus status, bool replayed)> other = Task.Run(function: () => Craft(session: session,
                sequence: 1, product: Hammer, controller: guest));
        (await Task.WhenAll(tasks: [host, other])).ShouldBe(expected: [(CampActionStatus.Accepted, false),
            (CampActionStatus.QueueFull, false)], ignoreOrder: true);
        Bench(session: session).Queue.ShouldBe(expected: [.. seven, (await host).status == CampActionStatus.Accepted
                ? Axe : Hammer]);
    }

    /// <summary>
    /// Two axes stand side by side, and two players click on the first one at the same time. One axe leaves the
    /// queue, not two. A click on the second axe that was sent before the first one left is refused too, because the
    /// axe has another place now. A new look at the queue makes the click good again.
    /// </summary>
    [Fact]
    public void TwoPlayers_ClickOnOneOfTwoAxes_TakesOneBack()
    {
        FoundationSession session = AtWorkshop();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: 7000);
        Put(session: session, wood: 0, queue: [Axe, Axe, Bow]);
        int seen = Works(session: session).QueueMoves;
        TakeBack(session: session, sequence: 1, position: 0, product: Axe, moves: seen).ShouldBe(
                expected: CampActionStatus.Accepted);
        TakeBack(session: session, sequence: 1, position: 0, product: Axe, controller: guest, moves: seen).ShouldBe(
                expected: CampActionStatus.NotEligible);
        Bench(session: session).Queue.ShouldBe(expected: [Axe, Bow]);
        TakeBack(session: session, sequence: 2, position: 0, product: Axe, controller: guest).ShouldBe(
                expected: CampActionStatus.Accepted);
        Bench(session: session).Queue.ShouldBe(expected: [Bow]);
    }

    /// <summary>
    /// A product that joins the end moves nothing, so a click that was sent before it is still good. A product that is
    /// finished moves the others, and a click that was sent before that is refused.
    /// </summary>
    [Fact]
    public void TakeBack_QueueGrowsOrAProductIsFinished_CountsOnlyWhatLeft()
    {
        FoundationSession session = Crafting();
        CampReservesTests.Place(session: session, survivorId: Owner, x: 6000);
        Put(session: session, wood: 9, queue: [Axe, Axe, Axe], work: 59_500);
        int seen = Works(session: session).QueueMoves;
        Craft(session: session, sequence: 1, product: Axe).status.ShouldBe(expected: CampActionStatus.Accepted);
        TakeBack(session: session, sequence: 2, position: 1, product: Axe, moves: seen).ShouldBe(
                expected: CampActionStatus.Accepted);
        Bench(session: session).Queue.ShouldBe(expected: [Axe, Axe, Axe]);
        seen = Works(session: session).QueueMoves;
        CampHuntTests.Stepped(session: session);
        Finished(session: session).ShouldBe(expected: [(Axe, 1)]);
        TakeBack(session: session, sequence: 3, position: 1, product: Axe, moves: seen).ShouldBe(
                expected: CampActionStatus.NotEligible);
        Bench(session: session).Queue.ShouldBe(expected: [Axe, Axe]);
    }

    /// <summary>
    /// A place that the queue does not have is refused. A place and a counter below zero are no request at all.
    /// </summary>
    [Fact]
    public void TakeBack_PlaceWithoutAProduct_IsRefused()
    {
        FoundationSession session = AtWorkshop();
        Put(session: session, wood: 0, queue: [Axe]);
        TakeBack(session: session, sequence: 1, position: 1, product: Axe).ShouldBe(
                expected: CampActionStatus.NotEligible);
        TakeBack(session: session, sequence: 2, position: -1, product: Axe).ShouldBe(
                expected: CampActionStatus.InvalidAction);
        TakeBack(session: session, sequence: 3, position: 0, product: Axe, moves: -1).ShouldBe(
                expected: CampActionStatus.InvalidAction);
        Bench(session: session).Queue.ShouldBe(expected: [Axe]);
    }

    /// <summary>
    /// Taking back the first product loses the work that was done for it. The wood stays, because a product uses its
    /// wood only when it is finished.
    /// </summary>
    [Fact]
    public void TakeBack_FirstProduct_LosesTheWorkAndNoWood()
    {
        FoundationSession session = AtWorkshop();
        Put(session: session, wood: 6, queue: [Axe, Hammer], work: 45_000);
        TakeBack(session: session, sequence: 1, position: 0, product: Axe).ShouldBe(
                expected: CampActionStatus.Accepted);
        WorksShouldBe(session: session, queue: [Hammer], wood: 6, work: 0);
    }

    /// <summary>Taking back a later product keeps the work on the first one.</summary>
    [Fact]
    public void TakeBack_LaterProduct_KeepsTheWork()
    {
        FoundationSession session = AtWorkshop();
        Put(session: session, wood: 6, queue: [Axe, Hammer, Club], work: 45_000);
        TakeBack(session: session, sequence: 1, position: 1, product: Hammer).ShouldBe(
                expected: CampActionStatus.Accepted);
        WorksShouldBe(session: session, queue: [Axe, Club], wood: 6, work: 45_000);
    }

    /// <summary>The camp with a workshop, and the player beside it. The workshop has no master.</summary>
    private static FoundationSession AtWorkshop()
    {
        FoundationSession session = Yard();
        CampCrew.Building(session: session, kind: SiteKind.Workshop).ShouldBe(expected: Workshop);
        CampReservesTests.Place(session: session, survivorId: Owner, x: 6000);
        return session;
    }

    /// <summary>
    /// Clicks on a product of the queue. Without a number in <paramref name="moves"/> the player saw the queue of now.
    /// </summary>
    private static CampActionStatus TakeBack(FoundationSession session, long sequence, int position, string product,
            ItemActionController? controller = null, int? moves = null)
    {
        return Send(session: session, sequence: sequence, kind: "camp-uncraft", request: JsonSerializer.Serialize(
                value: new
                {
                    Site = Workshop,
                    Position = position,
                    Product = product,
                    Moves = moves ?? Works(session: session).QueueMoves,
                }), controller: controller).status;
    }

    /// <summary>Lists what the player can expect from a click on each of the products.</summary>
    private static CampActionStatus[] Rows(FoundationSession session)
    {
        return [.. CampRepairTests.Rows(session: session, kind: "camp-craft").Select(selector: row => row.Status)];
    }

    private static void WorksShouldBe(FoundationSession session, string[] queue, int wood, decimal work)
    {
        Bench(session: session).Queue.ShouldBe(expected: queue);
        (Bench(session: session).Wood, Bench(session: session).Work).ShouldBe(expected: (wood, work));
    }
}
