using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;
using Argument = KingdomZombies.Foundation.FoundationCampCopy.Argument;
using Model = KingdomZombies.Foundation.FoundationCampInteraction;
using Quote = KingdomZombies.Foundation.FoundationCampQuote;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the engine-free People and Food sales models (B-12) and the camp window request tracker against real
/// coordinator camp scopes and seeded camp-scope JSON: defaults, steps, typed digits, the live clamp, the stale sale,
/// one request in flight, and the copy each tab shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07CampTabTests
{
    /// <summary>
    /// Tracer: a real solo camp scope drives the quote from the default selection to Max, and the host accepts a sale
    /// of exactly the visible terms once; the next view keeps Berries at 0 with the sold line for 2 s.
    /// </summary>
    [Fact]
    public void FoodTracer_MaxQuote_SellsVisibleTermsOnce()
    {
        FoundationCampCopy copy = English();
        (FoundationCoordinator solo, FoundationSession session, long epoch) = OpenSolo();
        Quote.Stock stock = Quote.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        stock.StashMoney.ShouldBe(expected: 200);
        stock.Lines.Select(selector: line => (line.Food, line.Stock, line.Price, line.Status)).ShouldBe(expected:
        [
            ("IT-08", 20, 1, "Accepted"), ("IT-09", 10, 2, "Accepted"), ("IT-10", 10, 4, "Accepted"),
        ]);
        var quote = new Quote();
        quote.Observe(stock: stock);
        (quote.Food, quote.Quantity).ShouldBe(expected: ("IT-08", 1));
        quote.Max();
        quote.Quantity.ShouldBe(expected: 20);
        Quote.View view = quote.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (view.Sell, view.Proceeds, view.After, view.SellEnabled).ShouldBe(expected: ("Sell 20 × Berries · 20 money",
                "Proceeds 20 money", "Stash money after sale 220", true));
        Model.Terms terms = quote.Terms(stock: stock).ShouldNotBeNull();
        terms.Kind.ShouldBe(expected: "camp-sell");
        terms.Request.GetRawText().ShouldBe(expected: """{"Food":"IT-08","Quantity":20,"UnitPrice":1}""");
        Model model = OpenModel(epoch: epoch, tab: Model.Tab.Food);
        int sales = Sales(session: session);
        Model.Outcome outcome = model.Track(tab: Model.Tab.Food, terms: terms, receipt: solo.SubmitRunAction(
                kind: terms.Kind, request: terms.Request), watermark: 0, now: 1000).ShouldNotBeNull();
        (outcome.Accepted, model.InFlight).ShouldBe(expected: (true, null));
        quote.Sold();
        solo.Update(elapsedMilliseconds: 0);
        Quote.Stock after = Quote.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        (after.Lines[0].Stock, after.StashMoney).ShouldBe(expected: (0, 220L));
        quote.Observe(stock: after);
        Quote.View sold = quote.Build(copy: copy, stock: after, result: model.Result(tab: Model.Tab.Food, now: 2999),
                inFlight: model.InFlight, now: 2999);
        (quote.Food, quote.Quantity, sold.SellEnabled, sold.FeedbackId).ShouldBe(
                expected: ("IT-08", 0, false, "camp.food.sold"));
        sold.Feedback.ShouldBe(expected: "Sold 20 × Berries for 20 money. Proceeds are in the stash.\n"
                + "No Berries in the stash.");
        model.Result(tab: Model.Tab.Food, now: 3000).ShouldBeNull();
        Sales(session: session).ShouldBe(expected: sales + 1);
    }

    /// <summary>
    /// UA-9: the first food with stock is selected at 1; all zero selects Berries at 0 with every control off.
    /// </summary>
    [Fact]
    public void FoodQuote_Defaults_SelectFirstStockedFood()
    {
        FoundationCampCopy copy = English();
        var quote = new Quote();
        quote.Observe(stock: Seeded(money: 50, berries: 0, fruit: 3, meat: 0));
        (quote.Food, quote.Quantity).ShouldBe(expected: ("IT-09", 1));
        var empty = new Quote();
        Quote.Stock none = Seeded(money: 50, berries: 0, fruit: 0, meat: 0);
        empty.Observe(stock: none);
        (empty.Food, empty.Quantity, empty.Text).ShouldBe(expected: ("IT-08", 0, "0"));
        Quote.View view = empty.Build(copy: copy, stock: none, result: null, inFlight: null, now: 0);
        (view.Decrease.Enabled, view.Increase.Enabled, view.Max.Enabled, view.FieldEnabled, view.SellEnabled)
                .ShouldBe(expected: (false, false, false, false, false));
        (view.EmptyHeading, view.EmptyBody, view.Feedback, view.FeedbackId).ShouldBe(expected: (
                "No food in the shared stash.", "Deposit berries, fruit or meat in the stash, then sell them here.",
                "No Berries in the stash.", "camp.food.empty.selected"));
        view.Max.Tooltip.ShouldBe(expected: "Select all 0 in stash");
        empty.Terms(stock: none).ShouldBeNull();
        empty.Select(food: "IT-10");
        (empty.Food, empty.Quantity).ShouldBe(expected: ("IT-10", 0));
        empty.Build(copy: copy, stock: none, result: null, inFlight: null, now: 0).SellHeading
                .ShouldBe(expected: "Sell Meat");
    }

    /// <summary>UIC-20: quantity 1 and a quantity at the stock enable Sell; the step beyond each is disabled.</summary>
    [Fact]
    public void FoodQuote_Controls_EnableAtBoundaries()
    {
        FoundationCampCopy copy = English();
        Quote.Stock stock = Seeded(money: 0, berries: 10, fruit: 5, meat: 0, fruitStatus: "Unavailable");
        var quote = new Quote();
        quote.Observe(stock: stock);
        Quote.View one = quote.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (one.Decrease.Enabled, one.Increase.Enabled, one.Max.Enabled, one.SellEnabled)
                .ShouldBe(expected: (false, true, true, true));
        (one.Decrease.Text, one.Decrease.Tooltip, one.Increase.Text, one.Increase.Tooltip).ShouldBe(
                expected: ("−", "Decrease quantity", "+", "Increase quantity"));
        quote.Max();
        Quote.View full = quote.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (full.Decrease.Enabled, full.Increase.Enabled, full.Max.Enabled, full.SellEnabled)
                .ShouldBe(expected: (true, false, false, true));
        (full.Max.Text, full.Max.Tooltip, full.InStash).ShouldBe(expected: ("Max", "Select all 10 in stash",
                "In stash 10"));
        quote.Increase();
        quote.Quantity.ShouldBe(expected: 10);
        quote.Select(food: "IT-09");
        Quote.View unavailable = quote.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (quote.Quantity, unavailable.SellEnabled, unavailable.Feedback, unavailable.FeedbackId).ShouldBe(expected:
                (1, false, "Camp unavailable. Reopen it to try again.", "camp.error.unavailable"));
        quote.Terms(stock: stock).ShouldBeNull();
        var selling = new Model.Submission(sequence: 3, tab: Model.Tab.Food, terms: Terms(food: "IT-08"),
                watermark: 0);
        quote.Select(food: "IT-08");
        Quote.View pending = quote.Build(copy: copy, stock: stock, result: null, inFlight: selling, now: 0);
        (pending.Sell, pending.SellEnabled).ShouldBe(expected: ("Selling…", false));
    }

    /// <summary>
    /// D-10, UIC-08: typed digits update the quote only from 1 to the stock; Restore and Apply never sell.
    /// </summary>
    [Fact]
    public void FoodQuote_TypedQuantity_ValidatesBeforeSell()
    {
        FoundationCampCopy copy = English();
        Quote.Stock stock = Seeded(money: 5, berries: 10, fruit: 0, meat: 0);
        var quote = new Quote();
        quote.Observe(stock: stock);
        quote.Type(text: "7").ShouldBe(expected: "7");
        quote.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0).Proceeds
                .ShouldBe(expected: "Proceeds 7 money");
        foreach (string text in new[] { "0", "", "11" })
        {
            quote.Type(text: text).ShouldBe(expected: text);
            Quote.View view = quote.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
            (view.Feedback, view.FeedbackId, view.SellEnabled, view.Sell, view.QuantityText).ShouldBe(expected: (
                    "Enter a whole number from 1 to 10.", "camp.food.invalid", false, "Sell 7 × Berries · 7 money",
                    text), customMessage: text);
            quote.Terms(stock: stock).ShouldBeNull(customMessage: text);
        }

        quote.Restore();
        (quote.Text, quote.Invalid, quote.Quantity).ShouldBe(expected: ("7", false, 7));
        quote.Type(text: "05").ShouldBe(expected: "05");
        quote.Apply();
        (quote.Text, quote.Quantity).ShouldBe(expected: ("5", 5));
        quote.Terms(stock: stock).ShouldNotBeNull().Request.GetRawText().ShouldBe(
                expected: """{"Food":"IT-08","Quantity":5,"UnitPrice":1}""");
    }

    /// <summary>
    /// D-13: when the stock falls below the selected quantity, the quantity drops to it with the clamp line.
    /// </summary>
    [Fact]
    public void FoodQuote_StockFallsBeforeClick_ClampsAndRequotes()
    {
        FoundationCampCopy copy = English();
        var quote = new Quote();
        quote.Observe(stock: Seeded(money: 0, berries: 10, fruit: 0, meat: 0));
        _ = quote.Type(text: "7");
        Quote.Stock fewer = Seeded(money: 0, berries: 4, fruit: 0, meat: 0);
        quote.Observe(stock: fewer);
        Quote.View view = quote.Build(copy: copy, stock: fewer, result: null, inFlight: null, now: 0);
        (quote.Quantity, quote.Text, quote.Clamped).ShouldBe(expected: (4, "4", true));
        (view.Feedback, view.FeedbackId, view.Sell, view.SellEnabled).ShouldBe(expected: (
                "Stash stock changed to 4. Quantity reduced to 4.", "camp.food.clamped", "Sell 4 × Berries · 4 money",
                true));
        quote.Decrease();
        (quote.Quantity, quote.Clamped).ShouldBe(expected: (3, false));
        quote.Build(copy: copy, stock: fewer, result: null, inFlight: null, now: 0).Feedback.ShouldBeNull();
    }

    /// <summary>
    /// D-14: a click built from a stale quote is rejected with StaleQuote and nothing moves; the stale line names the
    /// current stock, observing again submits nothing, and a new click with the refreshed quote sells.
    /// </summary>
    [Fact]
    public void FoodQuote_StaleClick_RejectsWithCurrentStock()
    {
        FoundationCampCopy copy = English();
        (FoundationCoordinator solo, FoundationSession session, long epoch) = OpenSolo();
        Quote.Stock seen = Quote.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        var quote = new Quote();
        quote.Observe(stock: seen);
        _ = quote.Type(text: "7");
        solo.SubmitRunAction(kind: "camp-sell", request: JsonSerializer.SerializeToElement(value: new
        {
            Food = "IT-08",
            Quantity = 16,
            UnitPrice = 1,
        })).ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
        (int money, int stock, int events) = (Phase07SaleTests.StashMoney(session: session), Phase07SaleTests.Stock(
                session: session, food: "IT-08"), Phase07SaleTests.Events(session: session).Length);
        Model.Terms stale = quote.Terms(stock: seen).ShouldNotBeNull();
        Model model = OpenModel(epoch: epoch, tab: Model.Tab.Food);
        Model.Outcome outcome = model.Track(tab: Model.Tab.Food, terms: stale, receipt: solo.SubmitRunAction(
                kind: stale.Kind, request: stale.Request), watermark: 0, now: 50).ShouldNotBeNull();
        outcome.Status.ShouldBe(expected: "StaleQuote");
        (Phase07SaleTests.StashMoney(session: session), Phase07SaleTests.Stock(session: session, food: "IT-08"),
                Phase07SaleTests.Events(session: session).Length).ShouldBe(expected: (money, 4, events));
        stock.ShouldBe(expected: 4);
        solo.Update(elapsedMilliseconds: 0);
        Quote.Stock current = Quote.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        quote.Observe(stock: current);
        Quote.View view = quote.Build(copy: copy, stock: current, result: model.Result(tab: Model.Tab.Food,
                now: 60_000), inFlight: model.InFlight, now: 60_000);
        (view.Feedback, view.FeedbackId, quote.Quantity).ShouldBe(expected: ("Sale not completed: the stash now has "
                + "4 × Berries. No food or money moved. Check the new quote and press Sell again.", "camp.food.stale",
                4));
        long revision = session.Snapshot.Revision;
        quote.Observe(stock: current);
        _ = quote.Build(copy: copy, stock: current, result: null, inFlight: null, now: 60_000);
        session.Snapshot.Revision.ShouldBe(expected: revision);
        Model.Terms fresh = quote.Terms(stock: current).ShouldNotBeNull();
        fresh.Quantity.ShouldBe(expected: 4);
        solo.SubmitRunAction(kind: fresh.Kind, request: fresh.Request).ShouldNotBeNull().status
                .ShouldBe(expected: "Accepted");
    }

    /// <summary>
    /// UIC-05, E168 request half: a guest request stays in flight and blocks every press until its own sequence
    /// resolves it; an older sequence keeps it, a newer one clears it silently; a success clears after 2 s.
    /// </summary>
    [Fact]
    public void CampRequest_InFlight_RefusesFurtherPresses()
    {
        Model model = OpenModel(epoch: 4, tab: Model.Tab.Food);
        model.Accepts(tab: Model.Tab.Food).ShouldBeTrue();
        model.Track(tab: Model.Tab.Food, terms: Terms(food: "IT-08"), receipt: (5, "Pending"), watermark: 0, now: 100)
                .ShouldBeNull();
        model.InFlight.ShouldNotBeNull().Sequence.ShouldBe(expected: 5);
        Model.Tabs.ShouldAllBe(elementPredicate: tab => !model.Accepts(tab: tab));
        model.Snapshot().InFlight.ShouldBe(expected: "camp-sell");
        model.Resolve(feedback: (4, "Accepted", false), now: 200).ShouldBeNull();
        model.Resolve(feedback: null, now: 200).ShouldBeNull();
        model.InFlight.ShouldNotBeNull();
        Model.Outcome rejected = model.Resolve(feedback: (5, "StaleQuote", false), now: 300).ShouldNotBeNull();
        (rejected.Status, rejected.At, model.InFlight).ShouldBe(expected: ("StaleQuote", 300L, null));
        model.Result(tab: Model.Tab.Food, now: 60_000).ShouldBe(expected: rejected);
        model.Dismiss(tab: Model.Tab.Food);
        model.Result(tab: Model.Tab.Food, now: 60_000).ShouldBeNull();
        _ = model.Track(tab: Model.Tab.Food, terms: Terms(food: "IT-08"), receipt: (6, "Pending"), watermark: 0,
                now: 400);
        model.Resolve(feedback: (7, "Accepted", false), now: 500).ShouldBeNull();
        (model.InFlight, model.Result(tab: Model.Tab.Food, now: 500)).ShouldBe(expected: (null, null));
        model.Track(tab: Model.Tab.Food, terms: Terms(food: "IT-08"), receipt: null, watermark: 0, now: 600)
                .ShouldBeNull();
        model.InFlight.ShouldBeNull();
        Model.Outcome success = model.Track(tab: Model.Tab.Food, terms: Terms(food: "IT-08"),
                receipt: (8, "Accepted"), watermark: 0, now: 1000).ShouldNotBeNull();
        model.Result(tab: Model.Tab.Food, now: 2999).ShouldBe(expected: success);
        model.Result(tab: Model.Tab.Food, now: 3000).ShouldBeNull();
        _ = model.Track(tab: Model.Tab.Food, terms: Terms(food: "IT-08"), receipt: (9, "Pending"), watermark: 0,
                now: 3100);
        _ = model.Track(tab: Model.Tab.People, terms: Terms(food: "IT-08"), receipt: (10, "Rejected"), watermark: 0,
                now: 3100);
        model.Close();
        (model.InFlight, model.Result(tab: Model.Tab.People, now: 3100)).ShouldBe(expected: (null, null));
        model.Accepts(tab: Model.Tab.Food).ShouldBeFalse();
        string json = JsonSerializer.Serialize(value: OpenModel(epoch: 2, tab: Model.Tab.Food).Snapshot(
                selected: "survivor-03", food: "IT-09", quantity: 3, feedback: "camp.food.sold"));
        json.ShouldBe(expected: "{\"Open\":true,\"Tab\":\"Food\",\"Pending\":false,\"AtMainBuilding\":true,"
                + "\"RequestedEpoch\":0,\"InFlight\":null,\"Selected\":\"survivor-03\",\"Food\":\"IT-09\","
                + "\"Quantity\":3,\"Feedback\":\"camp.food.sold\"}");
    }

    /// <summary>
    /// B-18 guest projection only: a guest's Max sale is Pending and blocks presses; the guest readback's action
    /// result resolves it as Accepted, and the guest's next camp scope shows the lower stock and the higher money.
    /// </summary>
    [Fact]
    public void CampRequest_GuestSale_ResolvesFromActionResult()
    {
        var room = new Phase06PublicationTests.Room();
        Phase07RecruitTests.AtCamp(session: Phase06PublicationTests.Session(coordinator: room.Host));
        FoundationCoordinator guest = room.Join(sender: 2);
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        long epoch = guest.LocalRunControl.ShouldNotBeNull().generation;
        Quote.Stock stock = Quote.Read(readback: guest.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        var quote = new Quote();
        quote.Observe(stock: stock);
        quote.Max();
        Model.Terms terms = quote.Terms(stock: stock).ShouldNotBeNull();
        Model model = OpenModel(epoch: epoch, tab: Model.Tab.Food);
        model.Track(tab: Model.Tab.Food, terms: terms, receipt: guest.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: 0, now: 10).ShouldBeNull();
        model.InFlight.ShouldNotBeNull().Terms.ShouldBe(expected: terms);
        model.Accepts(tab: Model.Tab.Food).ShouldBeFalse();
        room.Exchange(sender: 2, guest: guest);
        model.Resolve(feedback: guest.ReadRunRender().ShouldNotBeNull().Feedback, now: 20).ShouldNotBeNull()
                .Accepted.ShouldBeTrue();
        model.Accepts(tab: Model.Tab.Food).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        Quote.Stock after = Quote.Read(readback: guest.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        after.Lines[0].Stock.ShouldBe(expected: stock.Lines[0].Stock - (int)terms.Quantity);
        after.StashMoney.ShouldBe(expected: stock.StashMoney + terms.Quantity * terms.Price);
    }

    /// <summary>
    /// The fixed food table matches the packaged items, and every quote row formats in TXT-01 and TXT-02.
    /// </summary>
    [Fact]
    public void FoodTable_PackagedItems_MatchIconsAndCopy()
    {
        using var items = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/items.json")));
        Quote.Foods.Select(selector: entry => entry.Food).ShouldBe(expected: ["IT-08", "IT-09", "IT-10"]);
        foreach ((string food, string icon) in Quote.Foods)
        {
            items.RootElement.GetProperty(propertyName: "definitions").EnumerateArray().Single(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.GetProperty(propertyName: "id").GetString(), y: food))
                    .GetProperty(propertyName: "appearance").GetProperty(propertyName: "canonicalIcon").GetString()
                    .ShouldBe(expected: icon);
        }

        Resolves(ids: Quote.CopyIds);
    }

    /// <summary>Parses the packaged TXT-01 catalog.</summary>
    internal static FoundationCampCopy English()
    {
        return FoundationCampCopy.Parse(catalog: Catalog(name: "en.json"), catalogId: "TXT-01");
    }

    /// <summary>Parses the TXT-02 expanded test catalog.</summary>
    internal static FoundationCampCopy Expanded()
    {
        return FoundationCampCopy.Parse(catalog: Catalog(name: "expanded.json"), catalogId: "TXT-02");
    }

    /// <summary>
    /// Formats every row with sample arguments in both catalogs; TXT-02 is never shorter than TXT-01.
    /// </summary>
    internal static void Resolves(ImmutableArray<string> ids)
    {
        FoundationCampCopy english = English();
        FoundationCampCopy expanded = Expanded();
        using var catalog = JsonDocument.Parse(utf8Json: Catalog(name: "en.json"));
        foreach (string id in ids)
        {
            JsonElement row = catalog.RootElement.GetProperty(propertyName: "rows").EnumerateArray().Single(
                    predicate: row => StringComparer.Ordinal.Equals(x: row.GetProperty(propertyName: "id")
                            .GetString(), y: id));
            Argument[] arguments = [.. Arguments(row: row)];
            string brief = english.Format(id: id, arguments: arguments);
            expanded.Format(id: id, arguments: arguments).Length.ShouldBeGreaterThanOrEqualTo(
                    expected: brief.Length, customMessage: id);
        }
    }

    /// <summary>Starts a solo field coordinator with the stash at survivor-01 and its camp scope requested.</summary>
    internal static (FoundationCoordinator solo, FoundationSession session, long epoch) OpenSolo()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, fixture: "field");
        solo.Update(elapsedMilliseconds: 0);
        FoundationSession session = Phase06PublicationTests.Session(coordinator: solo);
        Phase07RecruitTests.AtCamp(session: session);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo, session, solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>Opens a camp window model at the main building on the given tab.</summary>
    internal static Model OpenModel(long epoch, Model.Tab tab)
    {
        var model = new Model();
        _ = model.Observe(signal: new Model.Signal(epoch: epoch, atMainBuilding: true), epoch: epoch, connected: true);
        model.Show(epoch: epoch);
        _ = model.Select(tab: tab);
        return model;
    }

    private static readonly Lazy<FoundationRunReadback> _base = new(valueFactory: () =>
            OpenSolo().solo.ReadRunRender().ShouldNotBeNull());

    private static byte[] Catalog(string name)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text", path3: name));
    }

    private static IEnumerable<Argument> Arguments(JsonElement row)
    {
        if (!row.TryGetProperty(propertyName: "placeholders", value: out JsonElement placeholders))
        {
            yield break;
        }

        foreach (JsonProperty placeholder in placeholders.EnumerateObject())
        {
            yield return placeholder.Value.GetString() switch
            {
                "integer" => Argument.Integer(name: placeholder.Name, value: 12),
                "text" => Argument.Label(name: placeholder.Name, value: "Berries"),
                "nonnegative-number" => Argument.Number(name: placeholder.Name, value: 1.5),
                _ => Argument.Countdown(name: placeholder.Name, milliseconds: 61_000),
            };
        }
    }

    private static int Sales(FoundationSession session)
    {
        return Phase07SaleTests.Events(session: session).Count(predicate: item =>
                item.Kind == RunCamp.EventKind.SaleProceeds);
    }

    private static Model.Terms Terms(string food)
    {
        return new Model.Terms(kind: "camp-sell", request: JsonSerializer.SerializeToElement(value: new
        {
            Food = food,
            Quantity = 1,
            UnitPrice = 1,
        }), subject: food, quantity: 1, price: 1);
    }

    /// <summary>
    /// Builds a seeded at-main-building camp scope with 07-05's field names and reads it as a quote stock.
    /// </summary>
    private static Quote.Stock Seeded(long money, int berries, int fruit, int meat, string fruitStatus = "Accepted")
    {
        (string food, int stock, int price, string status)[] foods =
        [
            ("IT-08", berries, 1, berries > 0 ? "Accepted" : "NotEligible"),
            ("IT-09", fruit, 2, fruit > 0 ? fruitStatus : "NotEligible"),
            ("IT-10", meat, 4, meat > 0 ? "Accepted" : "NotEligible"),
        ];
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = true,
            StashMoney = money,
            Foods = foods.Select(selector: food => new { DefinitionId = food.food, Stock = food.stock }),
            Fireside = 7,
            FiresideLimit = 8,
            Population = 8,
            PopulationCap = 100,
        });
        ImmutableArray<JsonElement> rows = [.. foods.Select(selector: food => JsonSerializer.SerializeToElement(
                value: new { Kind = "camp-sell", TargetId = food.food, Price = food.price, Status = food.status }))];
        var view = new FoundationRunView(revision: 1, epoch: 1, token: 0, header: header, rows: rows);
        FoundationRunReadback readback = Base();
        return Quote.Read(readback: new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.SetItem(key: Model.CampScope, value: view), feedback: null), epoch: 1)
                .ShouldNotBeNull();
    }

    private static FoundationRunReadback Base()
    {
        return _base.Value;
    }
}
