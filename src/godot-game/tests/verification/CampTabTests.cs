using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Quote = KingdomZombies.Foundation.Camp.FoundationCampQuote;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the engine-free People and Food sales models (B-12) and the camp window request tracker against real
/// coordinator camp scopes and seeded camp-scope JSON: defaults, steps, typed digits, the live clamp, the stale sale,
/// one request in flight, and the copy each tab shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampTabTests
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
        CampQuoteStock stock = CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        stock.StashMoney.ShouldBe(expected: 2000);
        stock.Lines.Select(selector: line => (line.Food, line.Stock, line.Price, line.Status)).ShouldBe(expected:
        [
            ("IT-08", 20, 1, "Accepted"), ("IT-09", 10, 2, "Accepted"), ("IT-10", 10, 4, "Accepted"),
        ]);
        var quote = new Quote();
        quote.Observe(stock: stock);
        (quote.Food, quote.Quantity).ShouldBe(expected: ("IT-08", 1));
        quote.Max();
        quote.Quantity.ShouldBe(expected: 20);
        CampQuoteView view = quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (view.Sell, view.Proceeds, view.After, view.SellEnabled).ShouldBe(expected: ("Sell 20 × Berries · 20 money",
                "Proceeds 20 money", "Stash money after sale 2020", true));
        CampWindowTerms terms = quote.Terms(stock: stock).ShouldNotBeNull();
        terms.Kind.ShouldBe(expected: "camp-sell");
        terms.Request.GetRawText().ShouldBe(expected: """{"Food":"IT-08","Quantity":20,"UnitPrice":1}""");
        Model model = OpenModel(epoch: epoch, tab: CampWindowTab.Food);
        int sales = Sales(session: session);
        CampWindowOutcome outcome = model.Requests.Track(tab: CampWindowTab.Food, terms: terms,
                receipt: solo.SubmitRunAction(kind: terms.Kind, request: terms.Request), watermark: 0,
                now: 1000).ShouldNotBeNull();
        (outcome.Accepted, model.InFlight).ShouldBe(expected: (true, null));
        quote.Sold();
        solo.Update(elapsedMilliseconds: 0);
        CampQuoteStock after = CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        (after.Lines[0].Stock, after.StashMoney).ShouldBe(expected: (0, 2020L));
        quote.Observe(stock: after);
        CampQuoteView sold = quote.Views.Build(copy: copy, stock: after,
                result: model.Requests.Result(tab: CampWindowTab.Food, now: 2999), inFlight: model.InFlight, now: 2999);
        (quote.Food, quote.Quantity, sold.SellEnabled, sold.FeedbackId).ShouldBe(
                expected: ("IT-08", 0, false, "camp.food.sold"));
        sold.Feedback.ShouldBe(expected: "Sold 20 × Berries for 20 money. Proceeds are in the stash.\n"
                + "No Berries in the stash.");
        model.Requests.Result(tab: CampWindowTab.Food, now: 3000).ShouldBeNull();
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
        CampQuoteStock none = Seeded(money: 50, berries: 0, fruit: 0, meat: 0);
        empty.Observe(stock: none);
        (empty.Food, empty.Quantity, empty.Text).ShouldBe(expected: ("IT-08", 0, "0"));
        CampQuoteView view = empty.Views.Build(copy: copy, stock: none, result: null, inFlight: null, now: 0);
        (view.Decrease.Enabled, view.Increase.Enabled, view.Max.Enabled, view.FieldEnabled, view.SellEnabled)
                .ShouldBe(expected: (false, false, false, false, false));
        (view.EmptyHeading, view.EmptyBody, view.Feedback, view.FeedbackId).ShouldBe(expected: (
                "No food in the shared stash.", "Deposit berries, fruit or meat in the stash, then sell them here.",
                "No Berries in the stash.", "camp.food.empty.selected"));
        view.Max.Tooltip.ShouldBe(expected: "Select all 0 in stash");
        empty.Terms(stock: none).ShouldBeNull();
        empty.Select(food: "IT-10");
        (empty.Food, empty.Quantity).ShouldBe(expected: ("IT-10", 0));
        empty.Views.Build(copy: copy, stock: none, result: null, inFlight: null, now: 0).SellHeading
                .ShouldBe(expected: "Sell Meat");
    }

    /// <summary>UIC-20: quantity 1 and a quantity at the stock enable Sell; the step beyond each is disabled.</summary>
    [Fact]
    public void FoodQuote_Controls_EnableAtBoundaries()
    {
        FoundationCampCopy copy = English();
        CampQuoteStock stock = Seeded(money: 0, berries: 10, fruit: 5, meat: 0, fruitStatus: "Unavailable");
        var quote = new Quote();
        quote.Observe(stock: stock);
        CampQuoteView one = quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (one.Decrease.Enabled, one.Increase.Enabled, one.Max.Enabled, one.SellEnabled)
                .ShouldBe(expected: (false, true, true, true));
        (one.Decrease.Text, one.Decrease.Tooltip, one.Increase.Text, one.Increase.Tooltip).ShouldBe(
                expected: ("−", "Decrease quantity", "+", "Increase quantity"));
        quote.Max();
        CampQuoteView full = quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (full.Decrease.Enabled, full.Increase.Enabled, full.Max.Enabled, full.SellEnabled)
                .ShouldBe(expected: (true, false, false, true));
        (full.Max.Text, full.Max.Tooltip, full.InStash).ShouldBe(expected: ("Max", "Select all 10 in stash",
                "In stash 10"));
        quote.Increase();
        quote.Quantity.ShouldBe(expected: 10);
        quote.Select(food: "IT-09");
        CampQuoteView unavailable = quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
        (quote.Quantity, unavailable.SellEnabled, unavailable.Feedback, unavailable.FeedbackId).ShouldBe(expected:
                (1, false, "Camp unavailable. Reopen it to try again.", "camp.error.unavailable"));
        quote.Terms(stock: stock).ShouldBeNull();
        var selling = new CampWindowSubmission(sequence: 3, tab: CampWindowTab.Food, terms: Terms(food: "IT-08"),
                watermark: 0);
        quote.Select(food: "IT-08");
        CampQuoteView pending = quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: selling, now: 0);
        (pending.Sell, pending.SellEnabled).ShouldBe(expected: ("Selling…", false));
    }

    /// <summary>
    /// D-10, UIC-08: typed digits update the quote only from 1 to the stock; Restore and Apply never sell.
    /// </summary>
    [Fact]
    public void FoodQuote_TypedQuantity_ValidatesBeforeSell()
    {
        FoundationCampCopy copy = English();
        CampQuoteStock stock = Seeded(money: 5, berries: 10, fruit: 0, meat: 0);
        var quote = new Quote();
        quote.Observe(stock: stock);
        quote.Type(text: "7").ShouldBe(expected: "7");
        quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0).Proceeds
                .ShouldBe(expected: "Proceeds 7 money");
        foreach (string text in new[] { "0", "", "11" })
        {
            quote.Type(text: text).ShouldBe(expected: text);
            CampQuoteView view = quote.Views.Build(copy: copy, stock: stock, result: null, inFlight: null, now: 0);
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
        CampQuoteStock fewer = Seeded(money: 0, berries: 4, fruit: 0, meat: 0);
        quote.Observe(stock: fewer);
        CampQuoteView view = quote.Views.Build(copy: copy, stock: fewer, result: null, inFlight: null, now: 0);
        (quote.Quantity, quote.Text, quote.Clamped).ShouldBe(expected: (4, "4", true));
        (view.Feedback, view.FeedbackId, view.Sell, view.SellEnabled).ShouldBe(expected: (
                "Stash stock changed to 4. Quantity reduced to 4.", "camp.food.clamped", "Sell 4 × Berries · 4 money",
                true));
        quote.Decrease();
        (quote.Quantity, quote.Clamped).ShouldBe(expected: (3, false));
        quote.Views.Build(copy: copy, stock: fewer, result: null, inFlight: null, now: 0).Feedback.ShouldBeNull();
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
        CampQuoteStock seen = CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        var quote = new Quote();
        quote.Observe(stock: seen);
        _ = quote.Type(text: "7");
        solo.SubmitRunAction(kind: "camp-sell", request: JsonSerializer.SerializeToElement(value: new
        {
            Food = "IT-08",
            Quantity = 16,
            UnitPrice = 1,
        })).ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
        (int money, int stock, int events) = (CampSaleTests.StashMoney(session: session), CampSaleTests.Stock(
                session: session, food: "IT-08"), CampSaleTests.Events(session: session).Length);
        CampWindowTerms stale = quote.Terms(stock: seen).ShouldNotBeNull();
        Model model = OpenModel(epoch: epoch, tab: CampWindowTab.Food);
        CampWindowOutcome outcome = model.Requests.Track(tab: CampWindowTab.Food, terms: stale,
                receipt: solo.SubmitRunAction(kind: stale.Kind, request: stale.Request), watermark: 0,
                now: 50).ShouldNotBeNull();
        outcome.Status.ShouldBe(expected: "StaleQuote");
        (CampSaleTests.StashMoney(session: session), CampSaleTests.Stock(session: session, food: "IT-08"),
                CampSaleTests.Events(session: session).Length).ShouldBe(expected: (money, 4, events));
        stock.ShouldBe(expected: 4);
        solo.Update(elapsedMilliseconds: 0);
        CampQuoteStock current = CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        quote.Observe(stock: current);
        CampQuoteView view = quote.Views.Build(copy: copy, stock: current,
                result: model.Requests.Result(tab: CampWindowTab.Food, now: 60_000), inFlight: model.InFlight,
                now: 60_000);
        (view.Feedback, view.FeedbackId, quote.Quantity).ShouldBe(expected: ("Sale not completed: the stash now has "
                + "4 × Berries. No food or money moved. Check the new quote and press Sell again.", "camp.food.stale",
                4));
        long revision = session.Snapshot.Revision;
        quote.Observe(stock: current);
        _ = quote.Views.Build(copy: copy, stock: current, result: null, inFlight: null, now: 60_000);
        session.Snapshot.Revision.ShouldBe(expected: revision);
        CampWindowTerms fresh = quote.Terms(stock: current).ShouldNotBeNull();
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
        Model model = OpenModel(epoch: 4, tab: CampWindowTab.Food);
        model.Accepts(tab: CampWindowTab.Food).ShouldBeTrue();
        model.Requests.Track(tab: CampWindowTab.Food, terms: Terms(food: "IT-08"), receipt: (5, "Pending"),
                watermark: 0, now: 100).ShouldBeNull();
        model.InFlight.ShouldNotBeNull().Sequence.ShouldBe(expected: 5);
        CampWindowChrome.Tabs.ShouldAllBe(elementPredicate: tab => !model.Accepts(tab: tab));
        model.Snapshot().InFlight.ShouldBe(expected: "camp-sell");
        model.Requests.Resolve(feedback: (4, "Accepted", false), now: 200).ShouldBeNull();
        model.Requests.Resolve(feedback: null, now: 200).ShouldBeNull();
        model.InFlight.ShouldNotBeNull();
        CampWindowOutcome rejected = model.Requests.Resolve(feedback: (5, "StaleQuote", false),
                now: 300).ShouldNotBeNull();
        (rejected.Status, rejected.At, model.InFlight).ShouldBe(expected: ("StaleQuote", 300L, null));
        model.Requests.Result(tab: CampWindowTab.Food, now: 60_000).ShouldBe(expected: rejected);
        model.Requests.Dismiss(tab: CampWindowTab.Food);
        model.Requests.Result(tab: CampWindowTab.Food, now: 60_000).ShouldBeNull();
        _ = model.Requests.Track(tab: CampWindowTab.Food, terms: Terms(food: "IT-08"), receipt: (6, "Pending"),
                watermark: 0, now: 400);
        model.Requests.Resolve(feedback: (7, "Accepted", false), now: 500).ShouldBeNull();
        (model.InFlight, model.Requests.Result(tab: CampWindowTab.Food, now: 500)).ShouldBe(expected: (null, null));
        model.Requests.Track(tab: CampWindowTab.Food, terms: Terms(food: "IT-08"), receipt: null, watermark: 0,
                now: 600)
                .ShouldBeNull();
        model.InFlight.ShouldBeNull();
        CampWindowOutcome success = model.Requests.Track(tab: CampWindowTab.Food, terms: Terms(food: "IT-08"),
                receipt: (8, "Accepted"), watermark: 0, now: 1000).ShouldNotBeNull();
        model.Requests.Result(tab: CampWindowTab.Food, now: 2999).ShouldBe(expected: success);
        model.Requests.Result(tab: CampWindowTab.Food, now: 3000).ShouldBeNull();
        _ = model.Requests.Track(tab: CampWindowTab.Food, terms: Terms(food: "IT-08"), receipt: (9, "Pending"),
                watermark: 0, now: 3100);
        _ = model.Requests.Track(tab: CampWindowTab.People, terms: Terms(food: "IT-08"), receipt: (10, "Rejected"),
                watermark: 0, now: 3100);
        model.Close();
        (model.InFlight, model.Requests.Result(tab: CampWindowTab.People, now: 3100)).ShouldBe(expected: (null, null));
        model.Accepts(tab: CampWindowTab.Food).ShouldBeFalse();
        string json = JsonSerializer.Serialize(value: OpenModel(epoch: 2, tab: CampWindowTab.Food).Snapshot(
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
        var room = new SurvivorsPublicationTests.Room();
        CampRecruitTests.AtCamp(session: SurvivorsPublicationTests.Session(coordinator: room.Host));
        FoundationCoordinator guest = room.Join(sender: 2);
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        long epoch = guest.LocalRunControl.ShouldNotBeNull().generation;
        CampQuoteStock stock = CampQuoteReader.Read(readback: guest.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        var quote = new Quote();
        quote.Observe(stock: stock);
        quote.Max();
        CampWindowTerms terms = quote.Terms(stock: stock).ShouldNotBeNull();
        Model model = OpenModel(epoch: epoch, tab: CampWindowTab.Food);
        model.Requests.Track(tab: CampWindowTab.Food, terms: terms, receipt: guest.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: 0, now: 10).ShouldBeNull();
        model.InFlight.ShouldNotBeNull().Terms.ShouldBe(expected: terms);
        model.Accepts(tab: CampWindowTab.Food).ShouldBeFalse();
        room.Exchange(sender: 2, guest: guest);
        model.Requests.Resolve(feedback: guest.ReadRunRender().ShouldNotBeNull().Feedback, now: 20).ShouldNotBeNull()
                .Accepted.ShouldBeTrue();
        model.Accepts(tab: CampWindowTab.Food).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        CampQuoteStock after = CampQuoteReader.Read(readback: guest.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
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

    /// <summary>
    /// A real recruit at the visible carried-money price: the header names the recruit through the consecutive
    /// Recruited and Payment events, highlights its row for 2 s without taking the selection, and then reports the
    /// full fireside before the money; with one money short the header names the carried-money rule.
    /// </summary>
    [Fact]
    public void PeopleRecruit_VisiblePrice_RecruitsAndNamesSurvivor()
    {
        FoundationCampCopy copy = English();
        (FoundationCoordinator solo, FoundationSession session, long epoch) = OpenSolo();
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        solo.Update(elapsedMilliseconds: 0);
        var roster = new Roster();
        FoundationRunReadback before = solo.ReadRunRender().ShouldNotBeNull();
        CampRosterView view = roster.Build(copy: copy, readback: before, epoch: epoch, survivor: Owner, result: null,
                inFlight: null, now: 0);
        CampRosterHeader header = view.Header;
        (header.Recruit, header.RecruitEnabled, CampOldFireLabel.Text(header: header), header.Population,
                header.Money, header.Reason).ShouldBe(expected: ("Buy recruit · 12 money", true, "Fireside 7 / 8",
                        "Population 8 / 100", "Your money 12",
                        "Recruits arrive unassigned with a shirt, trousers and boots."));
        CampWindowTerms terms = Roster.Recruit(view: view).ShouldNotBeNull();
        (terms.Kind, terms.Request.GetRawText()).ShouldBe(expected: ("camp-recruit", """{"Price":12}"""));
        Model model = OpenModel(epoch: epoch, tab: CampWindowTab.People);
        model.Requests.Track(tab: CampWindowTab.People, terms: terms, receipt: solo.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: CampRosterReader.LastEvent(world: before.World), now: 100)
                .ShouldNotBeNull().Accepted.ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        FoundationRunReadback after = solo.ReadRunRender().ShouldNotBeNull();
        CampRosterView recruited = roster.Build(copy: copy, readback: after, epoch: epoch, survivor: Owner,
                result: model.Requests.Result(tab: CampWindowTab.People, now: 100), inFlight: model.InFlight, now: 100);
        recruited.Header.Reason.ShouldBe(expected: "Survivor 9 joined the camp.\nFireside full (8 / 8). Complete a "
                + "main building upgrade or give a survivor a job to free a place.");
        (recruited.Header.RecruitEnabled, recruited.FeedbackId, roster.Selected).ShouldBe(
                expected: (false, "camp.success.recruit", null));
        Row(view: recruited, id: "survivor-09").Highlighted.ShouldBeTrue();
        Row(view: roster.Build(copy: copy, readback: after, epoch: epoch, survivor: Owner, result: null,
                inFlight: null, now: 2099), id: "survivor-09").Highlighted.ShouldBeTrue();
        Row(view: roster.Build(copy: copy, readback: after, epoch: epoch, survivor: Owner, result: null,
                inFlight: null, now: 2100), id: "survivor-09").Highlighted.ShouldBeFalse();
        (FoundationCoordinator poor, FoundationSession poorSession, long poorEpoch) = OpenSolo();
        _ = CampRecruitTests.Fund(session: poorSession, amount: 11);
        poor.Update(elapsedMilliseconds: 0);
        CampRosterHeader short_ = new Roster().Build(copy: copy, readback: poor.ReadRunRender().ShouldNotBeNull(),
                epoch: poorEpoch, survivor: Owner, result: null, inFlight: null, now: 0).Header;
        (short_.RecruitEnabled, short_.Reason, short_.ReasonId).ShouldBe(expected: (false, "Need 12 carried money; "
                + "you carry 11. Withdraw money from the stash first.", "camp.people.recruit-blocked.money"));
    }

    /// <summary>
    /// A real job change at the visible price: the detail lists the five jobs with prices, requirements and the
    /// money note, the visible gatherer terms are accepted once, and the survivor moves to the Gatherers group.
    /// </summary>
    [Fact]
    public void PeopleJob_VisiblePrice_ChangesJobOnce()
    {
        FoundationCampCopy copy = English();
        (FoundationCoordinator solo, FoundationSession session, long epoch) = OpenSolo();
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        solo.Update(elapsedMilliseconds: 0);
        var roster = new Roster();
        roster.Select(id: "survivor-03");
        CampRosterView view = roster.Build(copy: copy, readback: solo.ReadRunRender().ShouldNotBeNull(), epoch: epoch,
                survivor: Owner, result: null, inFlight: null, now: 0);
        CampRosterDetail detail = view.Detail.ShouldNotBeNull();
        (detail.Name, detail.Status, detail.Activity).ShouldBe(expected: ("Survivor 3",
                "Job: Unassigned · At the main building", "Idle at the fireside"));
        detail.Jobs.Take(count: 3).Select(selector: job => (job.Text, job.Enabled, job.Requirement, job.Note))
                .ShouldBe(expected:
                [
                    ("Unassigned · Current job", false, "No tool required", null),
                    ("Gatherer · 8 money", true, "No tool required", null),
                    ("Hunter · 15 money", false, "Needs a usable bow and arrows",
                        "Need 15 carried money; you carry 8."),
                ]);
        CampWindowTerms terms = Roster.Job(view: view, role: "gatherer").ShouldNotBeNull();
        terms.Request.GetRawText().ShouldBe(expected: """{"Survivor":"survivor-03","Role":"gatherer","Price":8}""");
        Roster.Job(view: view, role: "hunter").ShouldBeNull();
        Model model = OpenModel(epoch: epoch, tab: CampWindowTab.People);
        model.Requests.Track(tab: CampWindowTab.People, terms: terms, receipt: solo.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: 0, now: 10).ShouldNotBeNull().Accepted.ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        CampRosterView after = roster.Build(copy: copy, readback: solo.ReadRunRender().ShouldNotBeNull(), epoch: epoch,
                survivor: Owner, result: model.Requests.Result(tab: CampWindowTab.People, now: 10), inFlight: null,
                now: 10);
        CampRosterGroup gatherers = after.Groups.Single(predicate: group => StringComparer.Ordinal.Equals(
                x: group.Key, y: "gatherer"));
        (gatherers.Heading, gatherers.Rows.Single().Id).ShouldBe(expected: ("Gatherers · 1", "survivor-03"));
        after.Detail.ShouldNotBeNull().Reason.ShouldNotBeNull().ShouldStartWith(
                expected: "Survivor 3: job set to Gatherer.");
        after.FeedbackId.ShouldBe(expected: "camp.success.job");
    }

    /// <summary>
    /// UA-8: six groups in fixed order; zero-count job groups keep their heading; controlled only in the sixth.
    /// </summary>
    [Fact]
    public void PeopleRoster_Groups_ListFiveJobsAndControlled()
    {
        FoundationRunReadback readback = PeopleReadback(people:
        [
            Person(id: "survivor-01", ordinal: 1, role: "gatherer", slot: 2), Person(id: "survivor-02", ordinal: 2),
            Person(id: "survivor-03", ordinal: 3, role: "hunter", activity: "Hunting"),
        ]);
        CampRosterView view = new Roster().Build(copy: English(), readback: readback, epoch: BaseEpoch(),
                survivor: Owner, result: null, inFlight: null, now: 0);
        view.Groups.Select(selector: group => (group.Key, group.Heading, group.Rows.Length)).ShouldBe(expected:
        [
            ("unassigned", "Unassigned · 1", 1), ("gatherer", "Gatherers · 0", 0), ("hunter", "Hunters · 1", 1),
            ("melee-warrior", "Melee warriors · 0", 0), ("warrior-archer", "Warrior archers · 0", 0),
            ("controlled", "Controlled by players · 1", 1),
        ]);
        CampRosterRow controlled = view.Groups[5].Rows.Single();
        (controlled.Id, controlled.Activity).ShouldBe(expected: ("survivor-01", "Controlled by P2"));
        (view.Empty.ShouldNotBeNull().Heading, view.Empty.Body).ShouldBe(expected: ("No survivor selected.",
                "Select a survivor to see their job, activity and job prices."));
    }

    /// <summary>
    /// UA-8, Pitfall 8: 100 survivors sort by invariant-culture label, then ordinal ID, whatever the input order; the
    /// selection is kept by ID, and a selected survivor who leaves shows the access line with the remembered label.
    /// </summary>
    [Fact]
    public void PeopleRoster_Order_NameThenStableId()
    {
        FoundationCampCopy copy = English();
        object[] people = [.. Enumerable.Range(start: 1, count: 100).Select(selector: ordinal => Person(
                id: RunPopulation.SurvivorId(ordinal: ordinal), ordinal: ordinal))];
        string[] expected = [.. Enumerable.Range(start: 1, count: 100).Select(selector: ordinal => (label: copy
                .SurvivorName(ordinal: ordinal), id: RunPopulation.SurvivorId(ordinal: ordinal))).Order(
                        comparer: Comparer<(string label, string id)>.Create(comparison: (left, right) =>
                                CampRosterWording.Order(left: left,
                                        right: right))).Select(selector: entry => entry.id)];
        var roster = new Roster();
        roster.Select(id: "survivor-05");
        foreach (object[] input in new[] { people, [.. Enumerable.Reverse(source: people)], Shuffled(rows: people) })
        {
            CampRosterView view = roster.Build(copy: copy, readback: PeopleReadback(people: input), epoch: BaseEpoch(),
                    survivor: Owner, result: null, inFlight: null, now: 0);
            view.Groups[0].Rows.Select(selector: row => row.Id).ShouldBe(expected: expected);
            view.Detail.ShouldNotBeNull().Id.ShouldBe(expected: "survivor-05");
            Row(view: view, id: "survivor-100").Label.ShouldBe(expected: "Survivor 100");
        }

        CampRosterView gone = roster.Build(copy: copy, readback: PeopleReadback(people: [.. people.Where(
                predicate: (_, index) => index != 4)]), epoch: BaseEpoch(), survivor: Owner, result: null,
                inFlight: null, now: 0);
        (gone.Detail, gone.Empty.ShouldNotBeNull().Heading, roster.Selected).ShouldBe(expected: (null,
                "Survivor 5 is no longer in the camp. Choose another survivor.", null));
    }

    /// <summary>
    /// B-15, UIC-14: the header shows the host's blocking rule (fireside above its limit in emphasis, tier 2 and 3
    /// limits, population) or the eligible note; an unknown status disables Buy recruit; missing data fails closed.
    /// </summary>
    [Fact]
    public void PeopleHeader_Status_ShowsBlockingReason()
    {
        FoundationCampCopy copy = English();
        CampRosterHeader Head(string status, long? fireside, long limit, long population = 8, long cap = 100,
                bool recruit = true)
        {
            return new Roster().Build(copy: copy, readback: PeopleReadback(people: [Person(id: "survivor-02",
                    ordinal: 2)], recruit: recruit ? status : null, fireside: fireside, limit: limit,
                    population: population, cap: cap), epoch: BaseEpoch(), survivor: Owner, result: null,
                    inFlight: null, now: 0).Header;
        }

        CampRosterHeader over = Head(status: "FiresideFull", fireside: 9, limit: 8);
        string full9 = "Fireside full (9 / 8). Complete a main building upgrade or give a survivor a job "
                + "to free a place.";
        (CampOldFireLabel.Over(header: over), over.RecruitEnabled, CampOldFireLabel.Text(header: over), over.Reason)
                .ShouldBe(expected: (true, false, "Fireside 9 / 8", full9));
        CampOldFireLabel.Text(header: Head(status: "Accepted", fireside: 11, limit: 12))
                .ShouldBe(expected: "Fireside 11 / 12");
        CampOldFireLabel.Over(header: Head(status: "FiresideFull", fireside: 16, limit: 16)).ShouldBeFalse();
        CampRosterHeader full = Head(status: "PopulationLimit", fireside: 3, limit: 8, population: 100, cap: 100);
        (full.Population, full.Reason).ShouldBe(expected: ("Population 100 / 100",
                "Camp population limit reached (100 / 100)."));
        CampRosterHeader eligible = Head(status: "Accepted", fireside: 7, limit: 8);
        (eligible.RecruitEnabled, eligible.Reason).ShouldBe(expected: (true,
                "Recruits arrive unassigned with a shirt, trousers and boots."));
        CampRosterHeader unknown = Head(status: "Rejected", fireside: 7, limit: 8);
        (unknown.RecruitEnabled, unknown.Reason).ShouldBe(expected: (false,
                "Camp unavailable. Reopen it to try again."));
        Should.Throw<InvalidDataException>(actual: () => Head(status: "Accepted", fireside: null, limit: 8))
                .Message.ShouldStartWith(expected: "CAMP_ROSTER_SCOPE");
        Should.Throw<InvalidDataException>(actual: () => Head(status: "Accepted", fireside: 7, limit: 8,
                recruit: false)).Message.ShouldStartWith(expected: "CAMP_ROSTER_SCOPE");
    }

    /// <summary>
    /// D-08, UIC-13: a controlled survivor and an away survivor keep every price and requirement visible with every
    /// button disabled and the live reason; the away survivor's buttons enable again once it is back.
    /// </summary>
    [Fact]
    public void PeopleDetail_AwayOrControlled_DisablesJobsWithLiveReason()
    {
        FoundationCampCopy copy = English();
        (FoundationCoordinator solo, FoundationSession session, long _) = OpenSolo();
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        solo.Update(elapsedMilliseconds: 0);
        var roster = new Roster();
        roster.Select(id: Owner);
        CampRosterDetail owner = Detail(roster: roster, solo: solo, copy: copy);
        (owner.Status, owner.Reason).ShouldBe(expected: ("Controlled by P1",
                "Controlled by P1. Player-controlled survivors cannot change jobs."));
        owner.Jobs.ShouldAllBe(elementPredicate: job => !job.Enabled && job.Note == null);
        roster.Select(id: "survivor-03");
        long home = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-03").PositionSubunits;
        CampRecruitTests.Place(session: session, id: "survivor-03", position: home + 6000);
        solo.Update(elapsedMilliseconds: 0);
        CampRosterDetail away = Detail(roster: roster, solo: solo, copy: copy);
        (away.Status, away.Reason).ShouldBe(expected: ("Job: Unassigned · Away",
                "Survivor 3 must return to the main building to change jobs."));
        away.Jobs.Select(selector: job => (job.Text, job.Enabled, job.Requirement)).Skip(count: 1).ShouldBe(expected:
        [
            ("Gatherer · 8 money", false, "No tool required"), ("Hunter · 15 money", false,
                "Needs a usable bow and arrows"), ("Melee warrior · 15 money", false,
                "Needs a usable one-handed melee weapon"), ("Warrior archer · 15 money", false,
                "Needs a usable bow and arrows"),
        ]);
        CampRecruitTests.Place(session: session, id: "survivor-03", position: home);
        solo.Update(elapsedMilliseconds: 0);
        CampRosterDetail back = Detail(roster: roster, solo: solo, copy: copy);
        (back.Reason, back.Jobs[1].Enabled, back.Jobs[2].Enabled).ShouldBe(expected: (null, true, true));
    }

    /// <summary>
    /// Per-row blocks sit next to their button (the fireside note names the survivor), a survivor waiting for
    /// equipment shows the waiting detail, and a survivor without job rows yet shows the opening line without failing.
    /// </summary>
    [Fact]
    public void PeopleDetail_RowStatus_ExplainsEachJob()
    {
        FoundationCampCopy copy = English();
        FoundationRunReadback readback = PeopleReadback(people:
        [
            Person(id: "survivor-04", ordinal: 4, role: "gatherer"),
            Person(id: "survivor-05", ordinal: 5, role: "hunter", activity: "WaitingForEquipment"),
            Person(id: "survivor-06", ordinal: 6),
        ], fireside: 8, limit: 8, roles:
        [
            RoleRow(survivor: "survivor-04", role: "unassigned", price: 5, status: "FiresideFull"),
            RoleRow(survivor: "survivor-04", role: "gatherer", price: 0, status: "NotEligible"),
            RoleRow(survivor: "survivor-05", role: "hunter", price: 0, status: "NotEligible"),
            RoleRow(survivor: "survivor-05", role: "gatherer", price: 8, status: "Accepted"),
        ]);
        var roster = new Roster();
        roster.Select(id: "survivor-04");
        CampRosterDetail gatherer = roster.Build(copy: copy, readback: readback, epoch: BaseEpoch(), survivor: Owner,
                result: null, inFlight: null, now: 0).Detail.ShouldNotBeNull();
        string note = "Fireside full (8 / 8). Unassigning Survivor 4 would exceed the fireside places.";
        (gatherer.Jobs[0].Text, gatherer.Jobs[0].Enabled, gatherer.Jobs[0].Note).ShouldBe(expected: (
                "Unassigned · 5 money", false, note));
        roster.Select(id: "survivor-05");
        CampRosterDetail waiting = roster.Build(copy: copy, readback: readback, epoch: BaseEpoch(), survivor: Owner,
                result: null, inFlight: null, now: 0).Detail.ShouldNotBeNull();
        (waiting.Activity, waiting.Reason, waiting.Jobs[1].Enabled).ShouldBe(expected: ("Waiting for equipment",
                "Waiting for equipment: a usable bow and arrows in the stash.", true));
        roster.Select(id: "survivor-06");
        CampRosterDetail opening = roster.Build(copy: copy, readback: readback, epoch: BaseEpoch(), survivor: Owner,
                result: null, inFlight: null, now: 0).Detail.ShouldNotBeNull();
        opening.Reason.ShouldBe(expected: "Opening camp…");
        opening.Jobs.Select(selector: job => (job.Text, job.Enabled)).ShouldBe(expected:
        [
            ("Unassigned · Current job", false), ("Gatherer", false), ("Hunter", false), ("Melee warrior", false),
            ("Warrior archer", false),
        ]);
    }

    /// <summary>
    /// Every committed activity kind maps to its catalog row; gathering names the plant's food, sites are numbered by
    /// distance within kind and side, guarding without a wall is the main refuge, and unresolvable targets fail closed.
    /// </summary>
    [Fact]
    public void PeopleActivity_Kinds_UseCatalogText()
    {
        FoundationCampCopy copy = English();
        object[] sites =
        [
            Site(id: "main", kind: "Main", side: "Center", x: 0),
            Site(id: "right.wall.2", kind: "Wall", side: "Right", x: 40),
            Site(id: "right.wall.1", kind: "Wall", side: "Right", x: 20),
            Site(id: "left.wall.1", kind: "Wall", side: "Left", x: -10),
        ];
        object[] plants = [new { Id = "left.berry.1", Food = "IT-08", X = -5, Stock = 3 }];
        JsonElement world = World(people: [], sites: sites, plants: plants);
        string Text(string activity, string? target = null)
        {
            return CampRosterWording.Activity(copy: copy, person: new CampRosterPerson(id: "survivor-02", ordinal: 2,
                    role: "unassigned", activity: activity, targetId: target, reason: null, atMainBuilding: true,
                    controllerSlot: null), world: world);
        }

        string[] targeted = ["Gathering", "Building", "Repairing", "Guarding"];
        foreach (string kind in FoundationCampProtocol.Activities.Except(second: targeted,
                comparer: StringComparer.Ordinal))
        {
            Text(activity: kind).ShouldBe(expected: copy.Text(id: ActivityRow(kind: kind)), customMessage: kind);
        }

        FoundationCampProtocol.Activities.Length.ShouldBe(expected: 19);
        (string kind, string? target, string text)[] targets =
        [
            ("Gathering", "left.berry.1", "Gathering Berries"), ("Gathering", "IT-10", "Gathering Meat"),
            ("Building", "right.wall.2", "Building Wall 2 (right)"), ("Repairing", "left.wall.1",
                "Repairing Wall 1 (left)"), ("Guarding", null, "Guarding the main refuge"),
            ("Guarding", "main", "Guarding the main refuge"), ("Guarding", "right.wall.1", "Guarding Wall 1 (right)"),
        ];
        foreach ((string kind, string? target, string text) in targets)
        {
            Text(activity: kind, target: target).ShouldBe(expected: text, customMessage: kind);
        }

        (string kind, string? target)[] unresolvable =
        [
            ("Gathering", "nowhere"), ("Gathering", null), ("Building", null), ("Repairing", "gone.site"),
            ("Guarding", "gone.site"),
        ];
        foreach ((string kind, string? target) in unresolvable)
        {
            Should.Throw<InvalidDataException>(actual: () => Text(activity: kind, target: target)).Message
                    .ShouldStartWith(expected: "CAMP_ROSTER_TARGET", customMessage: kind);
        }
    }

    /// <summary>
    /// UA-12: a rejected recruit or job change states the action, the current reason with one full stop and No money
    /// was spent; an unmapped status uses the unavailable reason; a rejection stays until the next interaction.
    /// </summary>
    [Fact]
    public void PeopleRejection_Status_StatesNoMoneySpent()
    {
        FoundationCampCopy copy = English();
        FoundationRunReadback readback = PeopleReadback(people: [Person(id: "survivor-02", ordinal: 2)],
                recruit: "FiresideFull", fireside: 8, limit: 8);
        Model model = OpenModel(epoch: BaseEpoch(), tab: CampWindowTab.People);
        CampWindowOutcome recruit = model.Requests.Track(tab: CampWindowTab.People,
                terms: new CampWindowTerms(kind: "camp-recruit",
                        request: JsonSerializer.SerializeToElement(value: new { Price = 12 }), subject: Owner,
                        quantity: 1, price: 12), receipt: (1, "FiresideFull"), watermark: 0, now: 0)
                .ShouldNotBeNull();
        var roster = new Roster();
        string reason = roster.Build(copy: copy, readback: readback, epoch: BaseEpoch(), survivor: Owner,
                result: recruit, inFlight: null, now: 0).Header.Reason;
        reason.ShouldStartWith(expected: "Recruitment not completed: Fireside full (8 / 8). Complete a main building "
                + "upgrade or give a survivor a job to free a place. No money was spent.");
        reason.ShouldNotContain(expected: "..");
        model.Requests.Result(tab: CampWindowTab.People, now: 600_000).ShouldBe(expected: recruit);
        model.Requests.Dismiss(tab: CampWindowTab.People);
        model.Requests.Result(tab: CampWindowTab.People, now: 600_000).ShouldBeNull();
        roster.Select(id: "survivor-02");
        var job = new CampWindowOutcome(submission: new CampWindowSubmission(sequence: 2, tab: CampWindowTab.People,
                terms: new CampWindowTerms(kind: "camp-role", request: JsonSerializer.SerializeToElement(value: new
                {
                    Survivor = "survivor-02",
                    From = "unassigned",
                    Role = "gatherer",
                    Price = 8,
                }), subject: "survivor-02/gatherer", quantity: 1, price: 8), watermark: 0), status: "Rejected", at: 0);
        CampRosterView view = roster.Build(copy: copy, readback: readback, epoch: BaseEpoch(), survivor: Owner,
                result: job, inFlight: null, now: 0);
        (view.Detail.ShouldNotBeNull().Reason, view.FeedbackId).ShouldBe(expected: ("Job change not completed: "
                + "Camp unavailable. Reopen it to try again. No money was spent.\nOpening camp…",
                "camp.error.not-completed"));
    }

    /// <summary>
    /// The job table follows jobs.json order and requirements, and every roster row formats in both catalogs.
    /// </summary>
    [Fact]
    public void CampRoles_PackagedJobs_MatchRequirementTable()
    {
        using var jobs = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/jobs.json")));
        JsonElement[] roles = [.. jobs.RootElement.GetProperty(propertyName: "roles").EnumerateArray()];
        Roster.Roles.Select(selector: role => role.Id).ShouldBe(expected: roles.Select(selector: role =>
                role.GetProperty(propertyName: "roleId").GetString()));
        foreach ((CampRosterRole role, JsonElement config) in Roster.Roles.Zip(second: roles))
        {
            string[] items = [.. config.GetProperty(propertyName: "requiredItems").EnumerateArray().Select(
                    selector: item => item.GetString() ?? "")];
            string expected = items.Length == 0 ? "camp.people.requirement.none" : items.Contains(value: "IT-07")
                    ? "camp.people.requirement.bow" : items.All(predicate: item => item is "IT-03" or "IT-04"
                            or "IT-05" or "IT-06") ? "camp.people.requirement.melee" : "unmapped";
            role.Requirement.ShouldBe(expected: expected, customMessage: role.Id);
        }

        Resolves(ids: Roster.CopyIds);
    }

    /// <summary>
    /// E153 (R24): with every stash food sold through the quote, Food sales lists all three foods at 0 with the
    /// empty heading and body and Berries selected at 0 with every control disabled; People shows all job groups and
    /// the empty detail; disabled Sell and Buy recruit build no request, and the world keeps advancing.
    /// </summary>
    [Fact]
    public void Phase07_E153_EmptyTabsExplainAndStayLive()
    {
        FoundationCampCopy copy = English();
        (FoundationCoordinator solo, FoundationSession session, long epoch) = OpenSolo();
        var quote = new Quote();
        foreach (string sold in new[] { "IT-10", "IT-09", "IT-08" })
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
        empty.Lines.Select(selector: line => line.Stock).ShouldBe(expected: [0, 0, 0]);
        string[] details = ["0 in stash · 1 money each", "0 in stash · 2 money each", "0 in stash · 4 money each"];
        food.Rows.Select(selector: row => row.Detail).ShouldBe(expected: details);
        string body = "Deposit berries, fruit or meat in the stash, then sell them here.";
        (quote.Food, quote.Quantity, food.EmptyHeading, food.EmptyBody, food.Feedback).ShouldBe(expected: ("IT-08", 0,
                "No food in the shared stash.", body, "No Berries in the stash."));
        (food.Decrease.Enabled, food.FieldEnabled, food.Increase.Enabled, food.Max.Enabled, food.SellEnabled)
                .ShouldBe(expected: (false, false, false, false, false));
        var roster = new Roster();
        CampRosterView people = roster.Build(copy: copy, readback: solo.ReadRunRender().ShouldNotBeNull(),
                epoch: epoch, survivor: Owner, result: null, inFlight: null, now: 0);
        string[] keys = ["unassigned", "gatherer", "hunter", "melee-warrior", "warrior-archer", "controlled"];
        people.Groups.Select(selector: group => group.Key).ShouldBe(expected: keys);
        people.Groups.Where(predicate: group => group.Rows.IsEmpty).ShouldAllBe(elementPredicate: group =>
                group.Heading.EndsWith(value: " · 0", comparisonType: StringComparison.Ordinal));
        (people.Empty.ShouldNotBeNull().Heading, people.Empty.Body).ShouldBe(expected: ("No survivor selected.",
                "Select a survivor to see their job, activity and job prices."));
        long revision = session.Snapshot.Revision;
        (quote.Terms(stock: empty), Roster.Recruit(view: people)).ShouldBe(expected: (null, null));
        session.Snapshot.Revision.ShouldBe(expected: revision);
        long elapsed = Elapsed(coordinator: solo);
        solo.Update(elapsedMilliseconds: 500);
        _ = quote.Views.Build(copy: copy, stock: CampQuoteReader.Read(readback: solo.ReadRunRender(), epoch: epoch)
                .ShouldNotBeNull(), result: null, inFlight: null, now: 500);
        _ = roster.Build(copy: copy, readback: solo.ReadRunRender().ShouldNotBeNull(), epoch: epoch, survivor: Owner,
                result: null, inFlight: null, now: 500);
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
        FoundationCampCopy copy = English();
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
        var roster = new Roster();
        roster.Select(id: "survivor-02");
        FoundationRunReadback readback = PeopleReadback(people: [Person(id: "survivor-02", ordinal: 2)],
                roles: [RoleRow(survivor: "survivor-02", role: "gatherer", price: 0, status: "Accepted")]);
        Roster.Job(view: roster.Build(copy: copy, readback: readback, epoch: BaseEpoch(), survivor: Owner,
                result: null, inFlight: null, now: 0), role: "gatherer").ShouldNotBeNull().Request
                .GetProperty(propertyName: "Survivor").GetString().ShouldBe(expected: "survivor-02");
        var quote = new Quote();
        quote.Observe(stock: Seeded(money: 0, berries: 10, fruit: 0, meat: 0));
        foreach ((string typed, string kept, bool valid) in new[]
        {
            ("\uFF11", "", false), ("\u0663", "", false), ("+3", "3", true), (" 3", "3", true),
            ("99999999999", "999999999", false),
        })
        {
            (quote.Type(text: typed), !quote.Invalid).ShouldBe(expected: (kept, valid), customMessage: typed);
        }

        FoundationCampCopy expanded = Expanded();
        roster.Build(copy: expanded, readback: readback, epoch: BaseEpoch(), survivor: Owner, result: null,
                inFlight: null, now: 0).Header.Recruit.ShouldBe(expected: expanded.Format(id: "camp.people.recruit",
                        arguments: [CampCopyArgument.Integer(name: "price", value: 12)]));
        quote.Restore();
        CampQuoteStock stock = Seeded(money: 0, berries: 10, fruit: 0, meat: 0);
        CampCopyArgument[] sale =
        [
            CampCopyArgument.Integer(name: "count", value: 3),
            CampCopyArgument.Label(name: "food", value: expanded.Text(id: "item.IT-08.name")),
            CampCopyArgument.Integer(name: "proceeds", value: 3),
        ];
        quote.Views.Build(copy: expanded, stock: stock, result: null, inFlight: null, now: 0).Sell.ShouldBe(
                expected: expanded.Format(id: "camp.food.sell", arguments: sale));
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
            CampCopyArgument[] arguments = [.. Arguments(row: row)];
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
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        CampRecruitTests.AtCamp(session: session);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo, session, solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>Opens a camp window model at the main building on the given tab.</summary>
    internal static Model OpenModel(long epoch, CampWindowTab tab)
    {
        var model = new Model();
        _ = model.Observe(signal: new CampWindowSignal(epoch: epoch, atMainBuilding: true), epoch: epoch,
                connected: true);
        model.Show(epoch: epoch);
        _ = model.Select(tab: tab);
        return model;
    }

    private const string Owner = "survivor-01";

    private static readonly Lazy<FoundationRunReadback> _base = new(valueFactory: () =>
            OpenSolo().solo.ReadRunRender().ShouldNotBeNull());

    private static byte[] Catalog(string name)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text", path3: name));
    }

    private static IEnumerable<CampCopyArgument> Arguments(JsonElement row)
    {
        if (!row.TryGetProperty(propertyName: "placeholders", value: out JsonElement placeholders))
        {
            yield break;
        }

        foreach (JsonProperty placeholder in placeholders.EnumerateObject())
        {
            yield return placeholder.Value.GetString() switch
            {
                "integer" => CampCopyArgument.Integer(name: placeholder.Name, value: 12),
                "text" => CampCopyArgument.Label(name: placeholder.Name, value: "Berries"),
                "nonnegative-number" => CampCopyArgument.Number(name: placeholder.Name, value: 1.5),
                _ => CampCopyArgument.Countdown(name: placeholder.Name, milliseconds: 61_000),
            };
        }
    }

    private static int Sales(FoundationSession session)
    {
        return CampSaleTests.Events(session: session).Count(predicate: item =>
                item.Kind == CampEventKind.SaleProceeds);
    }

    private static CampWindowTerms Terms(string food)
    {
        return new CampWindowTerms(kind: "camp-sell", request: JsonSerializer.SerializeToElement(value: new
        {
            Food = food,
            Quantity = 1,
            UnitPrice = 1,
        }), subject: food, quantity: 1, price: 1);
    }

    /// <summary>
    /// Builds a seeded at-main-building camp scope with 07-05's field names and reads it as a quote stock.
    /// </summary>
    private static CampQuoteStock Seeded(long money, int berries, int fruit, int meat, string fruitStatus = "Accepted")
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
        return CampQuoteReader.Read(readback: new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.SetItem(key: Model.CampScope, value: view), feedback: null), epoch: 1)
                .ShouldNotBeNull();
    }

    private static FoundationRunReadback Base()
    {
        return _base.Value;
    }

    private static long BaseEpoch()
    {
        return Base().Views["status"].Epoch;
    }

    private static long Elapsed(FoundationCoordinator coordinator)
    {
        return coordinator.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetProperty(
                propertyName: "Elapsed").GetInt64();
    }

    private static CampRosterRow Row(CampRosterView view, string id)
    {
        return view.Groups.SelectMany(selector: group => group.Rows).Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }

    private static CampRosterDetail Detail(Roster roster, FoundationCoordinator solo, FoundationCampCopy copy)
    {
        return roster.Build(copy: copy, readback: solo.ReadRunRender().ShouldNotBeNull(),
                epoch: solo.LocalRunControl.ShouldNotBeNull().generation, survivor: Owner, result: null,
                inFlight: null, now: 0).Detail.ShouldNotBeNull();
    }

    private static object[] Shuffled(object[] rows)
    {
        var random = new Random(Seed: 7018);
        return [.. rows.OrderBy(keySelector: _ => random.Next())];
    }

    private static string ActivityRow(string kind)
    {
        return "camp.activity." + kind switch
        {
            "Idle" => "idle",
            "Returning" => "returning",
            "Depositing" => "depositing",
            "WaitingForEquipment" => "waiting-equipment",
            "CollectingEquipment" => "collecting-equipment",
            "RestockingFood" => "restocking-food",
            "RestockingArrows" => "restocking-arrows",
            "Eating" => "eating",
            "Hunting" => "hunting",
            "Delivering" => "delivering",
            "Hauling" => "hauling",
            "Clearing" => "clearing",
            "Fleeing" => "fleeing",
            "Defending" => "defending",
            "Retreating" => "retreating",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }

    /// <summary>Builds one public People row with 07-05's exact field names.</summary>
    private static object Person(string id, long ordinal, string role = "unassigned", string activity = "Idle",
            string? target = null, int? slot = null)
    {
        return new
        {
            Id = id,
            Ordinal = ordinal,
            Role = role,
            Activity = activity,
            TargetId = target,
            Reason = (string?)null,
            AtMainBuilding = true,
            ControllerSlot = slot,
        };
    }

    private static object RoleRow(string survivor, string role, int price, string status)
    {
        return new { Kind = "camp-role", TargetId = survivor + "/" + role, Price = price, Status = status };
    }

    private static object Site(string id, string kind, string side, long x)
    {
        return new
        {
            Id = id,
            Kind = kind,
            Side = side,
            X = x,
            Tier = 1,
            State = "Completed",
            Health = (decimal?)null,
            Maximum = (decimal?)null,
            Order = (string?)null,
            OrderTier = (int?)null,
            WorkDone = (decimal?)null,
            WorkTotal = (decimal?)null,
            Workers = 0,
            Waiting = (string?)null,
        };
    }

    private static JsonElement World(object[] people, object[]? sites = null, object[]? plants = null)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            People = people,
            Sites = sites ?? [],
            Plants = plants ?? [],
            CampEvents = Array.Empty<object>(),
        });
    }

    /// <summary>
    /// Builds a seeded readback for the People model: the base solo status scope (carried money) and a seeded camp
    /// scope of the same epoch with 07-05's field names, over a seeded public world.
    /// </summary>
    private static FoundationRunReadback PeopleReadback(object[] people, string? recruit = "Accepted",
            long? fireside = 7, long limit = 8, long population = 8, long cap = 100, object[]? roles = null)
    {
        FoundationRunReadback readback = Base();
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = true,
            StashMoney = 0,
            Foods = Quote.Foods.Select(selector: food => new { DefinitionId = food.Food, Stock = 0 }),
            Fireside = fireside,
            FiresideLimit = limit,
            Population = population,
            PopulationCap = cap,
        });
        object[] recruitRow = recruit is null ? [] : [new { Kind = "camp-recruit", TargetId = (string?)null,
            Price = 12, Status = recruit }];
        ImmutableArray<JsonElement> rows = [.. recruitRow.Concat(second: roles ?? []).Select(selector: row =>
                JsonSerializer.SerializeToElement(value: row))];
        var camp = new FoundationRunView(revision: 1, epoch: BaseEpoch(), token: 0, header: header, rows: rows);
        return new FoundationRunReadback(roster: readback.Roster, world: World(people: people),
                views: readback.Views.SetItem(key: Model.CampScope, value: camp), feedback: null);
    }
}
