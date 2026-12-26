using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Quote = KingdomZombies.Foundation.Camp.FoundationCampQuote;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves two edges that the Food sales tab and the People tab share: a camp with nothing to sell and nobody with a
/// job (E153), and names and digits of any script (E154).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampTabEdgeTests
{
    /// <summary>
    /// E153 (R24): with every stash food sold through the quote, Food sales lists all four foods at 0 with the
    /// empty heading and body and Berries selected at 0 with every control disabled; People shows every row of the
    /// job list with the count 0 where nobody is, and a selected job without people says so; disabled Sell, Buy
    /// recruit and plus build no request, and the world keeps advancing.
    /// </summary>
    [Fact]
    public void Phase07_E153_EmptyTabsExplainAndStayLive()
    {
        FoundationCampCopy copy = CampTabTests.English();
        (FoundationCoordinator solo, FoundationSession session, long epoch) = CampTabTests.OpenSolo();
        var quote = new Quote();
        foreach (string sold in new[] { "IT-28", "IT-10", "IT-09", "IT-08" })
        {
            CampQuoteStock stock = CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
            quote.Observe(stock: stock);
            quote.Select(food: sold);
            quote.Max();
            CampWindowTerms terms = quote.Terms(stock: stock).ShouldNotBeNull();
            solo.SubmitRunAction(kind: terms.Kind, request: terms.Request).ShouldNotBeNull().status
                    .ShouldBe(expected: "Accepted");
            quote.Sold();
            solo.Update(elapsedMilliseconds: 0);
        }

        CampQuoteStock empty = CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        quote.Observe(stock: empty);
        CampQuoteView food = quote.Views.Build(copy: copy, stock: empty, result: null, inFlight: null, now: 0);
        empty.Lines.Select(selector: line => line.Stock).ShouldBe(expected: [0, 0, 0, 0]);
        int[] prices = [1, 2, 4, 1];
        food.Rows.Select(selector: row => row.Detail).ShouldBe(expected: prices.Select(selector: price =>
                Fixture.Line(id: "camp.food.row", arguments: [("count", 0), ("price", price)])));
        (quote.Food, quote.Quantity, food.EmptyHeading, food.EmptyBody, food.Feedback).ShouldBe(expected: ("IT-08", 0,
                Fixture.Line(id: "camp.food.empty.heading"), Fixture.Line(id: "camp.food.empty.body"), Fixture.Line(
                        id: "camp.food.empty.selected", arguments: ("food", Fixture.Line(id: "item.IT-08.name")))));
        (food.Decrease.Enabled, food.FieldEnabled, food.Increase.Enabled, food.Max.Enabled, food.SellEnabled)
                .ShouldBe(expected: (false, false, false, false, false));
        var roster = new Roster();
        roster.SelectRow(id: "gatherer");
        CampRosterView people = CampPeopleHost.Live(roster: roster, solo: solo, epoch: epoch);
        string[] keys = ["unassigned", "gatherer", "hunter", "melee-warrior", "warrior-archer", "worker", "lumberjack",
            "workshop-master", "controlled"];
        people.Board.Rows.Select(selector: row => row.Id).ShouldBe(expected: keys);
        foreach (CampJobRow row in people.Board.Rows.Where(predicate: row => row.Buttons))
        {
            (row.Count, row.Title).ShouldBe(expected: (0, Fixture.Line(id: "camp.people.job-count",
                    arguments: [("role", Fixture.RowName(id: row.Id)), ("count", 0)])));
        }

        CampJobBoard board = people.Board;
        (board.Selected, board.People.Length, board.Empty).ShouldBe(expected: ("gatherer", 0,
                Fixture.Line(id: "camp.people.list-empty")));
        long revision = session.Snapshot.Revision;
        (quote.Terms(stock: empty), Roster.Recruit(view: people), Roster.Job(view: people, row: "gatherer",
                plus: true)).ShouldBe(expected: (null, null, null));
        session.Snapshot.Revision.ShouldBe(expected: revision);
        long elapsed = Elapsed(coordinator: solo);
        solo.Update(elapsedMilliseconds: 500);
        _ = quote.Views.Build(copy: copy, stock: CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch)
                .ShouldNotBeNull(), result: null, inFlight: null, now: 500);
        _ = CampPeopleHost.Live(roster: roster, solo: solo, epoch: epoch, now: 500);
        Elapsed(coordinator: solo).ShouldBe(expected: elapsed + 500);
    }

    /// <summary>
    /// E154 (R24): labels keep precomposed and decomposed names byte-for-byte, suffix only ordinally identical names
    /// in ID order, order stably, and never decide identity; the quantity field keeps only ASCII digits; both tabs
    /// render the expanded TXT-02 text verbatim.
    /// </summary>
    [Fact]
    public void Phase07_E154_UnicodeLabelsStayVerbatimAndOrdinal()
    {
        FoundationCampCopy copy = CampTabTests.English();
        const string Precomposed = "\u00C9lodie";
        const string Decomposed = "E\u0301lodie";
        ImmutableArray<string> labels = CampRosterWording.Labels(copy: copy, people:
        [
            ("survivor-02", Precomposed), ("survivor-01", Decomposed), ("survivor-04", "Jérôme"),
            ("survivor-03", "Jérôme"),
        ]);
        labels.ShouldBe(expected: [Precomposed, Decomposed, "Jérôme · 2", "Jérôme · 1"]);
        byte[] decomposed = [0x45, 0xCC, 0x81, 0x6C, 0x6F, 0x64, 0x69, 0x65];
        System.Text.Encoding.UTF8.GetBytes(s: labels[1]).ShouldBe(expected: decomposed);
        (string, string)[] rows = [(Decomposed, "survivor-01"), (Precomposed, "survivor-02"), ("Jérôme · 1",
                "survivor-03"), ("Jérôme · 2", "survivor-04"), ("Ana", "survivor-10"), ("Ana", "survivor-09")];
        var order = Comparer<(string, string)>.Create(comparison: (left, right) => CampRosterWording.Order(left: left,
                right: right));
        rows.Order(comparer: order).ShouldBe(expected: Enumerable.Reverse(source: rows).Order(comparer: order));
        rows.Order(comparer: order).First().ShouldBe(expected: ("Ana", "survivor-09"));
        FoundationRunReadback readback = Fixture.Readback(world: Fixture.World(people: [Fixture.Person(
                id: "survivor-02", ordinal: 2)]));
        CampRosterView view = Fixture.View(roster: new Roster(), readback: readback);
        view.Board.People.Single().Label.ShouldBe(expected: Fixture.Name(ordinal: 2));
        Roster.Job(view: view, row: "gatherer", plus: true).ShouldNotBeNull().Request
                .GetProperty(propertyName: "Survivor").GetString().ShouldBe(expected: "survivor-02");
        var quote = new Quote();
        quote.Observe(stock: CampTabTests.Seeded(money: 0, berries: 10, fruit: 0, meat: 0));
        foreach ((string typed, string kept, bool valid) in new[]
        {
            ("\uFF11", string.Empty, false), ("\u0663", string.Empty, false), ("+3", "3", true),
            (" 3", "3", true), ("99999999999", "999999999", false),
        })
        {
            (quote.Type(text: typed), !quote.Invalid).ShouldBe(expected: (kept, valid), customMessage: typed);
        }

        FoundationCampCopy expanded = CampTabTests.Expanded();
        Fixture.View(roster: new Roster(), readback: readback, copy: expanded).Header.Recruit.ShouldBe(
                expected: expanded.Format(id: "camp.people.recruit", arguments: [CampCopyArgument.Integer(
                        name: "price", value: 12)]));
        quote.Restore();
        CampQuoteStock stock = CampTabTests.Seeded(money: 0, berries: 10, fruit: 0, meat: 0);
        CampCopyArgument[] sale =
        [
            CampCopyArgument.Integer(name: "count", value: 3),
            CampCopyArgument.Label(name: "food", value: expanded.Text(id: "item.IT-08.name")),
            CampCopyArgument.Integer(name: "proceeds", value: 3),
        ];
        quote.Views.Build(copy: expanded, stock: stock, result: null, inFlight: null, now: 0).Sell.ShouldBe(
                expected: expanded.Format(id: "camp.food.sell", arguments: sale));
    }

    private static long Elapsed(FoundationCoordinator coordinator)
    {
        return coordinator.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetProperty(
                propertyName: "Elapsed").GetInt64();
    }
}
