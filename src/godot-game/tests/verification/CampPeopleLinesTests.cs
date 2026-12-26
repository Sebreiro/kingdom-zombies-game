using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Checks = KingdomZombies.Verification.Tests.CampPeopleChecks;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the rows of the job list say (specification 17.9, People tab, Jobs): the number and the limit, the
/// building that is missing, the price with the tool and its stock, the row that is being changed, and a camp of 40
/// people. The camps are hand-made and stand on the guard test in <see cref="CampPeopleTabTests"/>; one test looks at
/// a real camp.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeopleLinesTests
{
    /// <summary>
    /// A job of a building shows its number and the limit of all its buildings together. A holder that a player
    /// controls takes a place, so the number counts it, but it is not in the list of the row. At the limit the row
    /// says that the job is full, plus is off and minus still works. A job without a building shows only its number.
    /// </summary>
    [Fact]
    public void PeopleLines_Limit_CountsEveryHolder()
    {
        JsonElement[] people = [Checks.Person(ordinal: 2, role: "lumberjack"),
            Checks.Person(ordinal: 3, role: "lumberjack"), Checks.Person(ordinal: 4, role: "lumberjack", slot: 2),
            Checks.Person(ordinal: 6), Checks.Person(ordinal: 7, role: "gatherer")];
        var roster = new Roster();
        roster.SelectRow(id: "lumberjack");
        CampRosterView open = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(people: people,
                buildings: [("Sawmill", 2, null), ("Sawmill", 3, null)])));
        CampJobRow row = Fixture.Row(view: open, id: "lumberjack");
        (row.Count, row.Limit, row.Title).ShouldBe(expected: (3, 5, Checks.Title(row: "lumberjack", count: 3,
                limit: 5)));
        Checks.Listed(view: open).ShouldBe(expected: ["survivor-02", "survivor-03"]);
        open.Board.Heading.ShouldBe(expected: Checks.Title(row: "lumberjack", count: 2));
        Checks.On(view: open, row: "lumberjack", plus: true, survivor: "survivor-06");
        CampJobRow gatherer = Fixture.Row(view: open, id: "gatherer");
        (gatherer.Count, gatherer.Limit, gatherer.Title).ShouldBe(expected: (1, null, Checks.Title(row: "gatherer",
                count: 1)));
        CampRosterView full = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(people: people,
                buildings: [("Sawmill", 3, null)])));
        Fixture.Row(view: full, id: "lumberjack").Title.ShouldBe(expected: Checks.Title(row: "lumberjack", count: 3,
                limit: 3));
        Checks.Note(view: full, row: "lumberjack", id: "camp.people.plus-blocked.full");
        Checks.Off(view: full, row: "lumberjack", plus: true, id: "camp.people.plus-blocked.full");
        Checks.On(view: full, row: "lumberjack", plus: false, survivor: "survivor-02");
    }

    /// <summary>
    /// A job whose building does not stand shows the limit 0 and says which building is missing, never that it is
    /// full. Two holders of a destroyed sawmill show as 2 of 0 and minus still takes one. The same reason stands when
    /// the camp has no record of the building at all; then no limit is known and the row shows only its number.
    /// </summary>
    [Fact]
    public void PeopleLines_NoBuilding_LimitZeroNeedsItsBuilding()
    {
        (string, object) sawmill = ("structure", Fixture.Line(id: "camp.structure.sawmill"));
        (string, object) workshop = ("structure", Fixture.Line(id: "camp.structure.workshop"));
        CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(world: Checks.Camp(
                people: [Checks.Person(ordinal: 6)], buildings: [("Sawmill", 0, null)])));
        CampJobRow row = Fixture.Row(view: view, id: "lumberjack");
        (row.Count, row.Limit, row.Title).ShouldBe(expected: (0, 0, Checks.Title(row: "lumberjack", count: 0,
                limit: 0)));
        Checks.Note(view: view, row: "lumberjack", id: "camp.people.plus-blocked.building", arguments: sawmill);
        Checks.Off(view: view, row: "lumberjack", plus: true, id: "camp.people.plus-blocked.building",
                arguments: sawmill);
        Checks.Off(view: view, row: "lumberjack", plus: false, id: "camp.people.list-empty");
        CampJobRow unknown = Fixture.Row(view: view, id: "workshop-master");
        (unknown.Limit, unknown.Title).ShouldBe(expected: (null, Checks.Title(row: "workshop-master", count: 0)));
        Checks.Note(view: view, row: "workshop-master", id: "camp.people.plus-blocked.building", arguments: workshop);
        Checks.Off(view: view, row: "workshop-master", plus: true, id: "camp.people.plus-blocked.building",
                arguments: workshop);
        CampRosterView lost = Fixture.View(roster: new Roster(), readback: Checks.Read(world: Checks.Camp(
                people: [Checks.Person(ordinal: 2, role: "lumberjack"), Checks.Person(ordinal: 3, role: "lumberjack"),
                    Checks.Person(ordinal: 6)], buildings: [("Sawmill", 0, null)])));
        Fixture.Row(view: lost, id: "lumberjack").Title.ShouldBe(expected: Checks.Title(row: "lumberjack", count: 2,
                limit: 0));
        Checks.Off(view: lost, row: "lumberjack", plus: true, id: "camp.people.plus-blocked.building",
                arguments: sawmill);
        Checks.On(view: lost, row: "lumberjack", plus: false, survivor: "survivor-02");
    }

    /// <summary>
    /// A real camp of the packaged content, in which nobody has built a sawmill or a workshop yet: both jobs show 0 of
    /// 0 and name the building to build first, with money enough for every job. A job without a building works.
    /// </summary>
    [Fact]
    public void PeopleLines_NeverBuilt_RealCampNamesTheBuilding()
    {
        (FoundationRunReadback real, long epoch) = CampPeopleHost.Packaged(money: 100, gatherer: "survivor-03");
        CampRosterView view = new Roster().Build(copy: Fixture.English, readback: real, epoch: epoch,
                survivor: CampPeopleFixture.Owner, result: null, inFlight: null, now: 0);
        foreach ((string job, string structure) in new[]
        {
            ("lumberjack", "camp.structure.sawmill"), ("workshop-master", "camp.structure.workshop"),
        })
        {
            (string, object) building = ("structure", Fixture.Line(id: structure));
            Fixture.Row(view: view, id: job).Title.ShouldBe(expected: Checks.Title(row: job, count: 0, limit: 0));
            Checks.Note(view: view, row: job, id: "camp.people.plus-blocked.building", arguments: building);
            Checks.Off(view: view, row: job, plus: true, id: "camp.people.plus-blocked.building", arguments: building);
        }

        Fixture.Row(view: view, id: "worker").PlusEnabled.ShouldBeTrue();
    }

    /// <summary>
    /// The price line of a job with a tool names the tool and its number in the stash. Without one in the stash it says
    /// that the survivor will wait, and plus still works: the stock only words the line. When the number is not known,
    /// and for a job without a tool, the line is the plain price.
    /// </summary>
    [Fact]
    public void PeopleLines_ToolStock_WordsThePriceLine()
    {
        JsonElement world = Checks.Camp(people: [Checks.Person(ordinal: 6)], buildings: [("Sawmill", 2, null),
            ("Workshop", 1, null)]);
        CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(world: world,
                tools: Fixture.Tools(stocks: [("hunter", 7), ("worker", 0), ("lumberjack", 1)])));
        (string, object) bow = ("requirement", Fixture.Line(id: "camp.people.requirement-item.bow"));
        (string, object) hammer = ("requirement", Fixture.Line(id: "camp.people.requirement-item.hammer"));
        (string, object) axe = ("requirement", Fixture.Line(id: "camp.people.requirement-item.axe"));
        Checks.Note(view: view, row: "hunter", id: "camp.people.job-note.tool", arguments: [("price", 15), bow,
            ("stock", 7)]);
        Checks.Note(view: view, row: "worker", id: "camp.people.job-note.wait", arguments: [("price", 8), hammer]);
        Checks.Note(view: view, row: "lumberjack", id: "camp.people.job-note.tool", arguments: [("price", 10), axe,
            ("stock", 1)]);
        Checks.Note(view: view, row: "gatherer", id: "camp.people.job-note", arguments: ("price", 8));
        Checks.Note(view: view, row: "workshop-master", id: "camp.people.job-note", arguments: ("price", 12));
        CampRosterView unknown = Fixture.View(roster: new Roster(), readback: Checks.Read(world: world,
                tools: JsonSerializer.SerializeToElement<object?>(value: null)));
        Checks.Note(view: unknown, row: "worker", id: "camp.people.job-note", arguments: ("price", 8));
        foreach (CampRosterView each in new[] { view, unknown })
        {
            foreach (CampJobRow row in each.Board.Rows.Where(predicate: row => row.Buttons))
            {
                row.Terms.ShouldBe(expected: row.Note, customMessage: row.Id);
                Checks.On(view: each, row: row.Id, plus: true, survivor: "survivor-06");
            }
        }
    }

    /// <summary>
    /// U-15: with nobody unemployed the row of the unemployed says so once, and every job row keeps its price line,
    /// also a job that everybody has and with too little money. Only the hint of each dead plus says the reason.
    /// </summary>
    [Fact]
    public void PeopleLines_NobodyUnemployed_KeepsEveryPriceLine()
    {
        CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(money: 9, world: Checks.Camp(
                people: [Checks.Person(ordinal: 2, role: "gatherer"), Checks.Person(ordinal: 3, role: "gatherer"),
                    Checks.Person(ordinal: 4, role: "gatherer", slot: 1)],
                buildings: [("Sawmill", 2, null), ("Workshop", 1, null)])));
        string[] nobody = ["unassigned"];
        view.Board.Rows.Where(predicate: row => Reader.Same(left: row.NoteId, right: "camp.people.plus-blocked.nobody"))
                .Select(selector: row => row.Id).ShouldBe(expected: nobody);
        Fixture.Row(view: view, id: "unassigned").Title.ShouldBe(expected: Checks.Title(row: "unassigned", count: 0));
        CampJobRow[] jobs = [.. view.Board.Rows.Where(predicate: row => row.Buttons)];
        jobs.Length.ShouldBe(expected: 7);
        foreach (CampJobRow row in jobs)
        {
            row.NoteId.ShouldStartWith(expected: "camp.people.job-note", customMessage: row.Id);
            row.Terms.ShouldBe(expected: row.Note, customMessage: row.Id);
            Checks.Off(view: view, row: row.Id, plus: true, id: "camp.people.plus-blocked.nobody");
        }

        Checks.Note(view: view, row: "gatherer", id: "camp.people.job-note", arguments: ("price", 8));
    }

    /// <summary>
    /// With money between two prices each dearer job shows its price and the money, and its plus is off. The cheaper
    /// jobs keep their price line and work, and minus costs nothing.
    /// </summary>
    [Fact]
    public void PeopleLines_MoneyShort_NamesPriceAndMoney()
    {
        CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(money: 9, world: Checks.Camp(
                people: [Checks.Person(ordinal: 2, role: "hunter"), Checks.Person(ordinal: 6)],
                buildings: [("Sawmill", 2, null), ("Workshop", 1, null)])));
        foreach ((string job, int price) in new[]
        {
            ("hunter", 15), ("melee-warrior", 15), ("warrior-archer", 15), ("lumberjack", 10), ("workshop-master", 12),
        })
        {
            (string, object)[] terms = [("price", price), ("money", 9)];
            Checks.Note(view: view, row: job, id: "camp.people.plus-blocked.money", arguments: terms);
            Checks.Off(view: view, row: job, plus: true, id: "camp.people.plus-blocked.money", arguments: terms);
        }

        Checks.Note(view: view, row: "gatherer", id: "camp.people.job-note", arguments: ("price", 8));
        Checks.On(view: view, row: "gatherer", plus: true, survivor: "survivor-06");
        Checks.On(view: view, row: "worker", plus: true, survivor: "survivor-06");
        Checks.On(view: view, row: "hunter", plus: false, survivor: "survivor-02");
    }

    /// <summary>
    /// R19-2: while a request waits for its answer every plus and minus is off. For a job change only the row that
    /// changes says so in its second line: the row that gets the survivor, or the row that loses one. For a recruit no
    /// row changes its line.
    /// </summary>
    [Fact]
    public void PeopleLines_Pending_OnlyTheChangedRowSaysSo()
    {
        FoundationRunReadback readback = Checks.Read(world: Checks.Camp(people: [Checks.Person(ordinal: 2,
                role: "hunter"), Checks.Person(ordinal: 6)], buildings: [("Workshop", 1, null)]));
        CampRosterView still = Fixture.View(roster: new Roster(), readback: readback);
        foreach ((CampWindowTerms? terms, string id, string? changed) in new[]
        {
            (Roster.Job(view: still, row: "gatherer", plus: true), "camp.pending.job", "gatherer"),
            (Roster.Job(view: still, row: "hunter", plus: false), "camp.pending.job", "hunter"),
            (Roster.Recruit(view: still), "camp.pending.recruiting", null),
        })
        {
            CampRosterView view = Fixture.View(roster: new Roster(), readback: readback,
                    inFlight: Fixture.Sent(terms: terms.ShouldNotBeNull()));
            foreach (CampJobRow row in still.Board.Rows.Where(predicate: row => row.Buttons))
            {
                Checks.Off(view: view, row: row.Id, plus: true, id: id);
                Checks.Off(view: view, row: row.Id, plus: false, id: id);
                (string note, string text) = Reader.Same(left: row.Id, right: changed) ? (id, Fixture.Line(id: id))
                        : (row.NoteId, row.Note);
                CampJobRow line = Fixture.Row(view: view, id: row.Id);
                (line.NoteId, line.Note).ShouldBe(expected: (note, text), customMessage: id + " " + row.Id);
            }

            Roster.Recruit(view: view).ShouldBeNull();
        }
    }

    /// <summary>
    /// A camp of 40 people over all jobs still has nine rows in their fixed order. Everybody stands in the list of
    /// exactly one row, the list beside the jobs is the one of the selected row, and it goes by the number of the
    /// survivor whatever order the world has.
    /// </summary>
    [Fact]
    public void PeopleLines_FortyPeopleEightJobs_OneListAndFixedRows()
    {
        JsonElement[] people = [.. Enumerable.Range(start: 1, count: 40).Reverse().Select(selector: ordinal =>
                Checks.Person(ordinal: ordinal, slot: ordinal is 1 ? 1 : null, role: ordinal is 2 or 3 or 10
                        ? "gatherer" : Roster.Roles[ordinal % 8].Id))];
        FoundationRunReadback readback = Checks.Read(world: Checks.Camp(people: people,
                buildings: [("Sawmill", 2, null), ("Sawmill", 3, null), ("Workshop", 0, null)]));
        var roster = new Roster();
        CampRosterView first = Fixture.View(roster: roster, readback: readback);
        string[] rows = ["unassigned", "gatherer", "hunter", "melee-warrior", "warrior-archer", "worker", "lumberjack",
            "workshop-master", "controlled"];
        first.Board.Rows.Select(selector: row => row.Id).ShouldBe(expected: rows);
        var lists = new Dictionary<string, string[]>(comparer: StringComparer.Ordinal);
        foreach (string row in rows)
        {
            roster.SelectRow(id: row);
            CampRosterView view = Fixture.View(roster: roster, readback: readback);
            lists.Add(key: row, value: Checks.Listed(view: view));
            view.Board.Heading.ShouldBe(expected: Checks.Title(row: row, count: lists[row].Length));
            view.Board.Rows.Select(selector: item => item.Title).ShouldBe(expected: first.Board.Rows.Select(
                    selector: item => item.Title));
        }

        lists.Values.SelectMany(selector: list => list).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: Enumerable.Range(start: 1, count: 40).Select(selector: ordinal =>
                        RunPopulation.SurvivorId(ordinal: ordinal)));
        lists["gatherer"].ShouldBe(expected: ["survivor-02", "survivor-03", "survivor-09", "survivor-10",
            "survivor-17", "survivor-25", "survivor-33"]);
        lists["controlled"].ShouldBe(expected: ["survivor-01"]);
        Fixture.Row(view: first, id: "lumberjack").Title.ShouldBe(expected: Checks.Title(row: "lumberjack", count: 5,
                limit: 5));
        Checks.Note(view: first, row: "lumberjack", id: "camp.people.plus-blocked.full");
        Fixture.Row(view: first, id: "workshop-master").Title.ShouldBe(expected: Checks.Title(row: "workshop-master",
                count: 5, limit: 0));
        Checks.On(view: first, row: "gatherer", plus: true, survivor: "survivor-08");
    }
}
