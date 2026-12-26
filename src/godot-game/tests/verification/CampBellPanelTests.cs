using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the bell in the tab of the main building and the two notices of an alarm (specification 17.9): the button
/// works only when a ring does something, and each player reads once that an alarm started and once that it ended.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBellPanelTests
{
    /// <summary>
    /// In a calm camp the button rings for a player at the main building. The request is empty and its subject is no
    /// site.
    /// </summary>
    [Fact]
    public void Calm_ButtonRings()
    {
        CampBellView bell = Build(alarm: false, status: "Accepted");
        (bell.Text, bell.Enabled, bell.State, bell.Quiet).ShouldBe(expected: (Fixture.Line(id: "camp.bell.ring"), true,
                Fixture.Line(id: "camp.bell.state.calm"), true));
        CampWindowTerms terms = bell.Terms.ShouldNotBeNull();
        (terms.Kind, terms.Subject, terms.Request.GetRawText(), terms.Price).ShouldBe(
                expected: ("camp-bell", "camp-bell", "{}", 0));
        bell = Build(alarm: false, status: null);
        (bell.Text, bell.Enabled, bell.State, bell.Quiet).ShouldBe(expected: (Fixture.Line(id: "camp.bell.ring"),
                false, Fixture.Line(id: "camp.access.main"), false));
        bell.Terms.ShouldBeNull();
    }

    /// <summary>
    /// The button is off during an alarm, whether the world, the action row or the answer to the ring says it first.
    /// </summary>
    [Fact]
    public void Alarm_ButtonIsOff()
    {
        CampWindowSubmission ring = CampPanels.Sent(kind: "camp-bell", subject: "camp-bell");
        foreach (CampBellView bell in (CampBellView[])
        [
            Build(alarm: true, status: "Accepted"), Build(alarm: false, status: "AlarmActive"),
            Build(alarm: true, status: null), Build(alarm: false, status: "Accepted", result: "Accepted", sent: ring),
            Build(alarm: false, status: "Accepted", result: "AlarmActive", sent: ring),
        ])
        {
            (bell.Text, bell.Enabled, bell.State, bell.Quiet).ShouldBe(expected: (Fixture.Line(id: "camp.bell.on"),
                    false, Fixture.Line(id: "camp.bell.state.alarm"), false));
            bell.Terms.ShouldBeNull();
        }
    }

    /// <summary>
    /// While a ring has no answer, the button says so. Another request turns it off without a word. A refusal is told
    /// and the player can ring again, and the answer to another press is no answer of the bell.
    /// </summary>
    [Fact]
    public void Ring_IsAnswered()
    {
        CampWindowSubmission ring = CampPanels.Sent(kind: "camp-bell", subject: "camp-bell");
        CampWindowSubmission other = CampPanels.Sent(kind: "camp-craft", subject: "right.workshop.1|IT-25");
        string calm = Fixture.Line(id: "camp.bell.state.calm");
        string text = Fixture.Line(id: "camp.bell.ring");
        foreach ((CampBellView bell, string label, bool enabled, string state) in new[]
        {
            (Build(alarm: true, status: "Accepted", inFlight: ring), Fixture.Line(id: "camp.pending.bell"), false,
                    calm),
            (Build(alarm: false, status: "Accepted", inFlight: other), text, false, calm),
            (Build(alarm: false, status: "Accepted", result: "OutOfReach", sent: ring), text, true,
                    Fixture.Line(id: "camp.access.main")),
            (Build(alarm: false, status: "Accepted", result: "NotEligible", sent: ring), text, true,
                    Fixture.Line(id: "camp.error.unavailable")),
            (Build(alarm: false, status: "Accepted", result: "Destroyed", sent: ring), text, true,
                    Fixture.Line(id: "camp.bell.state.destroyed")),
            (Build(alarm: false, status: "Destroyed"), text, false, Fixture.Line(id: "camp.bell.state.destroyed")),
            (Build(alarm: false, status: "Accepted", result: "Accepted", sent: other), text, true, calm),
        })
        {
            (bell.Text, bell.Enabled, bell.State, bell.Terms is not null).ShouldBe(
                    expected: (label, enabled, state, enabled));
        }
    }

    /// <summary>A ring during an alarm counts as accepted, but no other request does with that answer.</summary>
    [Theory]
    [InlineData("camp-bell", "Accepted", true)]
    [InlineData("camp-bell", "AlarmActive", true)]
    [InlineData("camp-bell", "OutOfReach", false)]
    [InlineData("camp-craft", "AlarmActive", false)]
    public void Answer_AlarmActive_IsGoodForTheBell(string kind, string status, bool accepted)
    {
        new CampWindowOutcome(submission: CampPanels.Sent(kind: kind, subject: kind), status: status, at: 0).Accepted
                .ShouldBe(expected: accepted);
    }

    /// <summary>The flag of the alarm is not known without a world and without the row of the main building.</summary>
    [Fact]
    public void Flag_ComesFromTheMainBuilding()
    {
        CampBellLines.Alarm(world: null).ShouldBeNull();
        CampBellLines.Alarm(world: Fixture.World(people: [])).ShouldBeNull();
        CampBellLines.Alarm(world: World(alarm: false)).ShouldBe(expected: false);
        CampBellLines.Alarm(world: World(alarm: true)).ShouldBe(expected: true);
    }

    /// <summary>
    /// A player reads one notice for each start and each end. The first flag after joining is no news, a frame without
    /// the flag changes nothing, and another run begins anew.
    /// </summary>
    [Fact]
    public void Notice_ComesOnceForEachChange()
    {
        var watch = new CampAlarmWatch();
        foreach ((bool? alarm, string? run, string? notice) in new (bool?, string?, string?)[]
        {
            (null, "one", null), (false, "one", null), (true, "one", "camp.bell.active"), (true, "one", null),
            (null, "one", null), (true, "one", null), (false, "one", "camp.bell.ended"), (false, "one", null),
            (true, "two", null), (false, "two", "camp.bell.ended"), (true, null, null), (true, "two", null),
            (false, "two", "camp.bell.ended"),
        })
        {
            watch.Observe(alarm: alarm, run: run).ShouldBe(expected: notice);
        }
    }

    private static JsonElement World(bool alarm)
    {
        return Fixture.World(people: [], sites: [Fixture.Site(id: "main", kind: "Main")],
                works: [Fixture.Works(id: "main", kind: "Main", places: 9, alarm: alarm)]);
    }

    /// <summary>Builds the bell; a null status means that the host sent no row for it.</summary>
    private static CampBellView Build(bool alarm, string? status, CampWindowSubmission? inFlight = null,
            string? result = null, CampWindowSubmission? sent = null)
    {
        ImmutableArray<CampOrderOffer> rows = status is null ? []
                : [CampPanels.Offer(kind: "camp-bell", target: "main", status: status)];
        return CampBellLines.Build(copy: Fixture.English, world: World(alarm: alarm), rows: rows, inFlight: inFlight,
                result: result is null ? null : new CampWindowOutcome(submission: sent.ShouldNotBeNull(),
                        status: result, at: 0));
    }
}
