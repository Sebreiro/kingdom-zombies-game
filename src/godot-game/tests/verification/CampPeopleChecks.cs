using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Makes camps with sawmills and workshops for the tests of the People tab, on top of
/// <see cref="CampPeopleFixture"/>, and checks one button or one line of the job list as a whole. It holds no test.
/// </summary>
internal static class CampPeopleChecks
{
    /// <summary>Makes one public People row by the number of the survivor.</summary>
    internal static JsonElement Person(int ordinal, string role = "unassigned", string activity = "Idle",
            string? target = null, int? slot = null, bool home = true)
    {
        return Fixture.Person(id: RunPopulation.SurvivorId(ordinal: ordinal), ordinal: ordinal, role: role,
                activity: activity, target: target, slot: slot, atMainBuilding: home);
    }

    /// <summary>
    /// Makes a world with these people and buildings. A building has a kind (Sawmill or Workshop), the most workers
    /// it takes and what stops them; with the limit 0 it does not stand. Its id is its number in this list after the
    /// small letters of its kind, for example <c>sawmill.1</c>. A kind that is not in the list was never recorded.
    /// </summary>
    internal static JsonElement Camp(IEnumerable<JsonElement> people,
            params (string kind, int limit, string? waiting)[] buildings)
    {
        JsonElement[] everyone = [.. people];
        (string id, string kind, int limit, string? waiting)[] sites = [.. buildings.Select(
                selector: (building, index) => (Id(kind: building.kind, number: index + 1), building.kind,
                        building.limit, building.waiting))];
        return Fixture.World(people: everyone, sites: sites.Select(selector: site => Fixture.Site(id: site.id,
                kind: site.kind, standing: site.limit > 0)), works: sites.Select(selector: site => Fixture.Works(
                        id: site.id, kind: site.kind, workers: Holders(people: everyone, job: _buildings.Single(
                                predicate: pair => Reader.Same(left: pair.kind, right: site.kind)).job),
                        limit: site.limit, waiting: site.waiting)));
    }

    /// <summary>
    /// Gets the jobs that the host calls full: a job of a building whose holders, also the ones that players control,
    /// reach the workers of all its buildings. Without a building that is 0. The guard test compares this rule with a
    /// real host whose sawmill and workshop do not stand.
    /// </summary>
    internal static string[] Full(JsonElement world)
    {
        ImmutableArray<CampRosterSite> sites = Reader.Sites(world: world);
        return [.. _buildings.Where(predicate: pair => Holders(people: Reader.Collection(world: world, name: "People"),
                job: pair.job) >= Reader.Collection(world: world, name: "Works").Where(predicate: work => sites.Any(
                        predicate: site => Reader.Same(left: site.Id, right: Reader.Text(row: work, name: "Id"))
                                && Reader.Same(left: site.Kind, right: pair.kind))).Sum(selector: work =>
                                        work.GetProperty(propertyName: "WorkerLimit").GetInt32()))
                .Select(selector: pair => pair.job)];
    }

    /// <summary>
    /// Makes the readback of a world with the rows that the host sends for it. With <paramref name="status"/> every
    /// camp-role row has this status instead, and with an empty one there is no camp-role row yet.
    /// </summary>
    internal static FoundationRunReadback Read(JsonElement world, long money = 100, string? status = null,
            string recruit = "Accepted", JsonElement? tools = null)
    {
        ImmutableArray<JsonElement> rows = Fixture.HostRows(world: world, money: money, full: Full(world: world));
        return Fixture.Readback(world: world, money: money, recruit: recruit, header: Fixture.Header(tools: tools),
                roles: status switch
                {
                    null => rows,
                    { Length: 0 } => [],
                    _ => rows.Select(selector: row => Fixture.Offer(target: Reader.Text(row: row, name: "TargetId"),
                            price: row.GetProperty(propertyName: "Price").GetInt32(), status: status)),
                });
    }

