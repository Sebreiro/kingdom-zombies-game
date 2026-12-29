using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the host camp clock (R01, AC-01, AC-02): exact DT-02 phase boundaries, Nightfall and Dawn events, dawn
/// identities in source order, restore without replay, guest convergence, and the TXT-01 HUD clock (UA-5, D-23).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampClockTests
{
    /// <summary>An unstepped session has no scheduled phase; the first step schedules daylight from zero.</summary>
    [Fact]
    public void ClockTracer_FreshSession_SchedulesOnFirstStep()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        Header(session: session).ShouldBe(expected: (1, false, 0L, (long?)null));
        FoundationHudState.ReadClock(world: World(session: session), copy: Copy()).ShouldBeNull();
        session.Step(elapsedMilliseconds: 1000);
        Header(session: session).ShouldBe(expected: (1, false, 0L, (long?)600_000));
        HudStateClockView clock = FoundationHudState.ReadClock(world: World(session: session),
                copy: Copy()).ShouldNotBeNull();
        (clock.Day, clock.Night, clock.Stage, clock.Warning, clock.Text).ShouldBe(
                expected: (1, false, 0, false, "Day 1 · Daylight · Stage 0"));
    }

    /// <summary>Exactly at 600 000 ms the public header and the HUD turn to night.</summary>
    [Fact]
    public void ClockTracer_NightfallBoundary_ReachesHudText()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        Header(session: session).ShouldBe(expected: (1, true, 600_000L, (long?)900_000));
        Events(session: session).ShouldBe(expected: [("Nightfall", 600_000L, "night.1")]);
        FoundationHudState.ReadClock(world: World(session: session), copy: Copy()).ShouldNotBeNull().Text
                .ShouldBe(expected: "Day 1 · Night · Stage 0");
    }

    /// <summary>Only the last 30 s of daylight warn; night and the next daylight do not.</summary>
    [Fact]
    public void HudClock_LastThirtySeconds_WarnsOnlyInDaylight()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        FoundationCampCopy copy = Copy();
        (long at, string text, bool warning)[] expected =
        [
            (569_999, "Day 1 · Daylight · Stage 0", false),
            (570_000, "Day 1 · Night is close · Stage 0", true),
            (599_999, "Day 1 · Night is close · Stage 0", true),
            (600_000, "Day 1 · Night · Stage 0", false),
            (899_999, "Day 1 · Night · Stage 0", false),
            (900_000, "Day 2 · Daylight · Stage 0", false),
        ];
        long elapsed = 0;
        foreach ((long at, string text, bool warning) in expected)
        {
            session.Step(elapsedMilliseconds: at - elapsed);
            elapsed = at;
            HudStateClockView clock = FoundationHudState.ReadClock(world: World(session: session),
                    copy: copy).ShouldNotBeNull();
            (clock.Text, clock.Warning).ShouldBe(expected: (text, warning), customMessage: at.ToString(
                    provider: CultureInfo.InvariantCulture));
        }
    }

    /// <summary>The HUD reads no clock from a missing world, a world without Clock or an unscheduled phase.</summary>
    [Fact]
    public void HudClock_MissingClockOrSchedule_ReadsNull()
    {
        FoundationCampCopy copy = Copy();
        FoundationHudState.ReadClock(world: null, copy: copy).ShouldBeNull();
        using var document = JsonDocument.Parse(json: "{\"Elapsed\":5}");
        FoundationHudState.ReadClock(world: document.RootElement, copy: copy).ShouldBeNull();
        FoundationHudState.ReadClock(world: World(session: SurvivorsInventoryTests.Start()), copy: copy)
                .ShouldBeNull();
    }

    /// <summary>A run's first step processes day 1's opening dawn once and appends no Dawn event.</summary>
    [Fact]
    public void ClockDawn_FirstStep_ProcessesOpeningDawnOnce()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        Clock(session: session).Processed.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 0);
        CampClockState opened = Clock(session: session);
        opened.Processed.ToArray().ShouldBe(expected: DawnIds(day: 1));
        (opened.Day, opened.Night).ShouldBe(expected: (1, false));
        Events(session: session).ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1000);
        Clock(session: session).Processed.ToArray().ShouldBe(expected: DawnIds(day: 1));
        Events(session: session).ShouldBeEmpty();
    }

    /// <summary>One long step splits into day 1, night 1 and day 2 segments at the exact boundaries.</summary>
    [Fact]
    public void ClockSegments_LongStep_SplitsAtEveryBoundary()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 1_000_000);
        Split(session: session, previous: 0, now: 1_000_000).ShouldBe(expected:
        [
            (0, 600_000, 1, false), (600_000, 900_000, 1, true), (900_000, 1_000_000, 2, false),
        ]);
        Split(session: session, previous: 1_000_000, now: 1_000_000).ShouldBeEmpty();
        FoundationSession exact = SurvivorsInventoryTests.Start();
        exact.Step(elapsedMilliseconds: 900_000);
        Split(session: exact, previous: 0, now: 900_000).ShouldBe(expected:
        [
            (0, 600_000, 1, false), (600_000, 900_000, 1, true),
        ]);
    }

    /// <summary>E001: daylight ends exactly at 600 000 ms and night exactly at 900 000 ms, each once.</summary>
    [Fact]
    public void Phase07_E001_PhaseTurnsAtExactBoundaries()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 599_999);
        Turned(session: session, expected: (1, false, 0, 600_000));
        Events(session: session).ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1);
        Turned(session: session, expected: (1, true, 600_000, 900_000));
        Events(session: session).ShouldBe(expected: [("Nightfall", 600_000L, "night.1")]);
        session.Step(elapsedMilliseconds: 299_999);
        Turned(session: session, expected: (1, true, 600_000, 900_000));
        Dawns(session: session).ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1);
        Turned(session: session, expected: (2, false, 900_000, 1_500_000));
        Events(session: session).ShouldBe(expected: [("Dawn", 900_000L, "dawn.2")]);
        Clock(session: session).Processed.ToArray().ShouldBe(expected: DawnIds(day: 2));
    }

    /// <summary>E002: one step, a hundred even steps and steps around each boundary reach one clock state.</summary>
    [Fact]
    public void Phase07_E002_SplitStepsMatchOneStep()
    {
        FoundationSession whole = SurvivorsInventoryTests.Start();
        whole.Step(elapsedMilliseconds: 1_000_000);
        FoundationSession even = SurvivorsInventoryTests.Start();
        for (int step = 0; step < 100; step++)
        {
            even.Step(elapsedMilliseconds: 10_000);
        }

        FoundationSession uneven = SurvivorsInventoryTests.Start();
        long elapsed = 0;
        foreach (long at in new long[] { 599_999, 600_000, 600_001, 899_999, 900_000, 900_001, 1_000_000 })
        {
            uneven.Step(elapsedMilliseconds: at - elapsed);
            elapsed = at;
        }

        string expected = State(session: whole);
        expected.ShouldBe(expected: "2|False|900000|1500000|" + string.Join(separator: ",", value: DawnIds(day: 2)));
        State(session: even).ShouldBe(expected: expected);
        State(session: uneven).ShouldBe(expected: expected);
        CampClockState clock = Clock(session: whole);
        (1_000_000 - clock.PhaseStartedAt, clock.PhaseEndsAt - clock.PhaseStartedAt).ShouldBe(
                expected: (100_000L, (long?)600_000));
        var fractional = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host",
                actorId: "host-wire", secret: "run", read: Read(edits:
                [
                    (TimePath, "\"daylightSeconds\": 600", "\"daylightSeconds\": 0.0015"),
                    (TimePath, "\"eveningLeadSeconds\": 45", "\"eveningLeadSeconds\": 0.001"),
                ]));
        RunCampClock.Duration(definitions: fractional.Definitions, night: false).ShouldBe(expected: 2);
        fractional.Step(elapsedMilliseconds: 1);
        Header(session: fractional).ShouldBe(expected: (1, false, 0L, (long?)2));
        fractional.Step(elapsedMilliseconds: 1);
        Header(session: fractional).ShouldBe(expected: (1, true, 2L, (long?)300_002));
    }

    /// <summary>E003: a restore is never a dawn, and a dawn already processed never replays after a restore.</summary>
    [Fact]
    public void Phase07_E003_RestoredClockNeverReplaysDawn()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 899_999);
        FoundationSession restored = CampSeamTests.Load(data: session.CaptureRunSnapshot());
        Dawns(session: restored).ShouldBeEmpty();
        Clock(session: restored).Processed.ToArray().ShouldBe(expected: DawnIds(day: 1));
        restored.Step(elapsedMilliseconds: 1);
        Dawns(session: restored).ShouldBe(expected: [900_000L]);
        Clock(session: restored).Processed.ToArray().ShouldBe(expected: DawnIds(day: 2));
        byte[] after = restored.CaptureRunSnapshot();
        FoundationSession again = CampSeamTests.Load(data: after);
        again.CaptureRunSnapshot().ShouldBe(expected: after);
        again.Step(elapsedMilliseconds: 1);
        Dawns(session: again).ShouldBe(expected: [900_000L]);
        Clock(session: again).Processed.ToArray().ShouldBe(expected: DawnIds(day: 2));
        Clock(session: again).Day.ShouldBe(expected: 2);
        CampClockState clock = Clock(session: again);
        (string kind, long at, string subject)[] events = Events(session: again);
        again.TryReplaceRunWorld(candidate: CampSeamTests.Root(session: again).World).ShouldBeTrue();
        Clock(session: again).ShouldBeSameAs(expected: clock);
        Events(session: again).ShouldBe(expected: events);
    }

    /// <summary>
    /// U-04: a day and a night of 30 minutes. A run that is saved in the first second of a phase and opened again ends
    /// the phase at the same moment as the run that went on.
    /// </summary>
    [Fact]
    public void Clock_ThirtyMinutePhases_SurviveARestore()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host",
                actorId: "host-wire", secret: "run", read: Read(edits:
                [
                    ("content/config/time.json", "\"daylightSeconds\": 600", "\"daylightSeconds\": 1800"),
                    ("content/config/time.json", "\"nightSeconds\": 300", "\"nightSeconds\": 1800"),
                ]));
        session.Step(elapsedMilliseconds: 500);
        FoundationSession day = SavedRunTests.Again(session: session);
        foreach (FoundationSession run in new[] { session, day })
        {
            Header(session: run).ShouldBe(expected: (1, false, 0L, (long?)1_800_000));
            run.Step(elapsedMilliseconds: 1_799_499);
            Header(session: run).ShouldBe(expected: (1, false, 0L, (long?)1_800_000));
            run.Step(elapsedMilliseconds: 1);
            Header(session: run).ShouldBe(expected: (1, true, 1_800_000L, (long?)3_600_000));
        }

        session.Step(elapsedMilliseconds: 500);
        FoundationSession night = SavedRunTests.Again(session: session);
        foreach (FoundationSession run in new[] { session, night })
        {
            run.Step(elapsedMilliseconds: 1_799_499);
            Header(session: run).ShouldBe(expected: (1, true, 1_800_000L, (long?)3_600_000));
            run.Step(elapsedMilliseconds: 1);
            Header(session: run).ShouldBe(expected: (2, false, 3_600_000L, (long?)5_400_000));
            Dawns(session: run).ShouldBe(expected: [3_600_000L]);
        }
    }

    /// <summary>
    /// E004 (host and one guest, D-27): an open guest camp request and a guest command neither pause nor advance the
    /// clock; the guest's own zero-time exchanges republish without advancing it.
    /// </summary>
    [Fact]
    public void Phase07_E004_PeersConvergeOnOneHostClock()
    {
        Func<string, int, byte[]?> read = Read(edits:
        [
            (TimePath, "\"daylightSeconds\": 600", "\"daylightSeconds\": 2"),
            (TimePath, "\"nightSeconds\": 300", "\"nightSeconds\": 1"),
            (TimePath, "\"eveningLeadSeconds\": 45", "\"eveningLeadSeconds\": 1"),
        ]);
        var room = new SurvivorsPublicationTests.Room(read: read);
        FoundationCoordinator second = room.Join(sender: 2);
        second.RequestRunCamp(open: true).ShouldBeTrue();
        _ = second.SubmitRunAction(kind: "camp-build", request: JsonSerializer.SerializeToElement(value: new object()));
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        var solo = FoundationSession.CreateFromResources(sessionId: "solo", playerId: "host",
                actorId: "host-wire", secret: "solo", read: read);
        solo.Step(elapsedMilliseconds: CampSeamTests.Root(session: host).ElapsedMilliseconds);
        Dictionary<long, string> published = [];
        for (int step = 0; step < 10; step++)
        {
            room.Exchange(sender: 2, guest: second, elapsed: step < 8 ? 500 : 0);
            solo.Step(elapsedMilliseconds: step < 8 ? 500 : 0);
            Publish(published: published, session: host);
            room.Exchange(sender: 2, guest: second);
            Publish(published: published, session: host);
        }

        CampSeamTests.Root(session: host).ElapsedMilliseconds.ShouldBe(expected: 4000);
        Header(session: host).ShouldBe(expected: (2, false, 3000L, (long?)5000));
        Events(session: host).ShouldBe(expected: [("Nightfall", 2000L, "night.1"), ("Dawn", 3000L, "dawn.2")]);
        State(session: solo).ShouldBe(expected: State(session: host));
        foreach (FoundationCoordinator guest in new[] { second })
        {
            FoundationRunReadback readback = guest.ReadRunRender().ShouldNotBeNull();
            JsonElement world = readback.World.ShouldNotBeNull();
            world.GetProperty(propertyName: "Elapsed").GetInt64().ShouldBe(expected: 4000);
            ClockText(world: world).ShouldBe(expected: published[readback.Roster.Revision]);
            ClockText(world: world).ShouldBe(expected: ClockText(world: World(session: host)));
        }
    }

    /// <summary>E165: a dawn over an empty, wildlife-free camp records identities and changes nothing else.</summary>
    [Fact]
    public void Phase07_E165_EmptyDawnRecordsIdentitiesOnly()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host",
                actorId: "host-wire", secret: "run", read: Read(edits:
                [
                    ("content/config/run.json", "\"livingWildlifeCap\": 24,", "\"livingWildlifeCap\": 0,"),
                    ("content/config/food-wildlife.json", "\"livingCap\": 24,", "\"livingCap\": 0,"),
                ]));
        session.Definitions.Camp.Opening.LivingWildlifeCap.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = CampSeamTests.Root(session: session);
        long elapsed = root.ElapsedMilliseconds;
        RunCamp camp = root.Camp.WithResources(resources: root.Camp.Resources.WithPlants(plants: []))
                .WithClock(clock: new CampClockState(day: 1, night: true, phaseStartedAt: elapsed,
                        phaseEndsAt: elapsed + 1, processed: root.Camp.Clock.Processed));
        CampBundle result = RunCampClock.Advance(candidate: new CampBundle(camp: camp,
                population: root.Population, inventory: root.Inventory, world: root.World, combat: root.Combat),
                interval: new CampInterval(previous: elapsed, now: elapsed + 1, definitions: root.Definitions));
        result.Camp.Clock.Processed.ToArray().ShouldBe(expected: DawnIds(day: 2));
        (result.Camp.Clock.Day, result.Camp.Clock.Night).ShouldBe(expected: (2, false));
        result.Camp.Events.Skip(count: camp.Events.Length).Select(selector: item => (item.Kind, item.At, item.Subject))
                .ShouldBe(expected: [(CampEventKind.Dawn, elapsed + 1, "dawn.2")]);
        result.Inventory.Items.Select(selector: item => (item.Id, item.Quantity)).ShouldBe(
                expected: root.Inventory.Items.Select(selector: item => (item.Id, item.Quantity)));
        result.Population.Survivors.Select(selector: item => item.Id).ShouldBe(
                expected: root.Population.Survivors.Select(selector: item => item.Id));
        result.World.Defenses.ShouldBe(expected: root.World.Defenses);
        result.World.Hostiles.ShouldBe(expected: root.World.Hostiles);
        result.Camp.Resources.Plants.ShouldBeEmpty();
        result.Camp.Resources.Animals.ToArray().ShouldBe(expected: [.. camp.Resources.Animals]);
    }

    /// <summary>E166: dawn events follow the authored order, and a partial restore completes only the rest.</summary>
    [Fact]
    public void Phase07_E166_DawnEventsFollowSourceOrder()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        Outstanding(session: session).ShouldBe(expected: Ids(day: 1, events: [.. RunCampDefinitions.KnownDawnEvents]));
        string[] reordered =
        [
            "advance-day", "introduce-wildlife", "refill-plants", "autosave", "update-stage",
            "retreat-eligible-zombies",
        ];
        FoundationSession configured = SurvivorsInventoryTests.Configured(
                oldValue: EventsLine(events: [.. RunCampDefinitions.KnownDawnEvents]),
                newValue: EventsLine(events: reordered), config: TimePath);
        Outstanding(session: configured).ShouldBe(expected: Ids(day: 1, events: reordered));
        session.Step(elapsedMilliseconds: 900_000);
        byte[] full = session.CaptureRunSnapshot();
        JsonObject edited = JsonNode.Parse(utf8Json: full).ShouldNotBeNull().AsObject();
        CampSeamTests.Section(root: edited, name: "Clock")["Processed"] =
                new JsonArray("dawn.2.advance-day", "dawn.2.update-stage");
        FoundationSession partial = CampSeamTests.Load(data: Encoding.UTF8.GetBytes(s: edited.ToJsonString()));
        Outstanding(session: partial).ShouldBe(expected: Ids(day: 2,
                events: ["refill-plants", "introduce-wildlife", "retreat-eligible-zombies", "autosave"]));
        partial.Step(elapsedMilliseconds: 1);
        Clock(session: partial).Processed.ToArray().ShouldBe(expected: DawnIds(day: 2));
        Clock(session: partial).Day.ShouldBe(expected: 2);
        Dawns(session: partial).ShouldBe(expected: [900_000L]);
        FoundationSession complete = CampSeamTests.Load(data: full);
        Outstanding(session: complete).ShouldBeEmpty();
        complete.Step(elapsedMilliseconds: 1);
        Clock(session: complete).Processed.ToArray().ShouldBe(expected: DawnIds(day: 2));
        Dawns(session: complete).ShouldBe(expected: [900_000L]);
    }

    internal const string TimePath = "content/config/time.json";

    internal static FoundationCampCopy Copy()
    {
        return FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01");
    }

    internal static JsonElement World(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world;
    }

    internal static (int day, bool night, long started, long? ends) Header(FoundationSession session)
    {
        return HeaderOf(world: World(session: session));
    }

    internal static (int day, bool night, long started, long? ends) HeaderOf(JsonElement world)
    {
        JsonElement clock = world.GetProperty(propertyName: "Clock");
        JsonElement ends = clock.GetProperty(propertyName: "PhaseEndsAt");
        return (clock.GetProperty(propertyName: "Day").GetInt32(), clock.GetProperty(propertyName: "Night")
                .GetBoolean(), clock.GetProperty(propertyName: "PhaseStartedAt").GetInt64(),
                ends.ValueKind == JsonValueKind.Null ? null : ends.GetInt64());
    }

    internal static (string kind, long at, string subject)[] Events(FoundationSession session)
    {
        return EventsOf(world: World(session: session));
    }

    internal static (string kind, long at, string subject)[] EventsOf(JsonElement world)
    {
        return [.. world.GetProperty(propertyName: "CampEvents").EnumerateArray()
                .Select(selector: row => (row.GetProperty(propertyName: "Kind").GetString() ?? "",
                        row.GetProperty(propertyName: "At").GetInt64(),
                        row.GetProperty(propertyName: "Subject").GetString() ?? ""))];
    }

    internal static CampClockState Clock(FoundationSession session)
    {
        return CampSeamTests.Root(session: session).Camp.Clock;
    }

    internal static string[] DawnIds(int day)
    {
        return [.. RunCampDefinitions.KnownDawnEvents.Select(selector: item => RunCampClock.DawnEventId(day: day,
                dawnEvent: item)).Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Serves the embedded content with exact text replacements in the named documents.</summary>
    internal static Func<string, int, byte[]?> Read(params (string path, string oldValue, string newValue)[] edits)
    {
        return (path, _) =>
        {
            using Stream stream = typeof(FoundationSession).Assembly.GetManifestResourceStream(name: path)
                    ?? throw new InvalidOperationException(message: path);
            using var reader = new StreamReader(stream: stream);
            string contents = reader.ReadToEnd();
            foreach ((string file, string oldValue, string newValue) in edits.Where(predicate: edit =>
                    StringComparer.Ordinal.Equals(x: edit.path, y: path)))
            {
                contents.Contains(value: oldValue, comparisonType: StringComparison.Ordinal).ShouldBeTrue(
                        customMessage: file + ": " + oldValue);
                contents = contents.Replace(oldValue: oldValue, newValue: newValue,
                        comparisonType: StringComparison.Ordinal);
            }

            return Encoding.UTF8.GetBytes(s: contents);
        };
    }

    private static void Turned(FoundationSession session, (int day, bool night, long started, long? ends) expected)
    {
        Header(session: session).ShouldBe(expected: expected);
        ClockHeaderRow header = RunCampClock.Header(camp: CampSeamTests.Root(session: session).Camp);
        (header.Day, header.Night, header.PhaseStartedAt, header.PhaseEndsAt).ShouldBe(expected: expected);
    }

    private static long[] Dawns(FoundationSession session)
    {
        return [.. Events(session: session).Where(predicate: item => StringComparer.Ordinal.Equals(x: item.kind,
                y: "Dawn")).Select(selector: item => item.at)];
    }

    private static string State(FoundationSession session)
    {
        CampClockState clock = Clock(session: session);
        return string.Join(separator: "|", values: [clock.Day.ToString(provider: CultureInfo.InvariantCulture),
            clock.Night ? "True" : "False", clock.PhaseStartedAt.ToString(provider: CultureInfo.InvariantCulture),
            clock.PhaseEndsAt?.ToString(provider: CultureInfo.InvariantCulture) ?? "null",
            string.Join(separator: ",", values: clock.Processed)]);
    }

    private static (long from, long to, int day, bool night)[] Split(FoundationSession session, long previous,
            long now)
    {
        return [.. RunCampClock.Segments(state: Clock(session: session), interval: new CampInterval(
                previous: previous, now: now, definitions: session.Definitions)).Select(selector: item =>
                        (item.From, item.To, item.Day, item.Night))];
    }

    private static string[] Outstanding(FoundationSession session)
    {
        return [.. RunCampClock.Outstanding(state: Clock(session: session), definitions: session.Definitions)];
    }

    private static string[] Ids(int day, string[] events)
    {
        return [.. events.Select(selector: item => RunCampClock.DawnEventId(day: day, dawnEvent: item))];
    }

    private static void Publish(Dictionary<long, string> published, FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        published[roster.Revision] = ClockText(world: world);
    }

    private static string ClockText(JsonElement world)
    {
        return HeaderOf(world: world).ToString() + string.Join(separator: ";",
                values: EventsOf(world: world).Select(selector: item => item.ToString()));
    }

    private static string EventsLine(string[] events)
    {
        return "\"dawnEvents\": [" + string.Join(separator: ", ", values: events.Select(selector: item =>
                "\"" + item + "\"")) + "]";
    }
}
