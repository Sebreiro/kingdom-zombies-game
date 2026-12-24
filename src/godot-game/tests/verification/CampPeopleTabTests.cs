using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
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
        CampRosterView view = Live(roster: roster, solo: solo, epoch: epoch);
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
        string answer = Fixture.Line(id: "camp.success.job", arguments: [("name", Name(ordinal: 2)),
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
        (FoundationRunReadback real, long epoch) = Packaged(money: 11, gatherer: "survivor-03");
        JsonElement world = real.World.ShouldNotBeNull();
        FoundationRunView scope = real.Views[Model.CampScope];
        JsonElement made = Copied(world: world);
        Raw(rows: Rows(world: made, name: "People")).ShouldBe(expected: Raw(rows: Rows(world: world, name: "People")));
        Raw(rows: Rows(world: made, name: "Works")).ShouldBe(expected: Raw(rows: Rows(world: world, name: "Works")));
        Rows(world: made, name: "Works").Length.ShouldBeGreaterThanOrEqualTo(expected: 4);
        Members(row: Rows(world: made, name: "Sites")[0]).ShouldBe(expected: Members(row: Rows(world: world,
                name: "Sites")[0]));
        ImmutableArray<JsonElement> roles = Fixture.HostRows(world: made, money: 11,
                full: ["lumberjack", "workshop-master"]);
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

    private const string Owner = CampPeopleFixture.Owner;

    /// <summary>
    /// The second half of the tracer: minus on the gatherer row takes the only holder for 0 money, and the host
    /// accepts it with no money carried.
    /// </summary>
    private static void TakeBack(FoundationCoordinator solo, long epoch, Roster roster)
    {
        roster.SelectRow(id: "gatherer");
        CampRosterView view = Live(roster: roster, solo: solo, epoch: epoch);
        Ids(view: view).ShouldBe(expected: ["survivor-02"]);
        CampJobRow held = Fixture.Row(view: view, id: "gatherer");
        (held.MinusEnabled, held.MinusHint, held.Minus, held.MinusPrice).ShouldBe(expected: (true,
                Fixture.Line(id: "camp.people.job-minus"), "survivor-02", 0));
        CampWindowTerms take = Roster.Job(view: view, row: "gatherer", plus: false).ShouldNotBeNull();
        (take.Kind, take.Request.GetRawText()).ShouldBe(expected: ("camp-role",
                Request(from: "gatherer", role: "unassigned", price: 0)));
        CampRosterView back = Press(solo: solo, epoch: epoch, roster: roster, terms: take, now: 20);
        back.Board.Result.ShouldBe(expected: Fixture.Line(id: "camp.success.job", arguments:
                [("name", Name(ordinal: 2)), ("role", Fixture.RowName(id: "unassigned"))]));
        (Fixture.Row(view: back, id: "gatherer").Count, roster.Row, roster.Selected).ShouldBe(expected: (0,
                "gatherer", null));
        roster.SelectRow(id: "unassigned");
        Ids(view: Live(roster: roster, solo: solo, epoch: epoch)).ShouldBe(expected: ["survivor-02", "survivor-03",
            "survivor-04", "survivor-05", "survivor-06"]);
    }

    /// <summary>Builds the view of the real host's present readback.</summary>
    private static CampRosterView Live(Roster roster, FoundationCoordinator solo, long epoch,
            CampWindowOutcome? result = null, long now = 0)
    {
        return roster.Build(copy: Fixture.English, readback: solo.ReadRunRender().ShouldNotBeNull(), epoch: epoch,
                survivor: Owner, result: result, inFlight: null, now: now);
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
        return Live(roster: roster, solo: solo, epoch: epoch, result: model.Requests.Result(tab: CampWindowTab.People,
                now: now), now: now);
    }

    /// <summary>
    /// Opens a real solo host on the packaged content: its camp has the records of the main building, the barracks,
    /// the sawmill and the workshop. The owner carries the money and one survivor is a gatherer.
    /// </summary>
    private static (FoundationRunReadback real, long epoch) Packaged(int money, string gatherer)
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        CampRecruitTests.AtCamp(session: session);
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: gatherer);
        _ = CampRecruitTests.Fund(session: session, amount: money);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo.ReadRunRender().ShouldNotBeNull(), solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>
    /// Makes the People, Sites and Works rows of a real world again with the fixture, from the ids, the kinds and the
    /// few values that the fixture takes. The plants are the real ones.
    /// </summary>
    private static JsonElement Copied(JsonElement world)
    {
        ImmutableArray<JsonElement> sites = Rows(world: world, name: "Sites");
        var kinds = sites.ToDictionary(keySelector: row => Reader.Text(row: row, name: "Id"),
                elementSelector: row => Reader.Text(row: row, name: "Kind"), comparer: StringComparer.Ordinal);
        IEnumerable<JsonElement> people = Rows(world: world, name: "People").Select(selector: row => Fixture.Person(
                id: Reader.Text(row: row, name: "Id"), ordinal: row.GetProperty(propertyName: "Ordinal").GetInt64(),
                role: Reader.Text(row: row, name: "Role"), activity: Reader.Text(row: row, name: "Activity"),
                target: row.GetProperty(propertyName: "TargetId").GetString(),
                slot: Number(row: row, name: "ControllerSlot"),
                atMainBuilding: row.GetProperty(propertyName: "AtMainBuilding").GetBoolean()));
        IEnumerable<JsonElement> places = sites.Select(selector: row => Fixture.Site(
                id: Reader.Text(row: row, name: "Id"), kind: Reader.Text(row: row, name: "Kind"),
                side: Reader.Text(row: row, name: "Side"), x: row.GetProperty(propertyName: "X").GetInt64(),
                standing: Reader.Text(row: row, name: "State") is "Completed"));
        IEnumerable<JsonElement> works = Rows(world: world, name: "Works").Select(selector: row => Fixture.Works(
                id: Reader.Text(row: row, name: "Id"), kind: kinds[Reader.Text(row: row, name: "Id")],
                places: Number(row: row, name: "Places") ?? 0, stashWood: Number(row: row, name: "StashWood") ?? 0));
        return Fixture.World(people: people, sites: places, works: works, plants: Rows(world: world, name: "Plants"));
    }

    /// <summary>Runs the wire checks of a guest over the hand-made rows and the hand-made scope.</summary>
    private static void Wired(JsonElement world, FoundationRunView camp)
    {
        foreach (string collection in new[] { "People", "Sites", "Works" })
        {
            foreach (JsonElement row in Rows(world: world, name: collection))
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
        foreach (JsonElement row in Rows(world: world, name: "Works"))
        {
            Should.NotThrow(action: () => FoundationCampProtocol.ValidateRow(collection: "Works", row: row));
        }
    }

    private static ImmutableArray<JsonElement> Rows(JsonElement world, string name)
    {
        return [.. world.GetProperty(propertyName: name).EnumerateArray()];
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

    private static int? Number(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind is JsonValueKind.Null ? null : value.GetInt32();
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

    private static string Name(long ordinal)
    {
        return Fixture.English.SurvivorName(ordinal: ordinal);
    }
}