    /// <summary>
    /// Checks a button that works: its hint says what it does, it names the survivor and the price, and it builds the
    /// request with the job the survivor has now, the new job and that price.
    /// </summary>
    internal static void On(CampRosterView view, string row, bool plus, string survivor)
    {
        CampJobRow line = Fixture.Row(view: view, id: row);
        int price = plus ? Fixture.Price(role: row) : 0;
        (plus ? line.PlusEnabled : line.MinusEnabled).ShouldBeTrue(customMessage: row);
        (plus ? line.PlusHint : line.MinusHint).ShouldBe(expected: Fixture.Line(id: plus ? "camp.people.job-plus"
                : "camp.people.job-minus"), customMessage: row);
        (plus ? line.Plus : line.Minus).ShouldBe(expected: survivor, customMessage: row);
        (plus ? line.PlusPrice : line.MinusPrice).ShouldBe(expected: price, customMessage: row);
        CampWindowTerms terms = Roster.Job(view: view, row: row, plus: plus).ShouldNotBeNull(customMessage: row);
        string role = plus ? row : "unassigned";
        (terms.Kind, terms.Subject, terms.Price).ShouldBe(expected: ("camp-role", survivor + "/" + role,
                (long)price), customMessage: row);
        terms.Request.GetRawText().ShouldBe(expected: JsonSerializer.Serialize(value: new
        {
            Survivor = survivor,
            From = plus ? "unassigned" : row,
            Role = role,
            Price = price,
        }), customMessage: row);
    }

    /// <summary>Checks a button that is off: its hint is the reason, and it builds no request.</summary>
    internal static void Off(CampRosterView view, string row, bool plus, string id,
            params (string name, object value)[] arguments)
    {
        CampJobRow line = Fixture.Row(view: view, id: row);
        (plus ? line.PlusEnabled : line.MinusEnabled).ShouldBeFalse(customMessage: row + " " + id);
        (plus ? line.PlusHint : line.MinusHint).ShouldBe(expected: Fixture.Line(id: id, arguments: arguments),
                customMessage: row + " " + id);
        Roster.Job(view: view, row: row, plus: plus).ShouldBeNull(customMessage: row + " " + id);
    }

    /// <summary>Checks the second line of a row and its text id.</summary>
    internal static void Note(CampRosterView view, string row, string id,
            params (string name, object value)[] arguments)
    {
        CampJobRow line = Fixture.Row(view: view, id: row);
        (line.NoteId, line.Note).ShouldBe(expected: (id, Fixture.Line(id: id, arguments: arguments)),
                customMessage: row);
    }

    /// <summary>Words the first line of a row: its name and its count, and its limit when one is given.</summary>
    internal static string Title(string row, int count, int? limit = null)
    {
        return limit is { } most ? Fixture.Line(id: "camp.people.job-count-limit", arguments:
                [("role", Fixture.RowName(id: row)), ("count", count), ("limit", most)])
                : Fixture.Line(id: "camp.people.job-count", arguments: [("role", Fixture.RowName(id: row)),
                    ("count", count)]);
    }

    /// <summary>Gets the ids of the people that stand beside the selected row, in their order.</summary>
    internal static string[] Listed(CampRosterView view)
    {
        return [.. view.Board.People.Select(selector: person => person.Id)];
    }

    /// <summary>
    /// Makes the terms of a job change of a survivor. The model reads only their kind, their subject and their price.
    /// </summary>
    internal static CampWindowTerms Change(string survivor, string role, int price = 0)
    {
        return new CampWindowTerms(kind: "camp-role", request: JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            Role = role,
            Price = price,
        }), subject: survivor + "/" + role, quantity: 1, price: price);
    }

    private static readonly ImmutableArray<(string job, string kind)> _buildings =
            [("lumberjack", "Sawmill"), ("workshop-master", "Workshop")];

    private static string Id(string kind, int number)
    {
        return FormattableString.Invariant(formattable: $"{kind.ToLowerInvariant()}.{number}");
    }

    private static int Holders(IEnumerable<JsonElement> people, string job)
    {
        return people.Count(predicate: row => Reader.Same(left: Reader.Text(row: row, name: "Role"), right: job));
    }
}
