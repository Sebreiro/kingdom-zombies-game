using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Checks = KingdomZombies.Verification.Tests.CampPeopleChecks;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves whom a plus and a minus of the job list take (U-27), why each of them is off and which reason comes first,
/// the selection of a row and of a person and when it ends, the words for the answer of the host, and the acting player
/// away from the main building. The camps are hand-made and stand on the guard test in
/// <see cref="CampPeopleTabTests"/>; one test looks at a real host.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeoplePickTests
{
    /// <summary>
    /// U-27 and C1: plus takes the selected person, then one that waits for a tool, then an idle one, then the first of
    /// the list. Somebody who walks away for loot or sleeps in a building is taken like any other. A person for whom
    /// the host does not say yes is passed over, and a person selected in another row changes nothing.
    /// </summary>
    [Fact]
    public void PeoplePick_Plus_TakesSelectedThenFirstListed()
    {
        JsonElement[] people = [Checks.Person(ordinal: 5, activity: "WaitingForEquipment"), Checks.Person(ordinal: 4),
            Checks.Person(ordinal: 3, activity: "Sheltering", home: false), Checks.Person(ordinal: 2,
                    activity: "Hauling", target: "loot.1", home: false)];
        foreach ((int skipped, string pick) in new[] { (0, "survivor-05"), (1, "survivor-04"), (2, "survivor-02") })
        {
            Checks.On(view: Fixture.View(roster: new Roster(), readback: Checks.Read(world: Checks.Camp(
                    people: people.Skip(count: skipped)))), row: "gatherer", plus: true, survivor: pick);
        }

        JsonElement world = Checks.Camp(people: people.Append(element: Checks.Person(ordinal: 6, role: "hunter")));
        var roster = new Roster();
        roster.Select(id: "survivor-03");
        CampRosterView asleep = Fixture.View(roster: roster, readback: Checks.Read(world: world));
        Checks.On(view: asleep, row: "gatherer", plus: true, survivor: "survivor-03");
        Checks.On(view: asleep, row: "worker", plus: true, survivor: "survivor-03");
        asleep.Board.People.Select(selector: person => (person.Id, person.Activity)).ShouldBe(expected:
        [
            ("survivor-02", Fixture.Line(id: "camp.activity.hauling")),
            ("survivor-03", Fixture.Line(id: "camp.activity.staying-inside")),
            ("survivor-04", Fixture.Line(id: "camp.activity.idle")),
            ("survivor-05", Fixture.Line(id: "camp.activity.waiting-equipment")),
        ]);
        roster.SelectRow(id: "hunter");
        roster.Select(id: "survivor-06");
        Checks.On(view: Fixture.View(roster: roster, readback: Checks.Read(world: world)), row: "gatherer", plus: true,
                survivor: "survivor-05");
        FoundationRunReadback refused = Fixture.Readback(world: world, roles: Fixture.HostRows(world: world, money: 100)
                .Select(selector: row => Reader.Text(row: row, name: "TargetId") is "survivor-05/gatherer"
                        ? Fixture.Offer(target: "survivor-05/gatherer", price: 8, status: "Rejected") : row));
        CampRosterView passed = Fixture.View(roster: new Roster(), readback: refused);
        Checks.On(view: passed, row: "gatherer", plus: true, survivor: "survivor-04");
        Checks.On(view: passed, row: "worker", plus: true, survivor: "survivor-05");
    }

    /// <summary>
    /// U-27 for minus: the selected holder, then one that waits for a tool, then an idle one, then the first of the
    /// list. It costs nothing, so it works without money, and a camp without a free place does not close it.
    /// </summary>
    [Fact]
    public void PeoplePick_Minus_TakesSelectedThenFirstListed()
    {
        JsonElement[] people = [Checks.Person(ordinal: 5, role: "hunter", activity: "WaitingForEquipment"),
            Checks.Person(ordinal: 4, role: "hunter"), Checks.Person(ordinal: 3, role: "hunter", activity: "Eating"),
            Checks.Person(ordinal: 2, role: "hunter", activity: "Hunting", home: false)];
        var roster = new Roster();
        roster.SelectRow(id: "hunter");
        foreach ((int skipped, string? selected, string pick) in new[]
        {
            (0, null, "survivor-05"), (1, null, "survivor-04"), (2, null, "survivor-02"),
            (0, "survivor-03", "survivor-03"),
        })
        {
            if (selected is not null)
            {
                roster.Select(id: selected);
            }

            CampRosterView view = Fixture.View(roster: roster, readback: Checks.Read(money: 0,
                    recruit: "PopulationLimit", world: Checks.Camp(people: people.Skip(count: skipped))));
            Checks.On(view: view, row: "hunter", plus: false, survivor: pick);
            view.Header.RecruitEnabled.ShouldBeFalse();
        }
    }

    /// <summary>
    /// Minus at a warrior job takes the people of the squad last, on the way out and on the way back: first everybody
    /// at home, a guard too, and then the first of the squad in the list. A selected member of the squad is taken.
    /// </summary>
    [Fact]
    public void PeoplePick_MinusAtAWarriorJob_TakesTheSquadLast()
    {
        const string Job = "melee-warrior";
        JsonElement[] people = [Checks.Person(ordinal: 6, role: Job, activity: "WaitingForEquipment"),
            Checks.Person(ordinal: 5, role: Job), Checks.Person(ordinal: 4, role: Job, activity: "Guarding",
                    home: false), Checks.Person(ordinal: 3, role: Job, activity: "AssaultReturning", home: false),
            Checks.Person(ordinal: 2, role: Job, activity: "Assaulting", home: false)];
        var roster = new Roster();
        roster.SelectRow(id: Job);
        foreach ((int skipped, string? selected, string pick) in new[]
        {
            (0, null, "survivor-06"), (1, null, "survivor-05"), (2, null, "survivor-04"), (3, null, "survivor-02"),
            (4, null, "survivor-02"), (0, "survivor-03", "survivor-03"),
        })
        {
            if (selected is not null)
            {
                roster.Select(id: selected);
            }

            CampRosterView view = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(
                    people: people.Skip(count: skipped))));
            Checks.On(view: view, row: Job, plus: false, survivor: pick);
        }
    }

    /// <summary>
    /// A survivor that a player controls is never taken, not even when it is selected in the row of the players. As the
    /// only holder it counts and fills its place, the list is empty, and the dead minus and the list name the
    /// player. With another holder minus takes that one.
    /// </summary>
    [Fact]
    public void PeoplePick_ControlledHolder_IsNeverTaken()
    {
        JsonElement[] people = [Checks.Person(ordinal: 1, slot: 1),
            Checks.Person(ordinal: 2, role: "lumberjack", slot: 3), Checks.Person(ordinal: 6)];
        var roster = new Roster();
        roster.SelectRow(id: "lumberjack");
        CampRosterView alone = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(people: people,
                buildings: ("Sawmill", 2, null))));
        Fixture.Row(view: alone, id: "lumberjack").Title.ShouldBe(expected: Checks.Title(row: "lumberjack", count: 1,
                limit: 2));
        Checks.Listed(view: alone).ShouldBeEmpty();
        Checks.Off(view: alone, row: "lumberjack", plus: false, id: "camp.people.job-blocked.controlled",
                arguments: ("slot", 3));
        CampJobBoard board = alone.Board;
        board.Empty.ShouldBe(expected: Fixture.Line(id: "camp.people.job-blocked.controlled", arguments: ("slot", 3)));
        roster.SelectRow(id: "controlled");
        roster.Select(id: "survivor-02");
        CampRosterView two = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(
                people: people.Append(element: Checks.Person(ordinal: 7, role: "lumberjack")),
                buildings: ("Sawmill", 3, null))));
        roster.Selected.ShouldBe(expected: "survivor-02");
        Checks.On(view: two, row: "lumberjack", plus: false, survivor: "survivor-07");
        roster.Select(id: "survivor-01");
        CampRosterView player = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(people: people)));
        Checks.On(view: player, row: "gatherer", plus: true, survivor: "survivor-06");
    }

    /// <summary>
    /// The reasons of a dead plus in their order: a request that waits, the building, a full job, nobody unemployed,
    /// too little money, a camp whose rows are not here yet, and a status without words. Each reason stands alone
    /// once, and in the states with two of them the earlier one is the hint.
    /// </summary>
    [Fact]
    public void PeoplePick_PlusDeadEnds_SayWhyInOrder()
    {
        (string, object) sawmill = ("structure", Fixture.Line(id: "camp.structure.sawmill"));
        (string, object)[] poor = [("price", 10), ("money", 9)];
        JsonElement free = Checks.Person(ordinal: 6);
        JsonElement cutter = Checks.Person(ordinal: 2, role: "lumberjack");
        JsonElement hunter = Checks.Person(ordinal: 3, role: "hunter");
        (string id, (string, object)[] words, JsonElement[] people, int limit, long money, string? status)[] cases =
        [
            ("camp.pending.job", [], [free], 1, 100, "Pending"),
            ("camp.pending.job", [], [free], 0, 100, "Pending"),
            ("camp.people.plus-blocked.building", [sawmill], [free], 0, 100, null),
            ("camp.people.plus-blocked.building", [sawmill], [free, cutter], 0, 100, null),
            ("camp.people.plus-blocked.full", [], [free, cutter], 1, 100, null),
            ("camp.people.plus-blocked.full", [], [cutter], 1, 100, null),
            ("camp.people.plus-blocked.nobody", [], [hunter], 1, 100, null),
            ("camp.people.plus-blocked.nobody", [], [hunter], 1, 9, null),
            ("camp.people.plus-blocked.money", poor, [free], 1, 9, null),
            ("camp.pending.opening", [], [free], 1, 100, string.Empty),
            ("camp.error.unavailable", [], [free], 1, 100, "Rejected"),
        ];
        foreach ((string id, (string, object)[] words, JsonElement[] people, int limit, long money, string? status)
                in cases)
        {
            bool sent = status is "Pending";
            CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(world: Checks.Camp(
                    people: people, buildings: ("Sawmill", limit, null)), money: money, status: sent ? null : status),
                    inFlight: sent ? Fixture.Sent(terms: Checks.Change(survivor: "survivor-06", role: "gatherer"))
                            : null);
            Checks.Off(view: view, row: "lumberjack", plus: true, id: id, arguments: words);
        }

        JsonElement world = Checks.Camp(people: [free, Checks.Person(ordinal: 7)], buildings: ("Sawmill", 1, null));
        CampRosterView mixed = Fixture.View(roster: new Roster(), readback: Fixture.Readback(world: world, money: 9,
                roles: [Fixture.Offer(target: "survivor-06/lumberjack", price: 10, status: "Rejected"),
                    Fixture.Offer(target: "survivor-07/lumberjack", price: 10, status: "InsufficientMoney")]));
        Checks.Off(view: mixed, row: "lumberjack", plus: true, id: "camp.people.plus-blocked.money",
                arguments: poor);
    }

    /// <summary>
    /// The reasons of a dead minus in their order: a request that waits, nobody to take because a player controls the
    /// holder or because nobody has the job, a camp whose rows are not here yet, and a status without words.
    /// </summary>
    [Fact]
    public void PeoplePick_MinusDeadEnds_SayWhyInOrder()
    {
        JsonElement holder = Checks.Person(ordinal: 2, role: "hunter");
        JsonElement player = Checks.Person(ordinal: 3, role: "hunter", slot: 2);
        JsonElement free = Checks.Person(ordinal: 6);
        (string id, (string, object)[] arguments, JsonElement[] people, string? status, bool sent)[] cases =
        [
            ("camp.pending.job", [], [holder], null, true), ("camp.pending.job", [], [free], null, true),
            ("camp.people.job-blocked.controlled", [("slot", 2)], [player], null, false),
            ("camp.people.job-blocked.controlled", [("slot", 2)], [player], string.Empty, false),
            ("camp.people.list-empty", [], [free], null, false),
            ("camp.people.list-empty", [], [free], string.Empty, false),
            ("camp.pending.opening", [], [holder], string.Empty, false),
            ("camp.error.unavailable", [], [holder], "Rejected", false),
        ];
        foreach ((string id, (string, object)[] arguments, JsonElement[] people, string? status, bool sent) in cases)
        {
            CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(world: Checks.Camp(
                    people: people), status: status), inFlight: sent ? Fixture.Sent(terms: Checks.Change(
                            survivor: "survivor-02", role: "gatherer")) : null);
            Checks.Off(view: view, row: "hunter", plus: false, id: id, arguments: arguments);
        }
    }

    /// <summary>
    /// The tab opens on the unemployed. Selecting a row forgets the selected person, an id that is no row changes
    /// nothing, and the row of the players can be selected too. The terms of a press change neither the row nor the
    /// person. An empty row says why nobody stands in it.
    /// </summary>
    [Fact]
    public void PeopleSelect_RowAndPerson_StayThroughAPress()
    {
        FoundationRunReadback readback = Checks.Read(world: Checks.Camp(people: [Checks.Person(ordinal: 2,
                role: "gatherer"), Checks.Person(ordinal: 3, role: "gatherer")]));
        var roster = new Roster();
        roster.Row.ShouldBe(expected: "unassigned");
        roster.Select(id: "survivor-02");
        roster.SelectRow(id: "gatherer");
        (roster.Row, roster.Selected).ShouldBe(expected: ("gatherer", null));
        roster.Select(id: "survivor-03");
        roster.SelectRow(id: "nobody");
        CampRosterView view = Fixture.View(roster: roster, readback: readback);
        view.Board.Selected.ShouldBe(expected: "gatherer");
        view.Board.Rows.Where(predicate: row => row.Selected).Select(selector: row => row.Id)
                .ShouldBe(expected: ["gatherer"]);
        view.Board.People.Select(selector: person => (person.Id, person.Selected)).ShouldBe(expected:
                [("survivor-02", false), ("survivor-03", true)]);
        Checks.On(view: view, row: "gatherer", plus: false, survivor: "survivor-03");
        Checks.Off(view: view, row: "gatherer", plus: true, id: "camp.people.plus-blocked.nobody");
        (roster.Row, roster.Selected).ShouldBe(expected: ("gatherer", "survivor-03"));
        foreach ((string row, string reason) in new[]
        {
            ("unassigned", "camp.people.plus-blocked.nobody"), ("controlled", "camp.people.players-note"),
            ("worker", "camp.people.list-empty"),
        })
        {
            roster.SelectRow(id: row);
            CampJobBoard board = Fixture.View(roster: roster, readback: readback).Board;
            (board.Selected, board.People.Length, board.Heading, board.Empty).ShouldBe(expected: (row, 0,
                    Checks.Title(row: row, count: 0), Fixture.Line(id: reason)));
        }

        roster.Select(id: "survivor-02");
        roster.Reset();
        (roster.Row, roster.Selected).ShouldBe(expected: ("unassigned", null));
    }

    /// <summary>
    /// U-27: only a selection that the player can see decides. The selected person leaves the shown list when it gets a
    /// job, when a player takes it over and when it leaves the camp. Then nobody is selected, the line above the people
    /// asks for a person again, minus on the new job takes the idle holder and not the one that was selected, and the
    /// person who comes back to the list is not selected any more.
    /// </summary>
    [Fact]
    public void PeopleSelect_PersonLeavesTheShownList_IsForgotten()
    {
        JsonElement[] others = [Checks.Person(ordinal: 2, role: "gatherer"), Checks.Person(ordinal: 3)];
        FoundationRunReadback before = Checks.Read(world: Checks.Camp(people: [.. others, Checks.Person(ordinal: 4)]));
        foreach (JsonElement[] now in new JsonElement[][]
        {
            [.. others, Checks.Person(ordinal: 4, role: "gatherer")],
            [.. others, Checks.Person(ordinal: 4, slot: 2)], others,
        })
        {
            var roster = new Roster();
            roster.Select(id: "survivor-04");
            CampRosterView shown = Fixture.View(roster: roster, readback: before);
            Checks.On(view: shown, row: "gatherer", plus: true, survivor: "survivor-04");
            shown.PickHint.ShouldBe(expected: Fixture.Line(id: "camp.people.pick.plus", arguments: ("name",
                    Fixture.Name(ordinal: 4))));
            CampRosterView left = Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(people: now)));
            (roster.Row, roster.Selected).ShouldBe(expected: ("unassigned", null));
            Checks.Listed(view: left).ShouldBe(expected: ["survivor-03"]);
            left.Board.People.ShouldAllBe(elementPredicate: person => !person.Selected);
            left.PickHint.ShouldBe(expected: Fixture.Line(id: "camp.people.pick-hint.plus"));
            CampRosterView back = Fixture.View(roster: roster, readback: before);
            Checks.On(view: back, row: "gatherer", plus: true, survivor: "survivor-03");
        }

        var last = new Roster();
        last.Select(id: "survivor-04");
        _ = Fixture.View(roster: last, readback: before);
        CampRosterView working = Fixture.View(roster: last, readback: Checks.Read(world: Checks.Camp(people: [.. others,
            Checks.Person(ordinal: 4, role: "gatherer", activity: "Eating")])));
        Checks.On(view: working, row: "gatherer", plus: false, survivor: "survivor-02");
    }

    /// <summary>
    /// The answer to a job change names who has which job now, or that it was not completed and why, with the words of
    /// each status: a full job, a missing building, a job that changed meanwhile, a person whose job cannot be changed
    /// now, a player, the money, the place. A person who left keeps its remembered name; one never seen has no words.
    /// </summary>
    [Fact]
    public void PeopleAnswer_JobChange_NamesWhoMovedOrWhy()
    {
        JsonElement cutter = Checks.Person(ordinal: 2, role: "lumberjack");
        (string, object) name = ("name", Fixture.Name(ordinal: 6));
        CampJobBoard moved = Answered(status: "Accepted", people: [Checks.Person(ordinal: 6, role: "lumberjack")]);
        (moved.Result, moved.ResultId).ShouldBe(expected: (Fixture.Line(id: "camp.success.job", arguments: [name,
            ("role", Fixture.RowName(id: "lumberjack"))]), "camp.success.job"));
        (string status, int limit, int? slot, string id, (string, object)[] arguments)[] refusals =
        [
            ("JobFull", 1, null, "camp.people.plus-blocked.full", []),
            ("JobFull", 0, null, "camp.people.plus-blocked.building", [("structure", Fixture.Line(
                    id: "camp.structure.sawmill"))]),
            ("JobChanged", 1, null, "camp.people.job-changed", [name]),
            ("NotEligible", 1, null, "camp.people.job-refused", [name]),
            ("Controlled", 1, 4, "camp.people.job-blocked.controlled", [("slot", 4)]),
            ("InsufficientMoney", 1, null, "camp.money.need", [("price", 10), ("money", 7)]),
            ("OutOfReach", 1, null, "camp.access.main", []), ("SurvivorGone", 1, null, "camp.access.survivor", [name]),
            ("Rejected", 1, null, "camp.error.unavailable", []),
        ];
        foreach ((string status, int limit, int? slot, string id, (string, object)[] arguments) in refusals)
        {
            CampJobBoard board = Answered(status: status, limit: limit, people: [cutter, Checks.Person(ordinal: 6,
                    slot: slot)]);
            (board.Result, board.ResultId).ShouldBe(expected: (Refused(reason: Fixture.Line(id: id,
                    arguments: arguments)), "camp.error.not-completed"), customMessage: status);
        }

        var seen = new Roster();
        _ = Answered(status: "Rejected", people: [Checks.Person(ordinal: 6)], roster: seen);
        Answered(status: "SurvivorGone", people: [cutter], roster: seen).Result.ShouldBe(expected: Refused(
                reason: Fixture.Line(id: "camp.access.survivor", arguments: name)));
        Answered(status: "SurvivorGone", people: [cutter]).Result.ShouldBe(expected: Refused(reason: Fixture.Line(
                id: "camp.error.unavailable")));
    }

    /// <summary>
    /// The acting player away from the main building, on a real host: the scope says so, which closes the window, and
    /// it holds no offer, so no list can be built from it. A refused job change names the place once, also when the
    /// recruit row has the same reason; no host sends that row, so this half is hand-made.
    /// </summary>
    [Fact]
    public void PeopleAway_ActingPlayerOutOfReach_ClosesOrSaysWhy()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = CampTabTests.OpenSolo();
        Model model = CampTabTests.OpenModel(epoch: epoch, tab: CampWindowTab.People);
        CampSaleTests.Away(session: session);
        solo.Update(elapsedMilliseconds: 0);
        FoundationRunReadback real = solo.ReadRunRender().ShouldNotBeNull();
        CampWindowSignal signal = Model.Read(readback: real, epoch: epoch).ShouldNotBeNull();
        signal.AtMainBuilding.ShouldBeFalse();
        model.Observe(signal: signal, epoch: epoch, connected: true).ShouldBe(expected: CampWindowClosing.AccessLost);
        real.Views[Model.CampScope].Rows.Any(predicate: row => Reader.Text(row: row, name: "Kind") is "camp-role"
                or "camp-recruit").ShouldBeFalse();
        Should.Throw<InvalidDataException>(actual: () => CampPeopleHost.Live(roster: new Roster(),
                solo: solo, epoch: epoch)).Message.ShouldBe(expected: "CAMP_ROSTER_SCOPE camp-recruit");
        CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(recruit: "OutOfReach",
                world: Checks.Camp(people: [Checks.Person(ordinal: 6)])), result: Fixture.Answer(terms: Checks.Change(
                        survivor: "survivor-06", role: "gatherer"), status: "OutOfReach"));
        string line = Refused(reason: Fixture.Line(id: "camp.access.main"));
        (view.Header.Reason, view.Header.ReasonId, view.FeedbackId).ShouldBe(expected: (line,
                "camp.error.not-completed", "camp.error.not-completed"));
        Roster.Recruit(view: view).ShouldBeNull();
    }

    /// <summary>
    /// Builds the job list with the answer to the change of survivor 6 to a lumberjack for 10 money. The camp has a
    /// sawmill and the player carries 7.
    /// </summary>
    private static CampJobBoard Answered(string status, IEnumerable<JsonElement> people, int limit = 1,
            Roster? roster = null)
    {
        CampRosterView view = Fixture.View(roster: roster ?? new Roster(), readback: Checks.Read(money: 7,
                world: Checks.Camp(people: people, buildings: ("Sawmill", limit, null))), result: Fixture.Answer(
                        terms: Checks.Change(survivor: "survivor-06", role: "lumberjack", price: 10),
                        status: status));
        view.Header.Reason.ShouldStartWith(expected: view.Board.Result.ShouldNotBeNull() + "\n");
        view.FeedbackId.ShouldBe(expected: view.Board.ResultId);
        return view.Board;
    }

    /// <summary>Words a refused job change: the reason stands inside the sentence without its own full stop.</summary>
    private static string Refused(string reason)
    {
        reason.ShouldEndWith(expected: ".");
        return Fixture.Line(id: "camp.error.not-completed", arguments: [("action", Fixture.Line(
                id: "camp.action.job")), ("reason", reason[..^1])]);
    }
}
