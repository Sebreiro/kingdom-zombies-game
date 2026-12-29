using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the bench in the panel of the workshop (specification 17.9): the one line of what happens now, the queue,
/// the products with their wood and damage, the shelf, and the answer to a press. A full queue and the damage of the
/// packaged weapons are in <see cref="CampSiteSampleTests.BuildingSample_Bench_ShowsAFullQueueAndDamage"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBenchPanelTests
{
    /// <summary>
    /// With something to make, the bench names one cause, the first of a fixed order. The first row has all of them,
    /// and each next row lacks the one that was named.
    /// </summary>
    [Theory]
    [InlineData(0, 1, true, true, true, "Room", 8, 0, 0, "camp.workshop.no-master")]
    [InlineData(1, 1, true, true, true, "Room", 8, 0, 0, "camp.site.controlled")]
    [InlineData(1, null, true, true, true, "Room", 8, 0, 0, "camp.workshop.alarm")]
    [InlineData(1, null, false, true, true, "Room", 8, 0, 0, "camp.workshop.night")]
    [InlineData(1, null, false, false, true, "Room", 8, 0, 0, "camp.workshop.working")]
    [InlineData(1, null, false, false, false, "Room", 8, 0, 0, "camp.workshop.no-room")]
    [InlineData(1, null, false, false, false, "Danger", 8, 0, 0, "camp.wait.danger")]
    [InlineData(1, null, false, false, false, "Route", 8, 0, 0, "camp.wait.route")]
    [InlineData(1, null, false, false, false, null, 8, 0, 0, "camp.workshop.store-full")]
    [InlineData(1, null, false, false, false, null, 7, 2, 0, "camp.workshop.no-wood")]
    [InlineData(1, null, false, false, false, null, 7, 2, 1, "camp.workshop.away")]
    [InlineData(1, null, false, false, false, null, 7, 3, 0, "camp.workshop.away")]
    public void State_ManyCauses_NamesTheFirst(int workers, int? slot, bool alarm, bool night, bool working,
            string? waiting, int clubs, int wood, int stash, string line)
    {
        CampWorksRow row = Shop(queue: ["IT-26"]) with
        {
            Workers = workers,
            Working = working,
            Waiting = waiting,
            Wood = wood,
            StashWood = stash,
            Products = [("IT-04", clubs)],
        };
        State(row: row, slot: slot, alarm: alarm, night: night).ShouldBe(expected: Fixture.Line(id: line));
    }

    /// <summary>
    /// The bench waits for wood only while the master stands beside it. One that is away may bring the last wood of
    /// the stash.
    /// </summary>
    [Theory]
    [InlineData(3000, "camp.workshop.no-wood")]
    [InlineData(3001, "camp.workshop.away")]
    public void State_NoWood_NeedsTheMasterAtTheBench(long distance, string line)
    {
        State(row: Shop(queue: ["IT-26"]) with { Wood = 0, StashWood = 0 }, distance: distance).ShouldBe(
                expected: Fixture.Line(id: line));
    }

    /// <summary>
    /// With an empty queue there is nothing to make, whatever the time is. Finished products are told, and also when
    /// the master has no room to carry them.
    /// </summary>
    [Theory]
    [InlineData(0, null, "camp.workshop.empty")]
    [InlineData(0, "Room", "camp.workshop.empty")]
    [InlineData(2, null, "camp.workshop.ready-note")]
    [InlineData(2, "Danger", "camp.workshop.ready-note")]
    [InlineData(2, "Room", "camp.workshop.no-room")]
    public void State_EmptyQueue_SaysWhatIsLeft(int clubs, string? waiting, string line)
    {
        CampWorksRow row = Shop(queue: []) with
        {
            Waiting = waiting,
            Products = clubs is 0 ? [] : [("IT-04", clubs)],
        };
        State(row: row).ShouldBe(expected: Fixture.Line(id: line));
        State(row: row, alarm: true, night: true).ShouldBe(expected: Fixture.Line(id: line));
    }

    /// <summary>
    /// The store counts finished recipes, so ten arrows take one place and one arrow more takes the next. The largest
    /// counts of the wire do not overflow.
    /// </summary>
    [Fact]
    public void State_StoreFull_CountsRecipes()
    {
        string full = Fixture.Line(id: "camp.workshop.store-full");
        string away = Fixture.Line(id: "camp.workshop.away");
        CampWorksRow row = Shop(queue: ["IT-26"]) with { Wood = 3 };
        State(row: row with { Products = [("IT-02", 70)] }).ShouldBe(expected: away);
        State(row: row with { Products = [("IT-02", 71)] }).ShouldBe(expected: full);
        State(row: row with { Products = [("IT-02", 60), ("IT-25", 1)] }).ShouldBe(expected: away);
        State(row: row with { Products = [("IT-02", 70), ("IT-25", 1)] }).ShouldBe(expected: full);
        State(row: row with { Products = [("IT-04", int.MaxValue), ("IT-25", int.MaxValue)] }).ShouldBe(
                expected: full);
    }

    /// <summary>
    /// The queue always has eight places. The first one shows how far it is as soon as its work began, and a press on
    /// a filled one takes back exactly that product.
    /// </summary>
    [Fact]
    public void Queue_HasEightPlaces()
    {
        CampBenchView bench = Bench(row: Shop(queue: ["IT-26", "IT-02"]) with { Working = true, Progress = 40 });
        bench.Queue.ShouldBe(expected: "Queue 2 / 8");
        (bench.Wood, bench.StashWood).ShouldBe(expected: ("Wood 4 / 10", "Wood in the stash 6"));
        bench.Slots.Select(selector: slot => (slot.Product, slot.Short, slot.Caption, slot.Enabled)).ShouldBe(expected:
            [("IT-26", "Axe", "40 %", true), ("IT-02", "Arr", "", true),
                .. Enumerable.Repeat<(string?, string, string, bool)>(element: (null, "", "", false), count: 6)]);
        bench.Slots[1].Detail.ShouldBe(expected: "Take 10 × Arrows out of the queue");
        bench.Slots[2].Detail.ShouldBe(expected: Fixture.Line(id: "camp.workshop.slot.empty"));
        CampWindowTerms terms = bench.Slots[1].Terms.ShouldNotBeNull();
        (terms.Kind, terms.Subject, terms.Price, terms.Request.GetRawText()).ShouldBe(expected: ("camp-uncraft",
                "right.workshop.1|1", 0,
                """{"Site":"right.workshop.1","Position":1,"Product":"IT-02","Moves":3}"""));
        foreach ((bool working, int progress, string caption) in new[] { (true, 0, "0 %"), (false, 40, "40 %"),
            (false, 0, "") })
        {
            Bench(row: Shop(queue: ["IT-26"]) with { Working = working, Progress = progress }).Slots[0].Caption
                    .ShouldBe(expected: caption);
        }

        bench = Bench(row: Shop(queue: [.. Enumerable.Repeat(element: "IT-02", count: 10)]) with { StashWood = null });
        (bench.Queue, bench.Slots.Length, bench.StashWood).ShouldBe(expected: ("Queue 10 / 8 · Full", 8, null));
    }

    /// <summary>
    /// Each product says what one press makes, what wood it takes and the damage of a weapon. A press asks for that
    /// product at this workshop.
    /// </summary>
    [Fact]
    public void Products_SayWhatTheyMakeAndCost()
    {
        CampBenchView bench = Bench(row: Shop(queue: []));
        bench.Products.Select(selector: tile => (tile.Title, tile.Caption, tile.Detail, tile.Enabled, tile.Blocked))
                .ShouldBe(expected:
                [
                    ("Axe", "3 wood", "Make 1 × Axe · 3 wood · Damage 9", true, false),
                    ("Hammer", "2 wood", "Make 1 × Hammer · 2 wood", true, false),
                    ("Bow", "3 wood", "Make 1 × Bow · 3 wood", true, false),
                    ("Arrows", "1 wood", "Make 10 × Arrows · 1 wood", true, false),
                    ("Wooden club", "2 wood", "Make 1 × Wooden club · 2 wood", true, false),
                    ("Wooden shield", "3 wood", "Make 1 × Wooden shield · 3 wood", true, false),
                ]);
        CampWindowTerms terms = bench.Products[0].Terms.ShouldNotBeNull();
        (terms.Kind, terms.Subject, terms.Price, terms.Request.GetRawText()).ShouldBe(expected: ("camp-craft",
                "right.workshop.1|IT-26", 0, """{"Site":"right.workshop.1","Product":"IT-26"}"""));
        bench.Detail.ShouldBe(expected: Fixture.Line(id: "camp.workshop.hint"));
    }

    /// <summary>
    /// A product that cannot be added is off with its reason, and its tooltip keeps what it makes. While an answer is
    /// pending nothing can be pressed, but nothing is refused either.
    /// </summary>
    [Fact]
    public void Products_Refused_SayWhy()
    {
        CampWorksRow row = Shop(queue: ["IT-26"]);
        foreach ((string? status, string reason) in new[]
        {
            ("QueueFull", Fixture.Line(id: "camp.workshop.queue-full")),
            ("NotEligible", Fixture.Line(id: "camp.workshop.blocked.product")),
            ("Destroyed", Fixture.Line(id: "camp.error.unavailable")),
            (null, "Workshop is out of reach. Move closer to reopen."),
        })
        {
            CampBenchView bench = Bench(row: row, status: status);
            CampBenchButton hammer = bench.Products[1];
            (hammer.Enabled, hammer.Blocked, hammer.Detail, hammer.Tooltip, hammer.Terms).ShouldBe(expected: (false,
                    true, reason, "Make 1 × Hammer · 2 wood\n" + reason, null));
            bench.Slots[0].Enabled.ShouldBe(expected: status is not null, customMessage: status);
        }

        CampBenchView pending = Bench(row: row, inFlight: CampPanels.Sent(kind: "camp-role", subject: "a"));
        pending.Products.Concat(second: pending.Slots).ShouldAllBe(elementPredicate: button => !button.Enabled
                && !button.Blocked && button.Terms == null);
        pending.Feedback.ShouldBeNull();
    }

    /// <summary>The shelf has one place for each recipe, in their order, and shows what is finished.</summary>
    [Fact]
    public void Shelf_ShowsTheFinishedProducts()
    {
        CampBenchView bench = Bench(row: Shop(queue: []) with { Products = [("IT-02", 20), ("IT-26", 1)] });
        bench.Shelf.Select(selector: cell => (cell.Name, cell.Product, cell.Caption, cell.Detail)).ShouldBe(expected:
        [
            ("Ready_IT-26", "IT-26", "× 1", "Ready: 1 × Axe"), ("Ready_IT-25", null, "", ""),
            ("Ready_IT-07", null, "", ""), ("Ready_IT-02", "IT-02", "× 20", "Ready: 20 × Arrows"),
            ("Ready_IT-04", null, "", ""), ("Ready_IT-31", null, "", ""),
        ]);
        bench.Shelf.ShouldAllBe(elementPredicate: cell => !cell.Enabled);
    }

    /// <summary>
    /// A press is answered at the bench: at once that it is pending, then for two seconds that it worked, or until the
    /// next press why it did not. A refusal for a full queue goes when a place is free.
    /// </summary>
    [Fact]
    public void Answer_FollowsThePress()
    {
        CampWindowSubmission craft = Press(kind: "camp-craft", place: "IT-02");
        CampWindowSubmission uncraft = Press(kind: "camp-uncraft", place: "0");
        Bench(row: Shop(queue: []), inFlight: craft).Feedback.ShouldBe(expected: "Adding…");
        Bench(row: Shop(queue: []), inFlight: uncraft).Feedback.ShouldBe(expected: "Taking back…");
        Answer(press: craft, status: "Accepted", now: 1_999).ShouldBe(expected: "10 × Arrows added to the queue.");
        Answer(press: craft, status: "Accepted", now: 2_000).ShouldBeNull();
        Answer(press: uncraft, status: "Accepted").ShouldBe(
                expected: "10 × Arrows taken out of the queue. Its wood stays on the bench.");
        Answer(press: craft, status: "QueueFull", queued: 8, now: 9_000).ShouldBe(
                expected: Fixture.Line(id: "camp.workshop.queue-full"));
        Answer(press: craft, status: "QueueFull", queued: 7).ShouldBeNull();
        Answer(press: craft, status: "NotEligible").ShouldBe(
                expected: Fixture.Line(id: "camp.workshop.blocked.product"));
        Answer(press: uncraft, status: "NotEligible").ShouldBe(expected: Fixture.Line(id: "camp.workshop.moved"));
        Answer(press: craft, status: "Destroyed").ShouldBe(expected: Fixture.Line(id: "camp.blocked.destroyed"));
        Answer(press: craft, status: "OutOfReach").ShouldBe(
                expected: "Workshop is out of reach. Move closer to reopen.");
        Answer(press: craft, status: "Wrong").ShouldBe(expected: Fixture.Line(id: "camp.error.unavailable"));
        Answer(press: CampPanels.Sent(kind: "camp-craft", subject: "right.workshop.2|IT-02"), status: "NotEligible")
                .ShouldBeNull();
        Answer(press: CampPanels.Sent(kind: "camp-repair", subject: "right.workshop.1|x"), status: "NotEligible")
                .ShouldBeNull();
    }

    /// <summary>There is no bench at another building, in a workshop that does not stand, or without its row.</summary>
    [Fact]
    public void Bench_OnlyInAStandingWorkshop()
    {
        JsonElement world = CampPanels.World(people: []);
        foreach ((string kind, string state, bool known) in new[]
        {
            ("Sawmill", "Completed", true), ("Workshop", "Frame", true), ("Workshop", "Destroyed", true),
            ("Workshop", "Completed", false),
        })
        {
            CampOrderContext context = CampPanels.Context(world: world, site: CampPanels.Site(id: CampPanels.Workshop,
                    kind: kind, state: state), inFlight: null, works: known ? [Shop(queue: [])] : []);
            CampBenchLines.Build(context: context, building: CampBuildingLines.Build(context: context,
                    facts: CampPanels.Facts), facts: CampPanels.Facts, rows: null, result: null, now: 0, items: null)
                    .ShouldBeNull(customMessage: kind + " " + state);
        }
    }

    /// <summary>Makes a calm bench with its master, some wood on it and some in the stash.</summary>
    private static CampWorksRow Shop(ImmutableArray<string> queue)
    {
        return new CampWorksRow
        {
            Id = CampPanels.Workshop,
            Kind = "Workshop",
            Workers = 1,
            WorkerLimit = 1,
            Working = false,
            Wood = 4,
            WoodLimit = 10,
            Queue = queue,
            QueueMoves = 3,
            Progress = 0,
            StashWood = 6,
        };
    }

    private static string State(CampWorksRow row, int? slot = null, bool alarm = false, bool night = false,
            long distance = 0)
    {
        JsonElement master = Fixture.Person(id: "m", ordinal: 1, role: "workshop-master", activity: "Crafting",
                slot: slot);
        return Bench(row: row, world: CampPanels.World(people: [master], night: night, actors: ("m", distance)),
                alarm: alarm).State;
    }

    /// <summary>Gets the answer line of a bench with some arrows in its queue.</summary>
    private static string? Answer(CampWindowSubmission press, string status, int queued = 1, long now = 0)
    {
        return Bench(row: Shop(queue: [.. Enumerable.Repeat(element: "IT-02", count: queued)]),
                result: new CampWindowOutcome(submission: press, status: status, at: 0), now: now).Feedback;
    }

    private static CampWindowSubmission Press(string kind, string place)
    {
        return CampPanels.Sent(kind: kind, subject: CampPanels.Workshop + "|" + place,
                request: new { Site = CampPanels.Workshop, Product = "IT-02" });
    }

    /// <summary>
    /// Builds the bench. The host answers every product with <paramref name="status"/>; null is a player out of reach,
    /// who gets no rows. The axe has a fact line of its own here.
    /// </summary>
    private static CampBenchView Bench(CampWorksRow row, string? status = "Accepted",
            CampWindowSubmission? inFlight = null, CampWindowOutcome? result = null, long now = 0,
            JsonElement? world = null, bool alarm = false)
    {
        CampOrderContext context = CampPanels.Context(world: world ?? CampPanels.World(people: []),
                site: CampPanels.Site(id: CampPanels.Workshop, kind: "Workshop"), inFlight: inFlight,
                CampPanels.Hall(alarm: alarm), row);
        CampOrderOffer[] sent =
        [
            CampPanels.Offer(kind: "camp-uncraft", target: CampPanels.Workshop, status: "Accepted"),
            .. CampPanels.Facts.Recipes.Select(selector: recipe => CampPanels.Offer(kind: "camp-craft",
                    target: recipe.Product, status: status ?? "")),
        ];
        return CampBenchLines.Build(context: context, building: CampBuildingLines.Build(context: context,
                facts: CampPanels.Facts), facts: CampPanels.Facts,
                rows: status is null ? [] : [.. sent], result: result, now: now,
                items: item => item is "IT-26" ? ["Damage 9"] : []).ShouldNotBeNull();
    }
}
