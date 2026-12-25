using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Checks = KingdomZombies.Verification.Tests.CampPeopleChecks;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Host = KingdomZombies.Verification.Tests.CampPeopleHost;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the job list on a real host with a camp of 40 people, and that the host decides every press again
/// (specification 17.9, People tab). The other tests of the list use camps that no host runs.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampJobBoardTests
{
    /// <summary>
    /// The camp of 40 has one row for each job of the list, first the unemployed and last the players. Every person is
    /// in one of them.
    /// </summary>
    [Fact]
    public void FortyPeople_HaveOneRowForEachJob()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = Forty();
        CampRosterView view = Host.Live(roster: new Roster(), solo: solo, epoch: epoch);
        view.Board.Rows.Select(selector: row => (row.Id, row.Count, row.Limit)).ShouldBe(expected:
        [
            ("unassigned", 26, null), ("gatherer", 6, null), ("hunter", 0, null), ("melee-warrior", 0, null),
            ("warrior-archer", 0, null), ("worker", 4, null), ("lumberjack", 2, 2), ("workshop-master", 1, 1),
            (Roster.ControlledGroup, 1, null),
        ]);
        view.Board.Rows.Length.ShouldBe(expected: session.Definitions.Camp.Jobs.Roles.Length + 1);
        Checks.Listed(view: view).Length.ShouldBe(expected: 26);
    }

    /// <summary>
    /// In the camp of 40 the plus of the two jobs of the buildings is off and says that the job is full. Every other
    /// plus names the first unemployed survivor, who is not the player.
    /// </summary>
    [Fact]
    public void FortyPeople_OnlyTheFullJobsHaveNoPlus()
    {
        (FoundationCoordinator solo, _, long epoch) = Forty();
        CampRosterView view = Host.Live(roster: new Roster(), solo: solo, epoch: epoch);
        foreach (string full in (string[])["lumberjack", "workshop-master"])
        {
            Checks.Off(view: view, row: full, plus: true, id: "camp.people.plus-blocked.full");
        }

        foreach (string open in (string[])["gatherer", "hunter", "melee-warrior", "warrior-archer", "worker"])
        {
            Checks.On(view: view, row: open, plus: true, survivor: "survivor-02");
        }
    }

    /// <summary>
    /// An accepted press moves one person: the plus of the gatherers takes one from the unemployed, and the minus of
    /// the lumberjacks gives one back and opens the plus of that job.
    /// </summary>
    [Fact]
    public void FortyPeople_PressesMoveTheCounts()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = Forty();
        var roster = new Roster();
        Press(solo: solo, view: Host.Live(roster: roster, solo: solo, epoch: epoch), row: "gatherer", plus: true)
                .ShouldBe(expected: "Accepted");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 92);
        CampRosterView hired = Host.Live(roster: roster, solo: solo, epoch: epoch);
        Counts(view: hired).ShouldBe(expected: (25, 7, 2));
        Press(solo: solo, view: hired, row: "lumberjack", plus: false).ShouldBe(expected: "Accepted");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 92);
        CampRosterView free = Host.Live(roster: roster, solo: solo, epoch: epoch);
        Counts(view: free).ShouldBe(expected: (26, 7, 1));
        Fixture.Row(view: free, id: "lumberjack").PlusEnabled.ShouldBeTrue();
    }

    /// <summary>
    /// The host looks at the limit again. When another player took the last place of a job a moment ago, the press from
    /// the old picture is refused, takes no money and changes nobody.
    /// </summary>
    [Fact]
    public void LastPlace_IsGone_HostRefusesThePress()
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = Forty();
        var roster = new Roster();
        Press(solo: solo, view: Host.Live(roster: roster, solo: solo, epoch: epoch), row: "workshop-master",
                plus: false).ShouldBe(expected: "Accepted");
        CampRosterView old = Host.Live(roster: roster, solo: solo, epoch: epoch);
        CampRecruitTests.Assign(session: session, role: "workshop-master", ids: "survivor-20");
        Press(solo: solo, view: old, row: "workshop-master", plus: true).ShouldBe(expected: "JobFull");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 100);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").Role.ShouldBe(expected: "unassigned");
    }

    /// <summary>
    /// The wait for the world after an accepted change ends when the window closes. A refused press and an accepted
    /// press of another kind do not end it.
    /// </summary>
    [Fact]
    public void AcceptedChange_IsKeptUntilTheWindowCloses()
    {
        CampWindowRequests requests = CampTabTests.OpenModel(epoch: Fixture.Epoch, tab: CampWindowTab.People).Requests;
        CampWindowOutcome changed = Track(requests: requests, sequence: 1, status: "Accepted", terms: Checks.Change(
                survivor: "survivor-06", role: "gatherer", price: 8));
        _ = Track(requests: requests, sequence: 2, status: "JobFull", terms: Checks.Change(survivor: "survivor-07",
                role: "lumberjack", price: 10));
        _ = Track(requests: requests, sequence: 3, status: "Accepted", terms: new CampWindowTerms(
                kind: Roster.RecruitKind, request: default, subject: "recruit", quantity: 1, price: 20));
        requests.Accepted(kind: Roster.RoleKind).ShouldBe(expected: changed);
        requests.Clear();
        requests.Accepted(kind: Roster.RoleKind).ShouldBeNull();
    }

    /// <summary>
    /// Opens a real solo host with the camp of 40, whose player stands at the main building with 100 money.
    /// </summary>
    private static (FoundationCoordinator solo, FoundationSession session, long epoch) Forty()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource, fixture: CampJobsFixture.Mode);
        solo.Update(elapsedMilliseconds: 0);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        session.Population.Ordinary().Length.ShouldBe(expected: CampJobsFixture.People);
        CampRecruitTests.AtCamp(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo, session, solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>Presses the plus or the minus of a row and gives the answer of the host.</summary>
    private static string Press(FoundationCoordinator solo, CampRosterView view, string row, bool plus)
    {
        CampWindowTerms terms = Roster.Job(view: view, row: row, plus: plus).ShouldNotBeNull(customMessage: row);
        string status = solo.SubmitRunAction(kind: terms.Kind, request: terms.Request).ShouldNotBeNull().status;
        solo.Update(elapsedMilliseconds: 0);
        return status;
    }

    private static CampWindowOutcome Track(CampWindowRequests requests, long sequence, string status,
            CampWindowTerms terms)
    {
        return requests.Track(tab: CampWindowTab.People, terms: terms, receipt: (sequence, status), watermark: 0,
                now: sequence).ShouldNotBeNull();
    }

    private static (int unemployed, int gatherers, int lumberjacks) Counts(CampRosterView view)
    {
        return (Fixture.Row(view: view, id: "unassigned").Count, Fixture.Row(view: view, id: "gatherer").Count,
                Fixture.Row(view: view, id: "lumberjack").Count);
    }
}
