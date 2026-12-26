using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Host = KingdomZombies.Verification.Tests.CampPeopleHost;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the People tab on its job list (specification 17.9, People tab): one press changes one job at the visible
/// price on the real host, and the header, the picks and the answers follow the host. The tests on hand-made camps
/// here and in the other classes whose names start with CampPeople stand on
/// <see cref="PeopleFixture_HandMadeRows_MatchTheHost"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeopleTabTests
{
    /// <summary>
    /// Tracer (D5): a press on plus gives the job to the first unemployed survivor at exactly the shown price, the
    /// host takes the money once, and the list shows the change and names who moved. A dearer job is dead and says
    /// its price. A press on minus makes the same survivor unemployed again for 0 and with no money left. A press
    /// changes neither the selected row nor the selected person.
    /// </summary>
    [Fact]
    public void PeopleJob_VisiblePrice_ChangesJobOnce()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = CampTabTests.OpenSolo();
        int price = Fixture.Price(role: "gatherer");
        _ = CampRecruitTests.Fund(session: session, amount: price);
        solo.Update(elapsedMilliseconds: 0);
        var roster = new Roster();
        CampRosterView view = Host.Live(roster: roster, solo: solo, epoch: epoch);
        string[] jobs = [.. Roster.Roles.Select(selector: role => role.Id).Where(predicate: id =>
                !Reader.Same(left: id, right: Roster.Unemployed))];
        view.Board.Rows.Select(selector: row => row.Id).ShouldBe(expected: ["unassigned", .. jobs, "controlled"]);
        Ids(view: view).ShouldBe(expected: ["survivor-02", "survivor-03", "survivor-04", "survivor-05",
            "survivor-06"]);
        CampJobRow gatherer = Fixture.Row(view: view, id: "gatherer");
        string terms = Fixture.Line(id: "camp.people.job-note", arguments: ("price", price));
        (gatherer.PlusEnabled, gatherer.PlusHint, gatherer.Plus, gatherer.PlusPrice).ShouldBe(expected: (true,
                Fixture.Line(id: "camp.people.job-plus"), "survivor-02", price));
        (gatherer.Terms, gatherer.Note, gatherer.NoteId).ShouldBe(expected: (terms, terms, "camp.people.job-note"));
        CampJobRow hunter = Fixture.Row(view: view, id: "hunter");
        string dear = Fixture.Line(id: "camp.people.plus-blocked.money",
                arguments: [("price", Fixture.Price(role: "hunter")), ("money", price)]);
        (hunter.PlusEnabled, hunter.PlusHint, hunter.Note, hunter.NoteId).ShouldBe(expected: (false, dear, dear,
                "camp.people.plus-blocked.money"));
        Roster.Job(view: view, row: "hunter", plus: true).ShouldBeNull();
        CampWindowTerms give = Roster.Job(view: view, row: "gatherer", plus: true).ShouldNotBeNull();
        (give.Kind, give.Request.GetRawText()).ShouldBe(expected: ("camp-role",
                Request(from: "unassigned", role: "gatherer", price: 8)));
        CampRosterView after = Press(solo: solo, epoch: epoch, roster: roster, terms: give, now: 10);
        string answer = Fixture.Line(id: "camp.success.job", arguments: [("name", Fixture.Name(ordinal: 2)),
            ("role", Fixture.RowName(id: "gatherer"))]);
        (after.Board.Result, after.Board.ResultId, after.FeedbackId).ShouldBe(expected: (answer, "camp.success.job",
                "camp.success.job"));
        after.Header.Reason.ShouldStartWith(expected: answer + "\n");
        after.Header.Money.ShouldBe(expected: Fixture.Line(id: "camp.people.money", arguments: ("money", 0)));
        Fixture.Row(view: after, id: "gatherer").Count.ShouldBe(expected: 1);
        Ids(view: after).ShouldBe(expected: ["survivor-03", "survivor-04", "survivor-05", "survivor-06"]);
        (roster.Row, roster.Selected).ShouldBe(expected: ("unassigned", null));
        TakeBack(solo: solo, epoch: epoch, roster: roster);
        CampSaleTests.Events(session: session).Count(predicate: item => item.Kind == CampEventKind.Payment)
                .ShouldBe(expected: 1);
    }

    /// <summary>
    /// The guard of the fixture: a real packaged camp in which 11 money pays some jobs and not others, one survivor
    /// has a paid job and no sawmill and no workshop stands, and the same camp made by hand. The hand-made People,
    /// Works, camp-role and recruit rows are the rows of the host, member for member; the Sites row and the scope
    /// header have its members in its order; all of them pass the wire checks of a guest; and the job list is the
    /// same for both camps.
    /// </summary>
    [Fact]
    public void PeopleFixture_HandMadeRows_MatchTheHost()
    {
        (FoundationRunReadback real, long epoch) = Host.Packaged(money: 11, gatherer: "survivor-03");
        JsonElement world = real.World.ShouldNotBeNull();
        FoundationRunView scope = real.Views[Model.CampScope];
        JsonElement made = Host.Copied(world: world);
        foreach (string name in new[] { "People", "Works" })
        {
            Raw(rows: Reader.Collection(world: made, name: name)).ShouldBe(expected: Raw(rows: Reader.Collection(
                    world: world, name: name)), customMessage: name);
        }

        Reader.Collection(world: made, name: "Works").Length.ShouldBeGreaterThanOrEqualTo(expected: 4);
        Members(row: Reader.Collection(world: made, name: "Sites")[0]).ShouldBe(expected: Members(
                row: Reader.Collection(world: world, name: "Sites")[0]));
        string[] full = CampPeopleChecks.Full(world: made);
        full.ShouldBe(expected: ["lumberjack", "workshop-master"]);
        ImmutableArray<JsonElement> roles = Fixture.HostRows(world: made, money: 11, full: full);
        Raw(rows: roles).ShouldBe(expected: Raw(rows: Offers(view: scope, kind: "camp-role")));
        roles.Select(selector: row => Reader.Text(row: row, name: "Status")).Distinct(
                comparer: StringComparer.Ordinal).ShouldBe(expected:
                ["Controlled", "NotEligible", "Accepted", "InsufficientMoney", "JobFull"], ignoreOrder: true);
        JsonElement header = Fixture.Header(population: 6, places: 6, tools: Fixture.Tools(stocks: [.. scope.Header
                .GetProperty(propertyName: "Tools").EnumerateArray().Select(selector: row => (
                        Reader.Text(row: row, name: "Role"), row.GetProperty(propertyName: "Stock").GetInt64()))]));
        Members(row: header).ShouldBe(expected: Members(row: scope.Header));
        foreach (string name in new[] { "Tools", "Population", "PopulationCap" })
        {
            header.GetProperty(propertyName: name).GetRawText().ShouldBe(expected: scope.Header.GetProperty(
                    propertyName: name).GetRawText(), customMessage: name);
        }

        FoundationRunReadback hand = Fixture.Readback(world: made, money: 11, roles: roles,
                recruit: "PopulationLimit", header: header);
        FoundationRunView camp = hand.Views[Model.CampScope];
        Raw(rows: Offers(view: camp, kind: "camp-recruit")).ShouldBe(expected: Raw(rows: Offers(view: scope,
                kind: "camp-recruit")));
        Wired(world: made, camp: camp);
        CampRosterView mine = Fixture.View(roster: new Roster(), readback: hand);
        CampRosterView host = new Roster().Build(copy: Fixture.English, readback: real, epoch: epoch, survivor: Owner,
                result: null, inFlight: null, now: 0);
        mine.Board.Rows.ShouldBe(expected: host.Board.Rows);
        mine.Header.ShouldBe(expected: host.Header);
        (Fixture.Row(view: mine, id: "lumberjack").Limit, Fixture.Row(view: mine, id: "workshop-master").Limit)
                .ShouldBe(expected: (0, 0));
        Standing();
    }

    /// <summary>
    /// A real recruit at the visible carried-money price: the header shows price, people, places and money, then
    /// names the recruit and says that the camp is full. The recruit is highlighted in the list of the unemployed
    /// for 2 s from when it is first seen, and nobody gets selected. With one money short the button is dead and the
    /// header names the price and the money.
    /// </summary>
    [Fact]
    public void PeopleRecruit_VisiblePrice_RecruitsAndNamesSurvivor()
    {
        (FoundationCoordinator solo, FoundationSession _, long epoch) = Host.Roomy(money: Fixture.RecruitPrice);
        var roster = new Roster();
        CampRosterView view = Host.Live(roster: roster, solo: solo, epoch: epoch);
        CampRosterHeader header = view.Header;
        (header.Recruit, header.RecruitEnabled, header.Population, header.Money).ShouldBe(expected: (
                Fixture.Line(id: "camp.people.recruit", arguments: ("price", 12)), true,
                Fixture.Line(id: "camp.people.population", arguments: [("population", 7), ("places", 8)]),
                Fixture.Line(id: "camp.people.money", arguments: ("money", 12))));
        (header.Reason, header.ReasonId).ShouldBe(expected: (Fixture.Line(id: "camp.people.recruit-note"),
                "camp.people.recruit-note"));
        CampWindowTerms terms = Roster.Recruit(view: view).ShouldNotBeNull();
        (terms.Kind, terms.Request.GetRawText()).ShouldBe(expected: ("camp-recruit",
                JsonSerializer.Serialize(value: new { Price = 12 })));
        CampRosterView recruited = Press(solo: solo, epoch: epoch, roster: roster, terms: terms, now: 100);
        recruited.Header.Reason.ShouldBe(expected: Fixture.Line(id: "camp.success.recruit",
                arguments: ("name", Fixture.Name(ordinal: 8))) + "\n" + Fixture.Line(
                        id: "camp.people.recruit-blocked.population", arguments: [("population", 8), ("places", 8)]));
        (recruited.Header.RecruitEnabled, recruited.FeedbackId, roster.Selected).ShouldBe(expected: (false,
                "camp.success.recruit", null));
        Roster.Recruit(view: recruited).ShouldBeNull();
        recruited.Board.People.Where(predicate: person => person.Highlighted).Select(selector: person => person.Id)
                .ShouldBe(expected: ["survivor-08"]);
        foreach ((long now, bool lit) in new[] { (2099L, true), (2100L, false) })
        {
            Host.Live(roster: roster, solo: solo, epoch: epoch, now: now).Board.People.Single(predicate: person =>
                    Reader.Same(left: person.Id, right: "survivor-08")).Highlighted.ShouldBe(expected: lit);
        }

        (FoundationCoordinator poor, FoundationSession _, long poorEpoch) = Host.Roomy(money: 11);
        CampRosterView shy = Host.Live(roster: new Roster(), solo: poor, epoch: poorEpoch);
        (shy.Header.RecruitEnabled, shy.Header.Reason, shy.Header.ReasonId).ShouldBe(expected: (false,
                Fixture.Line(id: "camp.people.recruit-blocked.money", arguments: [("price", 12), ("money", 11)]),
                "camp.people.recruit-blocked.money"));
        Roster.Recruit(view: shy).ShouldBeNull();
    }

    /// <summary>
    /// C1 and U-14 on the real host: a job change does not ask where the survivor is. The first listed unemployed
    /// survivor stands far from the main building, the list stays the same and still picks that survivor, and the
    /// host accepts the change. The owner is a gatherer that a player controls: the row of the players names its job
    /// and its player, and no row picks it for plus or minus.
    /// </summary>
    [Fact]
    public void PeoplePick_AwayOrControlled_PicksByListNotByPlace()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = CampTabTests.OpenSolo();
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: Owner);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        solo.Update(elapsedMilliseconds: 0);
        var roster = new Roster();
        CampRosterView home = Host.Live(roster: roster, solo: solo, epoch: epoch);
        home.Board.Rows.ShouldAllBe(elementPredicate: row => !Reader.Same(left: row.Plus, right: Owner)
                && !Reader.Same(left: row.Minus, right: Owner));
        CampJobRow gatherer = Fixture.Row(view: home, id: "gatherer");
        (gatherer.PlusEnabled, gatherer.Plus, gatherer.MinusEnabled).ShouldBe(expected: (true, "survivor-02", false));
        roster.SelectRow(id: "controlled");
        CampRosterRow player = Host.Live(roster: roster, solo: solo, epoch: epoch).Board.People.Single();
        (player.Id, player.Activity).ShouldBe(expected: (Owner, Fixture.Line(id: "camp.people.person-controlled",
                arguments: [("role", Fixture.RowName(id: "gatherer")), ("slot", 1)])));
        roster.SelectRow(id: "unassigned");
        long position = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").PositionSubunits;
        CampRecruitTests.Place(session: session, id: "survivor-02", position: position + 6000);
        solo.Update(elapsedMilliseconds: 0);
        Reader.People(world: solo.ReadRunRender().ShouldNotBeNull().World).Where(predicate: person =>
                !person.AtMainBuilding).Select(selector: person => person.Id).ShouldBe(expected: ["survivor-02"]);
        CampRosterView away = Host.Live(roster: roster, solo: solo, epoch: epoch);
        away.Board.Rows.ShouldBe(expected: home.Board.Rows);
        away.Board.People.ShouldBe(expected: home.Board.People);
        CampWindowTerms terms = Roster.Job(view: away, row: "gatherer", plus: true).ShouldNotBeNull();
        terms.Request.GetRawText().ShouldBe(expected: Request(from: "unassigned", role: "gatherer", price: 8));
        _ = Press(solo: solo, epoch: epoch, roster: roster, terms: terms, now: 10);
        CampRosterView hired = Host.Live(roster: roster, solo: solo, epoch: epoch);
        Fixture.Row(view: hired, id: "gatherer").Minus.ShouldBe(expected: "survivor-02");
        CampRecruitTests.Place(session: session, id: "survivor-02", position: position);
        solo.Update(elapsedMilliseconds: 0);
        Host.Live(roster: roster, solo: solo, epoch: epoch).Board.Rows.ShouldBe(expected: hired.Board.Rows);
    }

    /// <summary>
    /// The header words the status of the recruit row and turns the button off for every status but Accepted; a full
    /// camp closes only the recruit button and never a job. A request in flight says so. No host sends OutOfReach
    /// here, so that case is hand-made only. A scope without the recruit row or without people or places fails
    /// closed.
    /// </summary>
    [Fact]
    public void PeopleHeader_Status_ShowsBlockingReason()
    {
        CampRosterView Head(string? status, JsonElement? header = null, CampWindowSubmission? inFlight = null)
        {
            JsonElement world = Fixture.World(people: [Fixture.Person(id: "survivor-02", ordinal: 2)]);
            return Fixture.View(roster: new Roster(), readback: Fixture.Readback(world: world, money: 9,
                    recruit: status, header: header ?? Fixture.Header(population: 7, places: 6)), inFlight: inFlight);
        }

        (string status, bool enabled, string id, string reason)[] cases =
        [
            ("Accepted", true, "camp.people.recruit-note", Fixture.Line(id: "camp.people.recruit-note")),
            ("PopulationLimit", false, "camp.people.recruit-blocked.population", Fixture.Line(
                    id: "camp.people.recruit-blocked.population", arguments: [("population", 7), ("places", 6)])),
            ("InsufficientMoney", false, "camp.people.recruit-blocked.money", Fixture.Line(
                    id: "camp.people.recruit-blocked.money", arguments: [("price", 12), ("money", 9)])),
            ("OutOfReach", false, "camp.access.main", Fixture.Line(id: "camp.access.main")),
            ("Rejected", false, "camp.error.unavailable", Fixture.Line(id: "camp.error.unavailable")),
        ];
        foreach ((string status, bool enabled, string id, string reason) in cases)
        {
            CampRosterView view = Head(status: status);
            (view.Header.RecruitEnabled, view.Header.ReasonId, view.Header.Reason).ShouldBe(expected: (enabled, id,
                    reason), customMessage: status);
            (Roster.Recruit(view: view) is not null).ShouldBe(expected: enabled, customMessage: status);
            view.Header.Population.ShouldBe(expected: Fixture.Line(id: "camp.people.population",
                    arguments: [("population", 7), ("places", 6)]));
            Fixture.Row(view: view, id: "gatherer").PlusEnabled.ShouldBeTrue(customMessage: status);
        }

        CampRosterHeader waiting = Head(status: "Accepted", inFlight: Fixture.Sent(terms: Roster.Recruit(
                view: Head(status: "Accepted")).ShouldNotBeNull())).Header;
        (waiting.Recruit, waiting.RecruitEnabled).ShouldBe(expected: (Fixture.Line(id: "camp.pending.recruiting"),
                false));
        Closed(build: () => Head(status: null), member: "camp-recruit");
        Closed(build: () => Head(status: "Accepted", header: Scope(member: "Population", json: null)),
                member: "Population");
        Closed(build: () => Head(status: "Accepted", header: Scope(member: "PopulationCap", json: null)),
                member: "PopulationCap");
    }

    /// <summary>
    /// The header member Tools (T-m4l-191): a missing member, another shape, a bad stock, a job named twice and more
    /// than 32 rows fail closed. Null means that the stock is not known: the price line is then the plain price. A
    /// row for a job that the client does not know changes nothing.
    /// </summary>
    [Fact]
    public void PeopleScope_Tools_RefusesMalformedRows()
    {
        CampRosterView Build(string? tools)
        {
            JsonElement world = Fixture.World(people: [Fixture.Person(id: "survivor-02", ordinal: 2)]);
            return Fixture.View(roster: new Roster(), readback: Fixture.Readback(world: world,
                    header: Scope(member: "Tools", json: tools)));
        }

        string Many(int count)
        {
            return JsonSerializer.Serialize(value: Enumerable.Range(start: 1, count: count).Select(
                    selector: index => new { Role = "other-" + index, Stock = index }));
        }

        string?[] malformed =
        [
            null, "{}", "7", "[5]", "[{'Stock':1}]", "[{'Role':'','Stock':1}]", "[{'Role':3,'Stock':1}]",
            "[{'Role':'hunter'}]", "[{'Role':'hunter','Stock':-1}]", "[{'Role':'hunter','Stock':'1'}]",
            "[{'Role':'hunter','Stock':1.5}]", "[{'Role':'hunter','Stock':1},{'Role':'hunter','Stock':1}]",
            Many(count: 33),
        ];
        foreach (string? tools in malformed)
        {
            Closed(build: () => Build(tools: tools), member: "Tools");
        }

        string plain = Fixture.Line(id: "camp.people.job-note", arguments: ("price", 15));
        Fixture.Row(view: Build(tools: "null"), id: "hunter").Terms.ShouldBe(expected: plain);
        Fixture.Row(view: Build(tools: Many(count: 32)), id: "hunter").Terms.ShouldBe(expected: plain);
        CampRosterView known = Build(tools: "[{'Role':'other','Stock':3},{'Role':'hunter','Stock':5}]");
        Fixture.Row(view: known, id: "hunter").Terms.ShouldBe(expected: Fixture.Line(id: "camp.people.job-note.tool",
                arguments: [("price", 15), ("requirement", Fixture.Line(id: "camp.people.requirement-item.bow")),
                    ("stock", 5)]));
        Fixture.Row(view: known, id: "melee-warrior").Terms.ShouldBe(expected: plain);
    }

    /// <summary>
    /// UA-12: a refused recruit and a refused job change name the action and the reason with one full stop, and the
    /// line says that no money was spent. While the camp is still full the refused recruit says so once and not in a
    /// second line too; another reason keeps its own line. A status without words reads as unavailable. The refusal
    /// stays until the next interaction dismisses it.
    /// </summary>
    [Fact]
    public void PeopleRejection_Status_StatesNoMoneySpent()
    {
        JsonElement world = Fixture.World(people: [Fixture.Person(id: "survivor-02", ordinal: 2)]);
        var roster = new Roster();
        CampRosterView open = Fixture.View(roster: roster, readback: Fixture.Readback(world: world));
        FoundationRunReadback full = Fixture.Readback(world: world, recruit: "PopulationLimit",
                header: Fixture.Header(population: 9, places: 8));
        Model model = CampTabTests.OpenModel(epoch: Fixture.Epoch, tab: CampWindowTab.People);
        CampWindowOutcome recruit = model.Requests.Track(tab: CampWindowTab.People,
                terms: Roster.Recruit(view: open).ShouldNotBeNull(), receipt: (1, "PopulationLimit"), watermark: 0,
                now: 0).ShouldNotBeNull();
        CampRosterView refused = Fixture.View(roster: roster, readback: full, result: recruit);
        string blocked = Fixture.Line(id: "camp.people.recruit-blocked.population",
                arguments: [("population", 9), ("places", 8)]);
        refused.Header.Reason.ShouldBe(expected: Refused(action: "camp.action.recruit", reason: blocked));
        refused.Header.Reason.ShouldNotContain(expected: "..");
        (refused.FeedbackId, refused.Board.Result).ShouldBe(expected: ("camp.error.not-completed", null));
        model.Requests.Result(tab: CampWindowTab.People, now: 600_000).ShouldBe(expected: recruit);
        model.Requests.Dismiss(tab: CampWindowTab.People);
        model.Requests.Result(tab: CampWindowTab.People, now: 600_000).ShouldBeNull();
        CampWindowOutcome job = Fixture.Answer(terms: Roster.Job(view: open, row: "gatherer", plus: true)
                .ShouldNotBeNull(), status: "Rejected");
        CampRosterView view = Fixture.View(roster: roster, readback: full, result: job);
        string line = Refused(action: "camp.action.job", reason: Fixture.Line(id: "camp.error.unavailable"));
        (view.Board.Result, view.Board.ResultId, view.FeedbackId).ShouldBe(expected: (line,
                "camp.error.not-completed", "camp.error.not-completed"));
        view.Header.Reason.ShouldBe(expected: line + "\n" + blocked);
        Fixture.Row(view: view, id: "gatherer").PlusEnabled.ShouldBeTrue();
    }

    private const string Owner = CampPeopleFixture.Owner;

    /// <summary>
    /// The second half of the tracer: minus on the gatherer row takes the only holder for 0 money, and the host
    /// accepts it with no money carried.
    /// </summary>
    private static void TakeBack(FoundationCoordinator solo, long epoch, Roster roster)
    {
        roster.SelectRow(id: "gatherer");
        CampRosterView view = Host.Live(roster: roster, solo: solo, epoch: epoch);
        Ids(view: view).ShouldBe(expected: ["survivor-02"]);
        CampJobRow held = Fixture.Row(view: view, id: "gatherer");
        (held.MinusEnabled, held.MinusHint, held.Minus, held.MinusPrice).ShouldBe(expected: (true,
                Fixture.Line(id: "camp.people.job-minus"), "survivor-02", 0));
        CampWindowTerms take = Roster.Job(view: view, row: "gatherer", plus: false).ShouldNotBeNull();
        (take.Kind, take.Request.GetRawText()).ShouldBe(expected: ("camp-role",
                Request(from: "gatherer", role: "unassigned", price: 0)));
        CampRosterView back = Press(solo: solo, epoch: epoch, roster: roster, terms: take, now: 20);
        back.Board.Result.ShouldBe(expected: Fixture.Line(id: "camp.success.job", arguments:
                [("name", Fixture.Name(ordinal: 2)), ("role", Fixture.RowName(id: "unassigned"))]));
        (Fixture.Row(view: back, id: "gatherer").Count, roster.Row, roster.Selected).ShouldBe(expected: (0,
                "gatherer", null));
        roster.SelectRow(id: "unassigned");
        Ids(view: Host.Live(roster: roster, solo: solo, epoch: epoch)).ShouldBe(expected: ["survivor-02", "survivor-03",
            "survivor-04", "survivor-05", "survivor-06"]);
    }

    /// <summary>
    /// Sends the terms of one press to the real host, which must accept them, and builds the next view with the
    /// answer that the request tracker of the window keeps.
    /// </summary>
    private static CampRosterView Press(FoundationCoordinator solo, long epoch, Roster roster, CampWindowTerms terms,
            long now)
    {
        Model model = CampTabTests.OpenModel(epoch: epoch, tab: CampWindowTab.People);
        long watermark = Reader.LastEvent(world: solo.ReadRunRender().ShouldNotBeNull().World);
        CampWindowOutcome answer = model.Requests.Track(tab: CampWindowTab.People, terms: terms,
                receipt: solo.SubmitRunAction(kind: terms.Kind, request: terms.Request), watermark: watermark,
                now: now).ShouldNotBeNull();
        answer.Status.ShouldBe(expected: "Accepted");
        solo.Update(elapsedMilliseconds: 0);
        return Host.Live(roster: roster, solo: solo, epoch: epoch, result: model.Requests.Result(
                tab: CampWindowTab.People, now: now), now: now);
    }

    /// <summary>Runs the wire checks of a guest over the hand-made rows and the hand-made scope.</summary>
    private static void Wired(JsonElement world, FoundationRunView camp)
    {
        foreach (string collection in new[] { "People", "Sites", "Works" })
        {
            foreach (JsonElement row in Reader.Collection(world: world, name: collection))
            {
                Should.NotThrow(action: () => FoundationCampProtocol.ValidateRow(collection: collection, row: row));
            }
        }

        FoundationCampProtocol.ValidCampScope(frame: new FoundationRunFrame { Epoch = camp.Epoch, Rows = camp.Rows },
                body: camp.Header).ShouldBeTrue();
    }

    /// <summary>
    /// Shows that the reader takes the hand-made row of a building that stands, with the worker limit that was set,
    /// and that such a row passes the wire check.
    /// </summary>
    private static void Standing()
    {
        JsonElement world = Fixture.World(people: [], sites: [Fixture.Site(id: "sawmill.1", kind: "Sawmill"),
            Fixture.Site(id: "workshop.1", kind: "Workshop"), Fixture.Site(id: "main", kind: "Main")],
                works: [Fixture.Works(id: "main", kind: "Main", places: 8, alarm: true), Fixture.Works(
                        id: "sawmill.1", kind: "Sawmill", workers: 1, limit: 3), Fixture.Works(id: "workshop.1",
                                kind: "Workshop", limit: 2)]);
        CampWorksReader.Read(world: world, items: null).Select(selector: row => (row.Id, row.Workers,
                row.WorkerLimit, row.Places, row.Alarm)).ShouldBe(expected:
                [
                    ("main", null, null, 8, true), ("sawmill.1", 1, 3, null, null),
                    ("workshop.1", 0, 2, null, null),
                ]);
        foreach (JsonElement row in Reader.Collection(world: world, name: "Works"))
        {
            Should.NotThrow(action: () => FoundationCampProtocol.ValidateRow(collection: "Works", row: row));
        }
    }

    /// <summary>Words a refused action: the reason stands inside the sentence without its own full stop.</summary>
    private static string Refused(string action, string reason)
    {
        reason.ShouldEndWith(expected: ".");
        return Fixture.Line(id: "camp.error.not-completed", arguments: [("action", Fixture.Line(id: action)),
            ("reason", reason[..^1])]);
    }

    /// <summary>
    /// Makes a scope header with one member replaced by a JSON text, or without the member for null. The text may
    /// use single quotes.
    /// </summary>
    private static JsonElement Scope(string member, string? json)
    {
        JsonObject header = JsonNode.Parse(json: Fixture.Header().GetRawText()).ShouldNotBeNull().AsObject();
        header.Remove(propertyName: member).ShouldBeTrue();
        if (json is not null)
        {
            header[member] = JsonNode.Parse(json: json.Replace(oldChar: '\'', newChar: '"'));
        }

        return JsonSerializer.SerializeToElement(value: header);
    }

    /// <summary>Expects that a scope fails closed and that the error names the member.</summary>
    private static void Closed(Func<CampRosterView> build, string member)
    {
        Should.Throw<InvalidDataException>(actual: () => build()).Message.ShouldBe(expected: "CAMP_ROSTER_SCOPE "
                + member);
    }

    private static IEnumerable<JsonElement> Offers(FoundationRunView view, string kind)
    {
        return view.Rows.Where(predicate: row => Reader.Same(left: Reader.Text(row: row, name: "Kind"), right: kind));
    }

    private static string[] Raw(IEnumerable<JsonElement> rows)
    {
        return [.. rows.Select(selector: row => row.GetRawText())];
    }

    private static string[] Members(JsonElement row)
    {
        return [.. row.EnumerateObject().Select(selector: member => member.Name)];
    }

    /// <summary>Writes the camp-role request for the second survivor as it goes over the wire.</summary>
    private static string Request(string from, string role, int price)
    {
        return JsonSerializer.Serialize(value: new
        {
            Survivor = "survivor-02",
            From = from,
            Role = role,
            Price = price,
        });
    }

    private static string[] Ids(CampRosterView view)
    {
        return [.. view.Board.People.Select(selector: person => person.Id)];
    }
}
