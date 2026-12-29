using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the clock of the campaign: every dusk and dawn of the camp clock reaches it once, in order and at its exact
/// instant.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignClockTests
{
    /// <summary>
    /// E016: 1 ms before a boundary nothing acts. At the boundary and 1 ms after it the boundary acted once. The
    /// stage changes with the dawn of day 4.
    /// </summary>
    [Theory]
    [InlineData(600_000, 1, true, 0)]
    [InlineData(900_000, 2, false, 0)]
    [InlineData(1_500_000, 2, true, 0)]
    [InlineData(1_800_000, 3, false, 0)]
    [InlineData(2_700_000, 4, false, 1)]
    public void Phase08_E016_Boundary_ActsAtItsInstantAndNotBefore(long boundary, int day, bool night, int stage)
    {
        FoundationSession session = Before(session: CampaignRootTests.Authored(), boundary: boundary, day: day,
                night: night);
        (int night, int dawn) before = Markers(session: session);
        before.ShouldBe(expected: (day - 1, night ? day : day - 1));
        session.Step(elapsedMilliseconds: 999);
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: boundary - 1);
        Markers(session: session).ShouldBe(expected: before);
        Stage(session: session).ShouldBe(expected: 0);
        (int night, int dawn) after = night ? (day, before.dawn) : (before.night, day);
        RunPublication previous = Root(session: session);
        session.Step(elapsedMilliseconds: 1);
        Crossed(previous: previous, session: session).ShouldBe(expected: [(day, night, boundary)]);
        Markers(session: session).ShouldBe(expected: after);
        Stage(session: session).ShouldBe(expected: stage);
        previous = Root(session: session);
        session.Step(elapsedMilliseconds: 1);
        Crossed(previous: previous, session: session).ShouldBeEmpty();
        Markers(session: session).ShouldBe(expected: after);
        Stage(session: session).ShouldBe(expected: stage);
    }

    /// <summary>
    /// E017: one step over a dusk and the next dawn takes the dusk first and the dawn second, and gives the same
    /// markers, waves, trigger number and camp clock as two steps. The first night has no wave. In the second one the
    /// dusk brings waves, and the dawn ends them and sends their zombies home: in the other order they would still be
    /// there and attack.
    /// </summary>
    [Fact]
    public void Phase08_E017_DuskAndDawnInOneStep_ActInOrder()
    {
        FoundationSession night = Before(session: CampaignRootTests.Authored(), boundary: 1_500_000, day: 2,
                night: true);
        RunPublication dusk = Root(session: night);
        dusk.Campaign.Zombies.ShouldBeEmpty();
        night.Step(elapsedMilliseconds: 302_000);
        Crossed(previous: dusk, session: night).ShouldBe(expected: [(2, true, 1_500_000), (3, false, 1_800_000)]);
        RunCampaign morning = Root(session: night).Campaign;
        morning.NextTrigger.ShouldBe(expected: dusk.Campaign.NextTrigger + 2);
        morning.Waves.ShouldBeEmpty();
        morning.LastZombie.ShouldBe(expected: 12);
        morning.Zombies.Where(predicate: row => SurvivorsMeleeTests.Survivor(session: night, id: row.Id).Health > 0)
                .Select(selector: row => row.Mode).Distinct().ShouldBe(expected: [ZombieMode.Retreat]);

        FoundationSession whole = Before(session: CampaignRootTests.Authored(), boundary: 600_000, day: 1,
                night: true);
        FoundationSession split = Before(session: CampaignRootTests.Authored(), boundary: 600_000, day: 1,
                night: true);
        RunPublication previous = Root(session: whole);
        whole.Step(elapsedMilliseconds: 302_000);
        split.Step(elapsedMilliseconds: 151_000);
        Markers(session: split).ShouldBe(expected: (1, 1));
        split.Step(elapsedMilliseconds: 151_000);
        Crossed(previous: previous, session: whole).ShouldBe(expected: [(1, true, 600_000), (2, false, 900_000)]);
        Markers(session: whole).ShouldBe(expected: (1, 2));
        Markers(session: split).ShouldBe(expected: (1, 2));
        RunPublication one = Root(session: whole);
        RunPublication two = Root(session: split);
        one.ElapsedMilliseconds.ShouldBe(expected: 901_000);
        one.Campaign.NextTrigger.ShouldBe(expected: two.Campaign.NextTrigger);
        JsonSerializer.Serialize(value: one.Campaign.Waves).ShouldBe(expected: JsonSerializer.Serialize(
                value: two.Campaign.Waves));
        Clock(session: whole).ShouldBe(expected: Clock(session: split));
        Clock(session: whole).ShouldBe(expected: "2|False|900000|1500000|" + string.Join(separator: ",",
                value: CampClockTests.DawnIds(day: 2)));
    }

    /// <summary>
    /// E018: a step of 0 ms and a command change no marker, also when a boundary lies exactly at the present instant.
    /// The dawn that opens day 1 is no new dawn.
    /// </summary>
    [Fact]
    public void Phase08_E018_EmptyStep_ChangesNoMarker()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Markers(session: session).ShouldBe(expected: (0, 1));
        session.Step(elapsedMilliseconds: 0);
        RunPublication opened = Root(session: session);
        opened.Camp.Clock.Processed.ToArray().ShouldBe(expected: CampClockTests.DawnIds(day: 1));
        session.Step(elapsedMilliseconds: 1000);
        Crossed(previous: opened, session: session).ShouldBeEmpty();
        Markers(session: session).ShouldBe(expected: (0, 1));

        _ = Before(session: session, boundary: 600_000, day: 1, night: true);
        session.Step(elapsedMilliseconds: 1000);
        Markers(session: session).ShouldBe(expected: (1, 1));
        CampOrderTests.Seed(session: session, edit: root =>
                CampaignRootTests.Section(root: root)["LastNightDay"] = 0);
        session.Step(elapsedMilliseconds: 0);
        Markers(session: session).ShouldBe(expected: (0, 1));
        long revision = Root(session: session).Snapshot.Revision;
        session.TryReplaceRunWorld(candidate: Root(session: session).World).ShouldBeTrue();
        Root(session: session).Snapshot.Revision.ShouldBe(expected: revision + 1);
        Markers(session: session).ShouldBe(expected: (0, 1));
    }

    /// <summary>
    /// E019: the camp records the events of a dawn in the order of the table, each once, and the campaign takes the
    /// same dawn once in the same moment. Events that a partial snapshot still misses bring no second dawn.
    /// </summary>
    [Fact]
    public void Phase08_E019_DawnEvents_KeepTheirOrderAndActOnce()
    {
        FoundationSession session = Before(session: CampaignRootTests.Authored(), boundary: 900_000, day: 2,
                night: false);
        RunCampClock.Outstanding(state: new CampClockState(day: 2, night: false, phaseStartedAt: 900_000,
                phaseEndsAt: 1_500_000, processed: []), definitions: session.Definitions).ShouldBe(expected:
        [
            "dawn.2.advance-day", "dawn.2.update-stage", "dawn.2.refill-plants", "dawn.2.introduce-wildlife",
            "dawn.2.retreat-eligible-zombies", "dawn.2.autosave",
        ]);
        session.Step(elapsedMilliseconds: 1001);
        Markers(session: session).ShouldBe(expected: (1, 2));
        Root(session: session).Camp.Clock.Processed.ToArray().ShouldBe(expected: CampClockTests.DawnIds(day: 2));
        Dawns(session: session).ShouldBe(expected: 1);
        CampOrderTests.Seed(session: session, edit: root => CampSeamTests.Section(root: root,
                name: "Clock")["Processed"] = new JsonArray("dawn.2.advance-day", "dawn.2.update-stage"));
        RunPublication partial = Root(session: session);
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).Camp.Clock.Processed.ToArray().ShouldBe(expected: CampClockTests.DawnIds(day: 2));
        Crossed(previous: partial, session: session).ShouldBeEmpty();
        Markers(session: session).ShouldBe(expected: (1, 2));
        Dawns(session: session).ShouldBe(expected: 1);
    }

    /// <summary>
    /// E020: a phase length with a part of a millisecond rounds up once, and the campaign acts at the instant of the
    /// camp clock.
    /// </summary>
    [Fact]
    public void Phase08_E020_FractionalPhases_RoundUpOnce()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host", actorId: "actor",
                secret: "run", read: CampCoherenceTests.Reconfigured(edits:
                [
                    (CampClockTests.TimePath, "\"daylightSeconds\": 600,", "\"daylightSeconds\": 599.9995,"),
                    (CampClockTests.TimePath, "\"nightSeconds\": 300,", "\"nightSeconds\": 299.9991,"),
                ]));
        session.Definitions.Camp.Time.DaylightMilliseconds.ShouldBe(expected: 599_999.5m);
        session.Definitions.Camp.Time.NightMilliseconds.ShouldBe(expected: 299_999.1m);
        foreach ((long boundary, int day, bool night) in new[] { (600_000L, 1, true), (900_000L, 2, false) })
        {
            _ = Before(session: session, boundary: boundary, day: day, night: night);
            (int night, int dawn) before = Markers(session: session);
            session.Step(elapsedMilliseconds: 999);
            Markers(session: session).ShouldBe(expected: before);
            RunPublication previous = Root(session: session);
            session.Step(elapsedMilliseconds: 1);
            Markers(session: session).ShouldBe(expected: night ? (day, before.dawn) : (before.night, day));
            Crossed(previous: previous, session: session).ShouldBe(expected: [(day, night, boundary)]);
            Root(session: session).Camp.Clock.PhaseStartedAt.ShouldBe(expected: boundary);
        }
    }

    /// <summary>
    /// E021: the markers and the processed dawn events survive a restore, and the same dawn acts no second time after
    /// it, neither in a step nor when its own interval is settled again.
    /// </summary>
    [Fact]
    public void Phase08_E021_Markers_SurviveARestore()
    {
        FoundationSession session = Before(session: CampaignRootTests.Authored(), boundary: 900_000, day: 2,
                night: false);
        RunPublication previous = Root(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Markers(session: session).ShouldBe(expected: (1, 2));
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampSeamTests.Load(data: captured);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        foreach (long duration in new[] { 0, 1 })
        {
            restored.Step(elapsedMilliseconds: duration);
            Markers(session: restored).ShouldBe(expected: (1, 2));
            Root(session: restored).Camp.Clock.Processed.ToArray().ShouldBe(expected:
                    CampClockTests.DawnIds(day: 2));
        }

        RunPublication root = Root(session: session);
        var again = new CampaignFrame(moment: CampaignRootTests.Moment(root: previous, duration: 1000,
                candidate: RunCampPolicy.Of(root: root), campaign: root.Campaign));
        Crossed(previous: previous, session: session).ShouldBe(expected: [(2, false, 900_000)]);
        CampaignClock.Due(campaign: root.Campaign, clock: root.Camp.Clock, interval: again.Moment.Interval)
                .ShouldBeEmpty();
        CampaignClock.Cross(frame: again).ShouldBeSameAs(expected: again);
    }

    /// <summary>
    /// E022: with a second player the markers move once at each boundary of the host clock. The guest has no session,
    /// so it has no campaign, and what it receives has no marker.
    /// </summary>
    [Fact]
    public void Phase08_E022_OneHostClock_ServesEveryPlayer()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Reconfigured(edits:
        [
            (CampClockTests.TimePath, "\"daylightSeconds\": 600,", "\"daylightSeconds\": 2,"),
            (CampClockTests.TimePath, "\"nightSeconds\": 300,", "\"nightSeconds\": 1,"),
            (CampClockTests.TimePath, "\"eveningLeadSeconds\": 45", "\"eveningLeadSeconds\": 1"),
        ]));
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = room.Host.Session.ShouldNotBeNull();
        host.Snapshot.Participants.Length.ShouldBe(expected: 2);
        List<(int night, int dawn)> seen = [Markers(session: host)];
        while (Root(session: host).ElapsedMilliseconds < 3500)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 250);
            seen.Add(item: Markers(session: host));
            room.Exchange(sender: 2, guest: guest);
            seen.Add(item: Markers(session: host));
        }

        seen.Distinct().ShouldBe(expected: [(0, 1), (1, 1), (1, 2)]);
        seen.ShouldBeInOrder();
        guest.Session.ShouldBeNull();
        string received = guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetRawText();
        received.ShouldContain(expected: "\"PhaseStartedAt\"");
        received.ShouldNotContain(expected: "LastNightDay");
        received.ShouldNotContain(expected: "LastDawnDay");
    }

    /// <summary>
    /// A step over more boundaries than the camp clock splits lists the newest ones, in order.
    /// </summary>
    [Fact]
    public void Due_VeryLongStep_KeepsTheNewestInOrder()
    {
        RunPublication root = Root(session: CampaignRootTests.Authored());
        var clock = new CampClockState(day: 1001, night: false, phaseStartedAt: 900_000_000,
                phaseEndsAt: 900_600_000, processed: []);
        ImmutableArray<(int day, bool night, long at)> found = CampaignClock.Due(campaign: root.Campaign,
                clock: clock, interval: SessionRevisions.TickInterval(current: root, now: 900_000_001));
        found.Length.ShouldBeInRange(from: RunCamp.MaximumEvents, to: RunCamp.MaximumEvents + 4);
        found.Select(selector: row => row.at).ShouldBeInOrder();
        found.TakeLast(count: 2).ShouldBe(expected: [(1000, true, 899_700_000), (1001, false, 900_000_000)]);
    }

    /// <summary>The stage follows the day: stages start on days 1, 4, 7, 10 and 13, and the last one stays.</summary>
    [Fact]
    public void Stage_OfADay_FollowsTheTable()
    {
        foreach ((int day, int stage) in new[]
        {
            (1, 0), (3, 0), (4, 1), (6, 1), (7, 2), (9, 2), (10, 3), (12, 3), (13, 4), (14, 4), (1000, 4),
        })
        {
            CampaignStage.Of(definitions: RunDefinitions.Default, day: day).ShouldBe(expected: stage);
        }
    }

    /// <summary>
    /// Restores the session to 1 s before the dusk or dawn that starts a phase of the given day, as if the run had
    /// come there by play: the earlier boundaries acted, and the camp did its work of that day.
    /// </summary>
    internal static FoundationSession Before(FoundationSession session, long boundary, int day, bool night)
    {
        session.Step(elapsedMilliseconds: 1);
        int today = night ? day : day - 1;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            root["Elapsed"] = boundary - 1000;
            JsonObject clock = CampSeamTests.Section(root: root, name: "Clock");
            clock["Day"] = today;
            clock["Night"] = !night;
            clock["PhaseStartedAt"] = boundary - RunCampClock.Duration(definitions: session.Definitions,
                    night: !night);
            clock["PhaseEndsAt"] = boundary;
            clock["Processed"] = new JsonArray(items: [.. CampClockTests.DawnIds(day: today)
                    .Select(selector: id => (JsonNode)id)]);
            JsonObject resources = CampSeamTests.Section(root: root, name: "Resources");
            resources["PlantDay"] = today;
            resources["WildlifeDay"] = today;
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["LastNightDay"] = day - 1;
            campaign["LastDawnDay"] = today;
        });
        return session;
    }

    /// <summary>Lists the boundaries that acted between an earlier root and the present one.</summary>
    private static ImmutableArray<(int day, bool night, long at)> Crossed(RunPublication previous,
            FoundationSession session)
    {
        RunPublication root = Root(session: session);
        return CampaignClock.Due(campaign: previous.Campaign, clock: root.Camp.Clock,
                interval: SessionRevisions.TickInterval(current: previous, now: root.ElapsedMilliseconds));
    }

    private static (int night, int dawn) Markers(FoundationSession session)
    {
        RunCampaign campaign = Root(session: session).Campaign;
        return (campaign.LastNightDay, campaign.LastDawnDay);
    }

    private static int Stage(FoundationSession session)
    {
        return CampaignStage.Of(definitions: session.Definitions, day: Root(session: session).Camp.Clock.Day);
    }

    private static int Dawns(FoundationSession session)
    {
        return Root(session: session).Camp.Events.Count(predicate: item => item.Kind == CampEventKind.Dawn);
    }

    private static string Clock(FoundationSession session)
    {
        CampClockState clock = Root(session: session).Camp.Clock;
        return FormattableString.Invariant(formattable: $"{clock.Day}|{clock.Night}|{clock.PhaseStartedAt}|")
                + FormattableString.Invariant(formattable: $"{clock.PhaseEndsAt}|")
                + string.Join(separator: ",", values: clock.Processed);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }
}
