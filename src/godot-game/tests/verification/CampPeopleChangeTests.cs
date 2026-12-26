using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Checks = KingdomZombies.Verification.Tests.CampPeopleChecks;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Host = KingdomZombies.Verification.Tests.CampPeopleHost;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what happens around one job change: the host refuses a press on an old picture and takes no money (U-28),
/// the buttons wait until the world shows the accepted change and no longer than ten seconds (U-27), and the list
/// says who moves next and why a person of a stopped building waits (U-33).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeopleChangeTests
{
    /// <summary>
    /// U-28 on the real host: two presses from one picture of the camp name the same person. The first one gets the
    /// job and is paid. The second one names a job that the person no longer has, so the host answers JobChanged,
    /// takes no money and changes nothing, and the list says that the job changed. The same holds for two minus
    /// presses.
    /// </summary>
    [Fact]
    public void PeopleJob_OldPicture_RefusedWithoutPayment()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = CampTabTests.OpenSolo();
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        solo.Update(elapsedMilliseconds: 0);
        var roster = new Roster();
        CampRosterView old = Host.Live(roster: roster, solo: solo, epoch: epoch);
        CampWindowTerms first = Roster.Job(view: old, row: "gatherer", plus: true).ShouldNotBeNull();
        CampWindowTerms second = Roster.Job(view: old, row: "worker", plus: true).ShouldNotBeNull();
        (first.Subject, second.Subject).ShouldBe(expected: ("survivor-02/gatherer", "survivor-02/worker"));
        Send(solo: solo, epoch: epoch, terms: first).Status.ShouldBe(expected: "Accepted");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 42);
        CampWindowOutcome late = Send(solo: solo, epoch: epoch, terms: second);
        late.Status.ShouldBe(expected: "JobChanged");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 42);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").Role.ShouldBe(expected: "gatherer");
        CampRosterView told = Host.Live(roster: roster, solo: solo, epoch: epoch, result: late);
        string reason = Fixture.Line(id: "camp.people.job-changed", arguments: ("name", Fixture.Name(ordinal: 2)));
        told.Board.Result.ShouldBe(expected: Fixture.Line(id: "camp.error.not-completed", arguments:
                [("action", Fixture.Line(id: "camp.action.job")), ("reason", reason[..^1])]));
        CampWindowTerms take = Roster.Job(view: told, row: "gatherer", plus: false).ShouldNotBeNull();
        Send(solo: solo, epoch: epoch, terms: take).Status.ShouldBe(expected: "Accepted");
        Send(solo: solo, epoch: epoch, terms: take).Status.ShouldBe(expected: "JobChanged");
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").Role.ShouldBe(expected: "unassigned");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 42);
        CampEventKind[] kinds = [.. CampSaleTests.Events(session: session).Select(selector: item => item.Kind)];
        kinds.Count(predicate: kind => kind == CampEventKind.Payment).ShouldBe(expected: 1);
        kinds.Count(predicate: kind => kind == CampEventKind.JobAssigned).ShouldBe(expected: 2);
    }

    /// <summary>
    /// U-27: after the host accepted a change, every plus and minus stays off while the world still shows the old job,
    /// also when the notice is gone, and only the row that changes says so. The wait ends ten seconds after the answer
    /// at the latest.
    /// </summary>
    [Fact]
    public void PeopleGuard_AcceptedChange_WaitsForTheWorldTenSecondsAtMost()
    {
        CampWindowOutcome changed = Accepted(at: 1000, watermark: 0);
        FoundationRunReadback old = Checks.Read(world: Checks.Camp(people: [Checks.Person(ordinal: 2, role: "hunter"),
            Checks.Person(ordinal: 6), Checks.Person(ordinal: 7)]));
        foreach (long now in new[] { 1000L, 10_999L })
        {
            CampRosterView view = Fixture.View(roster: new Roster(), readback: old, changed: changed, now: now);
            foreach (CampJobRow row in view.Board.Rows.Where(predicate: row => row.Buttons))
            {
                Checks.Off(view: view, row: row.Id, plus: true, id: "camp.pending.job");
                Checks.Off(view: view, row: row.Id, plus: false, id: "camp.pending.job");
            }

            view.Board.Rows.Where(predicate: row => Reader.Same(left: row.NoteId, right: "camp.pending.job"))
                    .Select(selector: row => row.Id).ShouldBe(expected: ["gatherer"]);
            view.Board.Result.ShouldBeNull();
        }

        CampRosterView open = Fixture.View(roster: new Roster(), readback: old, changed: changed, now: 11_000);
        Checks.On(view: open, row: "gatherer", plus: true, survivor: "survivor-06");
        Checks.On(view: open, row: "hunter", plus: false, survivor: "survivor-02");
    }

    /// <summary>
    /// The wait ends at once when the world shows the new job, when an event after the request says that a later change
    /// of the same person won, and when the person is gone. An event of another person or one from before the request
    /// does not end it.
    /// </summary>
    [Fact]
    public void PeopleGuard_WorldCatchesUp_OpensTheList()
    {
        CampWindowOutcome changed = Accepted(at: 0, watermark: 7);
        (string name, JsonElement[] people, JsonElement[] events, bool open)[] cases =
        [
            ("the old world", Six(role: "unassigned"), [], false),
            ("the new job", Six(role: "gatherer"), [], true),
            ("a later change", Six(role: "unassigned"), [Assigned(id: 8, survivor: "survivor-06")], true),
            ("an event before the request", Six(role: "unassigned"), [Assigned(id: 7, survivor: "survivor-06")], false),
            ("an event of somebody else", Six(role: "unassigned"), [Assigned(id: 8, survivor: "survivor-07")], false),
            ("the person left", [Checks.Person(ordinal: 7)], [], true),
        ];
        foreach ((string name, JsonElement[] people, JsonElement[] events, bool open) in cases)
        {
            CampRosterView view = Fixture.View(roster: new Roster(), readback: Checks.Read(world: Fixture.World(
                    people: people, events: events)), changed: changed, now: 1);
            Fixture.Row(view: view, id: "worker").PlusEnabled.ShouldBe(expected: open, customMessage: name);
        }
    }

    /// <summary>
    /// A guest's request that the host refuses frees the buttons with the answer: the list is closed while the request
    /// waits, and with the refusal it is open again although the world did not change. The refusal is never kept as an
    /// accepted change.
    /// </summary>
    [Fact]
    public void PeopleGuard_RefusedAnswer_OpensTheListAtOnce()
    {
        FoundationRunReadback camp = Checks.Read(world: Checks.Camp(people: Six(role: "unassigned")));
        Model model = CampTabTests.OpenModel(epoch: Fixture.Epoch, tab: CampWindowTab.People);
        CampRosterView view = Fixture.View(roster: new Roster(), readback: camp);
        model.Requests.Track(tab: CampWindowTab.People, terms: Roster.Job(view: view, row: "gatherer", plus: true)
                .ShouldNotBeNull(), receipt: (4, "Pending"), watermark: 0, now: 0).ShouldBeNull();
        CampRosterView waiting = Fixture.View(roster: new Roster(), readback: camp, inFlight: model.InFlight);
        Checks.Off(view: waiting, row: "gatherer", plus: true, id: "camp.pending.job");
        CampWindowOutcome refused = model.Requests.Resolve(feedback: (4, "JobChanged", false), now: 10)
                .ShouldNotBeNull();
        (model.InFlight, model.Requests.Accepted(kind: "camp-role")).ShouldBe(expected: (null, null));
        CampRosterView again = Fixture.View(roster: new Roster(), readback: camp, result: refused,
                inFlight: model.InFlight, changed: model.Requests.Accepted(kind: "camp-role"), now: 10);
        Checks.On(view: again, row: "gatherer", plus: true, survivor: "survivor-06");
        Checks.Note(view: again, row: "gatherer", id: "camp.people.job-note", arguments: ("price", 8));
        again.Board.ResultId.ShouldBe(expected: "camp.error.not-completed");
    }

    /// <summary>
    /// The line above the people says what selecting a person does: the row of the unemployed gives the next job, a job
    /// row gives up a holder, and with a selected person the line names it. The players are never taken, so their row
    /// has no such line, and neither has an empty one.
    /// </summary>
    [Fact]
    public void PeoplePickHint_SelectedRow_SaysWhoMovesNext()
    {
        FoundationRunReadback camp = Checks.Read(world: Checks.Camp(people: [Checks.Person(ordinal: 1, slot: 1),
            Checks.Person(ordinal: 2, role: "hunter"), Checks.Person(ordinal: 6)]));
        foreach ((string row, string? person, string? expected) in new[]
        {
            ("unassigned", null, Fixture.Line(id: "camp.people.pick-hint.plus")),
            ("unassigned", "survivor-06", Fixture.Line(id: "camp.people.pick.plus", arguments: ("name",
                    Fixture.Name(ordinal: 6)))),
            ("hunter", null, Fixture.Line(id: "camp.people.pick-hint.minus")),
            ("hunter", "survivor-02", Fixture.Line(id: "camp.people.pick.minus", arguments: ("name",
                    Fixture.Name(ordinal: 2)))),
            ("controlled", null, null), ("controlled", "survivor-01", null), ("worker", null, null),
        })
        {
            var roster = new Roster();
            roster.SelectRow(id: row);
            if (person is not null)
            {
                roster.Select(id: person);
            }

            Fixture.View(roster: roster, readback: camp).PickHint.ShouldBe(expected: expected, customMessage: row + " "
                    + person);
        }
    }

    /// <summary>
    /// U-33: when the host says that a building stands still, a person at its work reads that there is no room for the
    /// goods, and an idle one with that job that it waits until the way is clear. Another activity keeps its line, and
    /// so does everybody else: a person at the other sawmill, a job without a building, a building that nothing stops.
    /// </summary>
    [Fact]
    public void PeopleActivity_StoppedBuilding_SaysWhyThePersonWaits()
    {
        (string kind, int limit, string? waiting)[] stopped = [("Sawmill", 2, "Room"), ("Sawmill", 2, null),
            ("Workshop", 1, "Route")];
        (string kind, int limit, string? waiting)[] running = [("Sawmill", 2, null), ("Workshop", 1, null)];
        foreach ((string role, string activity, string? target, string line, string calm) in new[]
        {
            ("lumberjack", "Sawing", "sawmill.1", "no-room", "sawing"),
            ("lumberjack", "Sawing", "sawmill.2", "sawing", "sawing"),
            ("lumberjack", "Idle", null, "no-way", "idle"),
            ("lumberjack", "Eating", null, "eating", "eating"),
            ("workshop-master", "Crafting", "workshop.3", "no-room", "crafting"),
            ("workshop-master", "Idle", null, "no-way", "idle"),
            ("gatherer", "Idle", null, "idle", "idle"),
        })
        {
            JsonElement[] people = [Checks.Person(ordinal: 2, role: role, activity: activity, target: target)];
            foreach (((string, int, string?)[] buildings, string expected) in new[] { (stopped, line), (running,
                    calm) })
            {
                var roster = new Roster();
                roster.SelectRow(id: role);
                Fixture.View(roster: roster, readback: Checks.Read(world: Checks.Camp(people: people,
                        buildings: buildings))).Board.People.Single().Activity.ShouldBe(expected: Fixture.Line(
                                id: "camp.activity." + expected), customMessage: role + " " + activity + " " + target);
            }
        }
    }

    /// <summary>
    /// In the evening a zombie near the door may keep the lumberjacks inside a full sawmill. The host then says that
    /// danger stops it, and the people inside read that too, not that they have no room for the goods.
    /// </summary>
    [Theory]
    [InlineData("Danger", "staying-inside")]
    [InlineData("Room", "no-room")]
    public void PeopleActivity_CrewInsideAStoppedSawmill_NamesTheReasonOfTheHost(string waiting, string line)
    {
        var roster = new Roster();
        roster.SelectRow(id: "lumberjack");
        JsonElement camp = Checks.Camp(people: [Checks.Person(ordinal: 2, role: "lumberjack", activity: "Sawing",
                target: "sawmill.1")], buildings: [("Sawmill", 2, waiting)]);
        Fixture.View(roster: roster, readback: Checks.Read(world: camp)).Board.People.Single().Activity.ShouldBe(
                expected: Fixture.Line(id: "camp.activity." + line));
    }

    /// <summary>
    /// Gives the change of survivor 6 to a gatherer as the request tracker keeps it after the host accepted it and the
    /// notice was dismissed.
    /// </summary>
    private static CampWindowOutcome Accepted(long at, long watermark)
    {
        Model model = CampTabTests.OpenModel(epoch: Fixture.Epoch, tab: CampWindowTab.People);
        _ = model.Requests.Track(tab: CampWindowTab.People, terms: Checks.Change(survivor: "survivor-06",
                role: "gatherer", price: 8), receipt: (1, "Accepted"), watermark: watermark, now: at);
        model.Requests.Dismiss(tab: CampWindowTab.People);
        model.Requests.Result(tab: CampWindowTab.People, now: at).ShouldBeNull();
        return model.Requests.Accepted(kind: "camp-role").ShouldNotBeNull();
    }

    /// <summary>Sends terms to the real host and gives its answer, tracked as the window tracks it.</summary>
    private static CampWindowOutcome Send(FoundationCoordinator solo, long epoch, CampWindowTerms terms)
    {
        CampWindowOutcome answer = CampTabTests.OpenModel(epoch: epoch, tab: CampWindowTab.People).Requests.Track(
                tab: CampWindowTab.People, terms: terms, receipt: solo.SubmitRunAction(kind: terms.Kind,
                        request: terms.Request), watermark: 0, now: 0).ShouldNotBeNull();
        solo.Update(elapsedMilliseconds: 0);
        return answer;
    }

    /// <summary>Makes survivor 6 with a job and survivor 7 without one.</summary>
    private static JsonElement[] Six(string role)
    {
        return [Checks.Person(ordinal: 6, role: role), Checks.Person(ordinal: 7)];
    }

    /// <summary>Makes the camp event of a job change.</summary>
    private static JsonElement Assigned(long id, string survivor)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = id,
            Kind = "JobAssigned",
            At = 0,
            Subject = survivor,
        });
    }
}
