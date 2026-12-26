using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;
using Align = KingdomZombies.Foundation.World.PresentationTextAlignment;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using CampAudio = KingdomZombies.Foundation.Camp.Audio.FoundationCampAudio;
using Cue = KingdomZombies.Foundation.Camp.Cues.CampCue;
using CueKind = KingdomZombies.Foundation.Camp.Cues.CampCueKind;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using State = KingdomZombies.Foundation.Camp.Cues.FoundationCampCueState;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the engine-free camp world cue and art model (B-12, UIC-11, D-15 to D-18, UA-7, UA-13) against real
/// coordinators and seeded public worlds with 07-05's field names: work bars, waiting markers, interruption cues,
/// their once-per-event ledger (E155), geometry and clamp, the produced-art choice and the 07-25 sound triggers.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorldCueTests
{
    /// <summary>
    /// Tracer: a real solo coordinator walks to left.tower.1 and buys its frame; the produced frame part is chosen,
    /// the waiting marker shows until a worker arrives, then the cream work bar shows within 20 u of the local
    /// survivor and disappears beyond it.
    /// </summary>
    [Fact]
    public void WorldCueTracer_BoughtTower_ShowsWaitingThenWorkBar()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        var state = new State();
        FoundationCoordinator solo = Ordinary();
        _ = CampSaleTests.Carry(session: SurvivorsPublicationTests.Session(coordinator: solo), definitionId: "IT-01",
                quantity: 40);
        FoundationRunReadback near = Walk(coordinator: solo, direction: -1,
                until: distance => distance <= 3000);
        Build(state: state, copy: copy, readback: near, art: art).ShouldBeEmpty();
        solo.SubmitRunAction(kind: "camp-build", request: JsonSerializer.SerializeToElement(value: new
        {
            Site = Tower,
            Price = 40,
        })).ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
        solo.Update(elapsedMilliseconds: 0);
        FoundationRunReadback bought = solo.ReadRunRender().ShouldNotBeNull();
        CampCueSite frame = Row(readback: bought);
        (frame.State, frame.Workers).ShouldBe(expected: ("Frame", 0));
        CampArtPart part = art.Structure(site: frame).ShouldNotBeNull();
        (part.Pack, part.Key).ShouldBe(expected: ("defenses", "tower-1-frame"));
        Cue waiting = Build(state: state, copy: copy, readback: bought, art: art).ShouldHaveSingleItem();
        (waiting.Kind, waiting.Subject, waiting.CopyId, waiting.Label, waiting.Glyph).ShouldBe(
                expected: (CueKind.Waiting, Tower, "camp.cue.waiting", "Waiting", "o"));
        (waiting.Frame.Width, waiting.Frame.Height).ShouldBe(expected: (96, 32));
        waiting.Frame.X.ShouldBe(expected: (int)Math.Round(value: Anchor(readback: bought, x: frame.X) - 48,
                mode: MidpointRounding.AwayFromZero));
        (waiting.Frame.Y + waiting.Frame.Height).ShouldBe(expected: 540 - 240 - 8);
        Inside(cue: waiting);
        CampCrew.Workers(session: SurvivorsPublicationTests.Session(coordinator: solo));
        FoundationRunReadback working = Staffed(coordinator: solo);
        CampCueSite row = Row(readback: working);
        Cue bar = Build(state: state, copy: copy, readback: working, art: art).ShouldHaveSingleItem();
        (bar.Kind, bar.Subject, bar.CopyId, bar.Label, bar.Fill).ShouldBe(
                expected: (CueKind.Work, Tower, "camp.cue.building", "Building", "#E6DCC8"));
        bar.Fraction.ShouldBe(expected: row.WorkDone.ShouldNotBeNull() / row.WorkTotal.ShouldNotBeNull());
        (bar.Frame.Width, bar.Frame.Height).ShouldBe(expected: (96, 40));
        FoundationRunReadback away = Walk(coordinator: solo, direction: 1, until: distance => distance > 20_000);
        Build(state: state, copy: copy, readback: away, art: art).ShouldNotContain(
                elementPredicate: cue => StringComparer.Ordinal.Equals(x: cue.Subject, y: Tower));
    }

    /// <summary>
    /// UA-7: an ordered site shows its cue while the local survivor is within exactly 20 u (inclusive), never beyond
    /// it, never without a local survivor or its Actors row, and never for a site without an order.
    /// </summary>
    [Fact]
    public void WorldCueRange_LocalSurvivor_InclusiveTwentyUnits()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        object[] sites = [Site(id: Wall, kind: "Wall", x: -25_000, state: "Frame", order: "Construction",
                orderTier: 1, done: 4, total: 20, workers: 1, health: 62.5, maximum: 250)];
        Cue cue = Cues(copy: copy, art: art, world: World(sites: sites, actorX: -5_000)).ShouldHaveSingleItem();
        (cue.Kind, cue.Subject, cue.Fraction).ShouldBe(expected: (CueKind.Work, Wall, 0.2));
        Cues(copy: copy, art: art, world: World(sites: sites, actorX: -4_999)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: World(sites: sites, actorX: -45_000)).ShouldHaveSingleItem();
        Cues(copy: copy, art: art, world: World(sites: sites, actorX: -45_001)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: World(sites: sites, actorX: -5_000), local: null).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: World(sites: sites, actorX: null)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: null).ShouldBeEmpty();
        object[] idle = [Site(id: Wall, kind: "Wall", x: -25_000, state: "Completed", health: 250, maximum: 250)];
        Cues(copy: copy, art: art, world: World(sites: idle, actorX: -25_000)).ShouldBeEmpty();
        State.WorkRangeSubunits.ShouldBe(expected: 20_000);
    }

    /// <summary>
    /// A frame draws its target tier's produced frame part, or the damaged frame below 25 % health
    /// (newFrameMaxHealthFraction), and its anchor top is that part's atlas height × AuthoredArtScale.
    /// </summary>
    [Fact]
    public void WorldCueArt_TowerFrame_UsesProducedFramePart()
    {
        Art art = Packaged();
        ImmutableDictionary<string, int> heights = Heights(path: "packs/defenses.json");
        foreach (string kind in new[] { "Wall", "Tower" })
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                string key = kind.ToLowerInvariant() + "-" + tier + "-frame";
                CampCueSite intact = FrameRow(kind: kind, tier: tier, health: 250);
                CampCueSite damaged = FrameRow(kind: kind, tier: tier, health: 249.9);
                art.Structure(site: intact).ShouldNotBeNull().Key.ShouldBe(expected: key);
                art.Structure(site: damaged).ShouldNotBeNull().Key.ShouldBe(expected: key + "-damaged");
                art.TopPixels(site: intact).ShouldBe(expected: heights[key] * 2);
                art.TopPixels(site: damaged).ShouldBe(expected: heights[key + "-damaged"] * 2);
                heights.ShouldContainKey(key: key + "-damaged");
            }
        }
    }

    /// <summary>
    /// Upgrade, Rebuild and Clearing bars read their TXT-01 labels with cream worker-second fractions; a work done
    /// above the work total fails closed.
    /// </summary>
    [Fact]
    public void WorldCueLabels_OrderKinds_UseCatalogRows()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        (object Row, string Label)[] cases =
        [
            (Site(id: Wall, tier: 1, health: 250, maximum: 250, order: "Upgrade", orderTier: 2, done: 15, total: 30,
                    workers: 1), "Upgrading"),
            (Site(id: Wall, tier: 1, state: "Destroyed", order: "Rebuild", orderTier: 1, done: 15, total: 30,
                    workers: 2), "Rebuilding"),
            (Site(id: Clearing, kind: "Clearing", tier: 0, state: "Unbuilt", order: "Clearing", done: 15, total: 30,
                    workers: 1), "Clearing"),
        ];
        foreach ((object row, string label) in cases)
        {
            Cue cue = Cues(copy: copy, art: art, world: World(sites: [row], actorX: -25_000)).ShouldHaveSingleItem();
            (cue.Kind, cue.Label, cue.Fill, cue.Fraction).ShouldBe(expected: (CueKind.Work, label, "#E6DCC8", 0.5));
            State.CopyIds.Contains(item: cue.CopyId, equalityComparer: StringComparer.Ordinal).ShouldBeTrue();
            copy.Text(id: cue.CopyId).ShouldBe(expected: label);
        }

        Reject(build: () => Cues(copy: copy, art: art, world: World(sites: [Site(id: Wall, tier: 1, health: 250,
                maximum: 250, order: "Upgrade", orderTier: 2, done: 31, total: 30, workers: 1)], actorX: -25_000)));
    }

    /// <summary>D-16, UA-13: a paid repair reads Paid repair and fills with the health colour.</summary>
    [Fact]
    public void WorldCueRepair_HealthBar_FallsAndRises()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        Cue cue = Cues(copy: copy, art: art, world: World(sites: [Repairing(health: 1120)], actorX: -25_000))
                .ShouldHaveSingleItem();
        (cue.Kind, cue.Label, cue.Fill, cue.CopyId).ShouldBe(
                expected: (CueKind.Work, "Paid repair", "#A8301F", "camp.cue.repair"));
        cue.Fraction.ShouldNotBeNull().ShouldBe(expected: 0.8, tolerance: 1e-12);
        Math.Round(value: Cues(copy: copy, art: art, world: World(sites: [Repairing(health: 1000)], actorX: -25_000))
                .ShouldHaveSingleItem().Fraction.ShouldNotBeNull(), digits: 3).ShouldBe(expected: 0.714);
        Cues(copy: copy, art: art, world: World(sites: [Repairing(health: 1399.999)], actorX: -25_000))
                .ShouldHaveSingleItem().Fraction.ShouldNotBeNull().ShouldBeLessThan(expected: 1);
    }

    /// <summary>
    /// UIC-11: cues sit 8 px above their anchors, stack upward in ordinal order and clamp into (24, 136, 1232, 504),
    /// never reaching the action row at y 648. A tier 3 main building is now 62 world px tall (specification 17.3), so
    /// its cue sits 8 px above it; the risen actor's cue still rests on the top edge of the box.
    /// </summary>
    [Fact]
    public void WorldCueBox_Anchors_ClampAndStack()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        object main = Site(id: "main", kind: "Main", side: "Center", x: 0, tier: 3, health: 3000, maximum: 3200,
                order: "Repair", workers: 1);
        Cue repair = Cues(copy: copy, art: art, world: World(sites: [main], actorX: 0)).ShouldHaveSingleItem();
        repair.Frame.Y.ShouldBe(expected: 337);
        Cues(copy: copy, art: art, world: World(sites: [Staffed(id: Wall, x: -39_375)], actorX: -39_375))
                .ShouldHaveSingleItem().Frame.X.ShouldBe(expected: 24);
        Cues(copy: copy, art: art, world: World(sites: [Staffed(id: Wall, x: 39_375)], actorX: 39_375))
                .ShouldHaveSingleItem().Frame.X.ShouldBe(expected: 1160);
        object[] pair = [Staffed(id: Wall, x: -7000, kind: "Tower"), Staffed(id: Tower, x: -5000, kind: "Tower")];
        ImmutableArray<Cue> stacked = Cues(copy: copy, art: art, world: World(sites: pair, actorX: -6000));
        Cue tower = stacked.Single(predicate: cue => StringComparer.Ordinal.Equals(x: cue.Subject, y: Tower));
        Cue wall = stacked.Single(predicate: cue => StringComparer.Ordinal.Equals(x: cue.Subject, y: Wall));
        (tower.Frame.X - wall.Frame.X).ShouldBe(expected: 80);
        (tower.Frame.Y + tower.Frame.Height).ShouldBe(expected: 540 - 240 - 8);
        wall.Frame.Y.ShouldBe(expected: tower.Frame.Y - 4 - wall.Frame.Height);
        object[] high = [new { Id = Owner, X = 0m, Y = 0m }, new { Id = Second, X = 1000m, Y = 20_000m }];
        Cue raised = Cues(copy: copy, art: art, world: World(sites: [], actorX: null, actors: high,
                events: [Event(id: 1, kind: "InterruptedDanger", at: 5000, subject: Second)])).ShouldHaveSingleItem();
        raised.Frame.Y.ShouldBe(expected: 136);
        foreach (Cue cue in stacked.Append(element: repair).Append(element: raised))
        {
            Inside(cue: cue);
            (cue.Frame.Y + cue.Frame.Height).ShouldBeLessThan(expected: 648);
        }
    }

    /// <summary>
    /// The frame of a workshop is lower than the name of a player in front of it (y 387 to 419), so its sign and its
    /// work bar move up over that name with 4 px between them. A name beside them moves neither.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void WorldCueBox_NameOfAPlayer_StaysReadable(int workers)
    {
        object site = Site(id: "left.workshop.1", kind: "Workshop", side: "Left", x: 0, tier: 0, state: "Frame",
                health: 75, maximum: 300, order: "Construction", orderTier: 1, done: 1, total: 50, workers: workers);
        JsonElement world = World(sites: [site], actorX: 0);
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        var name = new Rect(x: 592, y: 387, width: 96, height: 32);
        Cue alone = Cues(copy: copy, art: art, world: world).ShouldHaveSingleItem();
        alone.Frame.Intersects(other: name).ShouldBeTrue(customMessage: "the picture is lower than the name");
        Cue over = Cues(copy: copy, art: art, world: world, names: name).ShouldHaveSingleItem();
        over.Frame.ShouldBe(expected: alone.Frame with { Y = 387 - 4 - alone.Frame.Height });
        Cues(copy: copy, art: art, world: world, names: name with { X = 700 }).ShouldHaveSingleItem()
                .Frame.ShouldBe(expected: alone.Frame);
    }

    /// <summary>
    /// D-17: a committed InterruptedDanger or InterruptedNightfall shows a 2 s cue above an on-screen survivor, also
    /// for a spectator; an off-screen or missing actor and an unrelated event kind show none.
    /// </summary>
    [Fact]
    public void WorldCueInterrupt_CommittedEvent_ShowsTwoSeconds()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        object[] danger = [Event(id: 7, kind: "InterruptedDanger", at: 5000, subject: Second)];
        Cue cue = Cues(copy: copy, art: art, world: Pair(events: danger)).ShouldHaveSingleItem();
        (cue.Kind, cue.Glyph, cue.Label, cue.Emphasis, cue.Subject, cue.EventId).ShouldBe(
                expected: (CueKind.Danger, "!", "Danger", true, Second, (long?)7));
        (cue.Frame.Y + cue.Frame.Height).ShouldBe(expected: 540 - 152 - 8);
        Cue night = Cues(copy: copy, art: art, world: Pair(events: [Event(id: 8, kind: "InterruptedNightfall",
                at: 5000, subject: Second)])).ShouldHaveSingleItem();
        (night.Kind, night.Glyph, night.Label, night.Emphasis).ShouldBe(
                expected: (CueKind.Nightfall, "o", "Nightfall", false));
        var state = new State();
        Build(state: state, copy: copy, art: art, world: Pair(events: danger)).ShouldHaveSingleItem();
        Build(state: state, copy: copy, art: art, world: Pair(events: danger, elapsed: 6999)).ShouldHaveSingleItem();
        Build(state: state, copy: copy, art: art, world: Pair(events: danger, elapsed: 7000)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: Pair(events: danger, secondX: -41_000)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: Pair(events: danger, secondX: 41_000)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: Pair(events: danger, secondX: null)).ShouldBeEmpty();
        Cues(copy: copy, art: art, world: Pair(events: danger), local: null).ShouldHaveSingleItem();
        Cues(copy: copy, art: art, world: Pair(events: [Event(id: 9, kind: "Payment", at: 5000, subject: Second)]))
                .ShouldBeEmpty();
    }

    /// <summary>
    /// Twelve people who flee close together get one sign and not a tower of twelve, and each of them stays in the
    /// list of the visible cues. Somebody farther away than one sign is wide gets an own sign beside it, and another
    /// kind of interruption stands over it.
    /// </summary>
    [Fact]
    public void WorldCueInterrupt_PeopleCloseTogether_ShareOneSign()
    {
        string[] crowd = [.. Enumerable.Range(start: 1, count: 12).Select(selector: index => "survivor-"
                + index.ToString(format: "D2", provider: CultureInfo.InvariantCulture))];
        const string Far = "survivor-13";
        const string Late = "survivor-14";
        object[] actors = [.. crowd.Select(selector: (id, index) => new { Id = id, X = 100m * index, Y = 0m }),
            new { Id = Far, X = 6000m, Y = 0m }, new { Id = Late, X = 0m, Y = 0m }];
        object[] events = [.. crowd.Append(element: Far).Select(selector: (id, index) => Event(id: index + 1,
                kind: "InterruptedDanger", at: 5000, subject: id)),
            Event(id: 20, kind: "InterruptedNightfall", at: 5000, subject: Late)];
        var state = new State();
        ImmutableArray<Cue> cues = Build(state: state, copy: CampTabTests.English(), art: Packaged(),
                world: World(sites: [], actorX: null, events: events, actors: actors));
        cues.Select(selector: cue => cue.Subject).ShouldBe(expected: [.. crowd, Far, Late]);
        state.Shown.Count.ShouldBe(expected: 14);
        ImmutableArray<Cue> drawn = [.. cues.Where(predicate: cue => !cue.Shared)];
        drawn.Select(selector: cue => (cue.Subject, cue.Frame.Y)).ShouldBe(expected:
                [(crowd[0], 348), (Far, 348), (Late, 312)]);
        cues.Where(predicate: cue => cue.Shared).ShouldAllBe(elementPredicate: cue => cue.Frame == drawn[0].Frame);
    }

    /// <summary>
    /// At the edge of the screen the box moves a sign inwards. Two people whose signs meet only there share one sign.
    /// </summary>
    [Fact]
    public void WorldCueInterrupt_SignsMeetAtTheEdge_ShareOneSign()
    {
        (string id, decimal x)[] people = [("survivor-01", -15_750), ("survivor-02", -13_250), ("survivor-03", -9750)];
        object[] events = [.. people.Select(selector: (person, index) => Event(id: index + 1,
                kind: "InterruptedDanger", at: 5000, subject: person.id))];
        object[] actors = [.. people.Select(selector: person => new { Id = person.id, X = person.x, Y = 0m })];
        ImmutableArray<Cue> cues = Build(state: new State(), copy: CampTabTests.English(), art: Packaged(),
                world: World(sites: [], actorX: null, events: events, actors: actors));
        cues.Select(selector: cue => (cue.Subject, cue.Shared, cue.Frame.X, cue.Frame.Y)).ShouldBe(expected:
        [
            ("survivor-01", false, 24, 348), ("survivor-02", true, 24, 348), ("survivor-03", false, 202, 348),
        ]);
    }

    /// <summary>
    /// E155 (R24): republished, later and restored worlds never replay a one-shot. A real session restored from a
    /// snapshot edit holds an InterruptedDanger and an OrderCompleted event; the cue starts once and the completion
    /// plays once, an event first seen 2 s late is handled silently, and another session clears both ledgers.
    /// </summary>
    [Fact]
    public void Phase07_E155_RepublishedEventsNeverReplayCues()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        FoundationSession session = Interrupted();
        var ledger = new CampAudioLedger(routes: Routes());
        var state = new State();
        JsonElement first = CampClockTests.World(session: session);
        Live(state: state, copy: copy, art: art, world: first).ShouldHaveSingleItem().Subject.ShouldBe(
                expected: Second);
        state.Shown.ShouldHaveSingleItem().ShouldEndWith(expected: ":InterruptedDanger:" + Second);
        ledger.Take(world: first, sessionId: "combat").Select(selector: play => play.CueKey).ShouldBe(
                expected: ["complete-wood"]);
        Live(state: state, copy: copy, art: art, world: first).ShouldHaveSingleItem();
        ledger.Take(world: first, sessionId: "combat").ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 500);
        JsonElement later = CampClockTests.World(session: session);
        Live(state: state, copy: copy, art: art, world: later).ShouldHaveSingleItem();
        ledger.Take(world: later, sessionId: "combat").ShouldBeEmpty();
        session.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        JsonElement restored = CampClockTests.World(session: session);
        _ = Live(state: state, copy: copy, art: art, world: restored);
        ledger.Take(world: restored, sessionId: "combat").ShouldBeEmpty();
        state.Shown.Count.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1500);
        var late = new State();
        Live(state: late, copy: copy, art: art, world: CampClockTests.World(session: session)).ShouldBeEmpty();
        late.Shown.ShouldBeEmpty();
        Live(state: late, copy: copy, art: art, world: first).ShouldBeEmpty();
        new CampAudioLedger(routes: Routes())
                .Take(world: CampClockTests.World(session: session), sessionId: "combat")
                .ShouldBeEmpty(customMessage: "exactly 2000 ms: the ledger shares the cue window (K-22, 1D2-IN-03)");
        session.Step(elapsedMilliseconds: 1);
        new CampAudioLedger(routes: Routes())
                .Take(world: CampClockTests.World(session: session), sessionId: "combat")
                .ShouldBeEmpty();
        Live(state: state, copy: copy, art: art, world: first, sessionId: "other").ShouldHaveSingleItem();
        state.Shown.Count.ShouldBe(expected: 1);
        ledger.Take(world: first, sessionId: "other").ShouldHaveSingleItem().CueKey.ShouldBe(expected: "complete-wood");
    }

    /// <summary>T-07-123: malformed public rows fail closed with CAMP_CUE_ROW; fractions stay within 0..1.</summary>
    [Fact]
    public void WorldCueRows_MalformedWire_FailsClosed()
    {
        FoundationCampCopy copy = CampTabTests.English();
        Art art = Packaged();
        object[] invalid =
        [
            Site(id: Wall, kind: "Gate"), Site(id: Wall, state: "Ruined"), Site(id: Wall, order: "Paint", done: 1,
                    total: 2, workers: 1, health: 250, maximum: 250), Site(id: Wall, waiting: "Bored"),
            Site(id: Wall, tier: 4), Site(id: Wall, health: -1, maximum: 250), Site(id: Wall, health: 0, maximum: 0),
            Site(id: Wall, order: "Construction", state: "Frame", done: -1, total: 20),
            Site(id: Wall, order: "Construction", state: "Frame", done: 0, total: 0),
        ];
        foreach (object row in invalid)
        {
            Reject(build: () => Cues(copy: copy, art: art, world: World(sites: [row], actorX: -25_000)));
        }

        Reject(build: () => Cues(copy: copy, art: art, world: World(sites: [Site(id: Wall), Site(id: Wall)],
                actorX: -25_000)));
        Reject(build: () => Cues(copy: copy, art: art, world: Raw(json: """
                {"Elapsed":1,"OriginX":0,"Ground":0,"Actors":[],"Sites":[{"Id":"left.wall.1","Kind":"Wall",
                "Side":"Left","X":-25000,"Tier":1,"State":"Completed","Health":1e999,"Maximum":250,"Order":null,
                "OrderTier":null,"WorkDone":null,"WorkTotal":null,"Workers":0,"Waiting":null}],"CampEvents":[]}
                """)));
        Reject(build: () => Cues(copy: copy, art: art, world: Raw(json: """
                {"Elapsed":1,"OriginX":0,"Ground":0,"Actors":[],"Sites":[],"CampEvents":[],
                "Wildlife":[{"Id":"a"},{"Id":"a"}]}
                """)));
        Reject(build: () => Cues(copy: copy, art: art, world: Raw(json: """
                {"Elapsed":1,"OriginX":0,"Ground":0,"Actors":[],"Sites":[],"CampEvents":[],
                "Guards":[{"Id":"g"},{"Id":"g"}]}
                """)));
        Reject(build: () => Cues(copy: copy, art: art, world: Pair(events: [Event(id: 1, kind: "InterruptedDanger",
                at: 5001, subject: Second)])));
        Reject(build: () => Cues(copy: copy, art: art, world: Raw(json: """
                {"Elapsed":10,"OriginX":0,"Ground":0,"Actors":[],"Sites":[],
                "CampEvents":[{"Id":1,"Kind":"InterruptedDanger","At":5,"Subject":7}]}
                """)));
        Cues(copy: copy, art: art, world: World(sites: [Repairing(health: 1400)], actorX: -25_000))
                .ShouldHaveSingleItem().Fraction.ShouldBe(expected: 1);
    }

    /// <summary>
    /// B-11: structures choose their produced part by state, tier and health fraction, with the scaffold during an
    /// Upgrade or Repair, ruins of the reported tier, the marker for a never-completed ruin and DT-10 anchors.
    /// </summary>
    [Fact]
    public void WorldArt_Structures_SelectTierStatePart()
    {
        Art art = Packaged();
        (double Fraction, string Suffix)[] damage =
        [
            (0.76, ""), (0.75, "-damage-light"), (0.41, "-damage-light"), (0.4, "-damage-heavy"),
            (0.01, "-damage-heavy"),
        ];
        foreach (string kind in new[] { "Wall", "Tower", "Barracks", "Sawmill", "Workshop" })
        {
            foreach ((double fraction, string suffix) in damage)
            {
                Key(art: art, site: Row(kind: kind, state: "Completed", tier: 1, health: 1000 * fraction))
                        .ShouldBe(expected: kind.ToLowerInvariant() + "-1" + suffix);
            }

            Key(art: art, site: Row(kind: kind, state: "Unbuilt", tier: 0)).ShouldBe(
                    expected: "site-" + kind.ToLowerInvariant());
            Key(art: art, site: Row(kind: kind, state: "Destroyed", tier: 0)).ShouldBe(
                    expected: "site-" + kind.ToLowerInvariant());
        }

        Key(art: art, site: Row(kind: "Wall", state: "Destroyed", tier: 2)).ShouldBe(expected: "wall-2-ruin");
        Key(art: art, site: Row(kind: "Barracks", state: "Destroyed", tier: 2)).ShouldBe(
                expected: "barracks-2-destroyed");
        Key(art: art, site: FrameRow(kind: "Sawmill", tier: 3, health: 250)).ShouldBe(expected: "sawmill-3-frame");
        Key(art: art, site: FrameRow(kind: "Sawmill", tier: 3, health: 249.9)).ShouldBe(
                expected: "sawmill-3-frame-damaged");
        Key(art: art, site: Row(kind: "Main", state: "Destroyed", tier: 3)).ShouldBe(expected: "tier-3-defeated");
        Key(art: art, site: Row(kind: "Main", state: "Frame", tier: 0, orderTier: 1, order: "Construction"))
                .ShouldBe(expected: "main-1-frame");
        Key(art: art, site: Row(kind: "Main", state: "Completed", tier: 2, health: 1000)).ShouldBe(
                expected: "tier-2-intact");
        foreach (string order in new[] { "Upgrade", "Repair" })
        {
            art.Structure(site: Row(kind: "Tower", state: "Completed", tier: 1, health: 900, order: order,
                    orderTier: 2)).ShouldNotBeNull().Scaffold.ShouldBeTrue();
        }

        art.Structure(site: Row(kind: "Tower", state: "Completed", tier: 1, health: 900)).ShouldNotBeNull()
                .Scaffold.ShouldBeFalse();
        CampArtPart tower = art.Structure(site: Row(kind: "Tower", state: "Completed", tier: 1, health: 1000))
                .ShouldNotBeNull();
        (tower.Pack, tower.AnchorX, tower.AnchorY).ShouldBe(expected: ("defenses", 22, 48));
        art.Structure(site: Row(kind: "Clearing", state: "Unbuilt", tier: 0)).ShouldBeNull();
    }

    /// <summary>Plants show their base and stock layer n while n is below ceil(layers × Stock / capacity).</summary>
    [Fact]
    public void WorldArt_Plants_LayersFollowStock()
    {
        Art art = Packaged();
        (string Id, long Stock, int Layers)[] cases =
        [
            ("left.berry.1", 8, 4), ("left.berry.1", 4, 2), ("left.berry.1", 1, 1), ("left.berry.1", 0, 0),
            ("left.fruit.1", 6, 2), ("left.fruit.1", 3, 1),
        ];
        foreach ((string id, long stock, int layers) in cases)
        {
            ImmutableArray<string> nodes = art.Plant(row: JsonSerializer.SerializeToElement(value: new
            {
                Id = id,
                Food = "IT-10",
                X = -10_000,
                Stock = stock,
            }));
            nodes.ShouldBe(expected: [id + ".base", .. Enumerable.Range(start: 0, count: layers).Select(
                    selector: index => id + ".stock." + index)]);
            nodes.ShouldAllBe(elementPredicate: node => art.MapNode(id: node) != null);
        }
    }

    /// <summary>
    /// Clearings follow their order: intact, marked-paid without workers, chopping with workers, cleared-stump once
    /// Completed; the falling rotation plays only for an ordered-to-Completed change seen by the same instance.
    /// </summary>
    [Fact]
    public void WorldArt_Clearings_FollowOrderState()
    {
        Art art = Packaged();
        CampCueSite intact = Row(kind: "Clearing", state: "Unbuilt", tier: 0, id: Clearing);
        CampCueSite marked = intact with { Order = "Clearing", WorkDone = 0, WorkTotal = 20 };
        CampCueSite chopping = marked with { Workers = 1 };
        CampCueSite cleared = intact with { State = "Completed" };
        (art.Clearing(site: intact).State, art.Clearing(site: marked).State, art.Clearing(site: chopping).State,
                art.Clearing(site: cleared).State).ShouldBe(expected: ("intact", "marked-paid", "chopping",
                        "cleared-stump"));
        (art.Clearing(site: marked).Mark, art.Clearing(site: cleared).Stump).ShouldBe(expected: (true, true));
        art.Clearing(site: intact).Trees.Length.ShouldBe(expected: 2);
        art.Clearing(site: intact).Trees.ShouldAllBe(elementPredicate: tree => art.MapNode(id: tree.Trunk) != null
                && art.MapNode(id: tree.Leaves) != null);
        art.Falling(site: chopping).ShouldBeFalse();
        art.Falling(site: cleared).ShouldBeTrue();
        art.Falling(site: cleared).ShouldBeFalse();
        Packaged().Falling(site: cleared).ShouldBeFalse();
        CampArtTree left = art.Clearing(site: intact).Trees[0];
        art.Fall(tree: left).Rotation.ShouldBeLessThan(expected: 0);
    }

    /// <summary>
    /// Wildlife rows draw the living sprite with its registration, the walk or run clip frame while moving, flipped
    /// by Facing; carcass piles draw the species endpoint; other piles none; an unknown species fails closed.
    /// </summary>
    [Fact]
    public void WorldArt_Wildlife_SpritesAndCarcasses()
    {
        Art art = Packaged();
        CampArtSprite rabbit = art.Animal(row: Animal(id: "a1", species: "rabbit", x: -45_000, facing: 1), elapsed: 0);
        (rabbit.Id, rabbit.OffsetX, rabbit.OffsetY, rabbit.Flip, rabbit.Clip).ShouldBe(
                expected: ("common.r.9243", -8d, -16d, false, (string?)null));
        CampArtSprite deer = art.Animal(row: Animal(id: "a2", species: "deer", x: -40_000, facing: -1), elapsed: 0);
        (deer.Id, deer.Flip, deer.OffsetY).ShouldBe(expected: ("common.r.9140", true, -20d));
        CampArtSprite running = art.Animal(row: Animal(id: "a1", species: "rabbit", x: -44_000, facing: 1),
                elapsed: 1000);
        (running.Id, running.Clip).ShouldBe(expected: ("common.r.12642", "bunny_walk"));
        art.Animal(row: Animal(id: "a2", species: "deer", x: -39_000, facing: -1), elapsed: 1000).Clip.ShouldBe(
                expected: "deer_run");
        art.Animal(row: Animal(id: "a1", species: "rabbit", x: -44_000, facing: 1), elapsed: 2000).Clip
                .ShouldBeNull();
        art.Carcass(lootId: "carcass.right.wildlife.1.d1.rabbit.1").ShouldNotBeNull().Id.ShouldBe(
                expected: "common.r.9577");
        art.Carcass(lootId: "carcass.left.wildlife.1.d3.deer.2").ShouldNotBeNull().Id.ShouldBe(
                expected: "common.r.10791");
        art.Carcass(lootId: "pile.corpse.7").ShouldBeNull();
        Reject(build: () => art.Carcass(lootId: "carcass.left.wildlife.1.d3.bear.2"));
        Reject(build: () => art.Animal(row: Animal(id: "a3", species: "bear", x: 0, facing: 1), elapsed: 0));
    }

    /// <summary>
    /// C-06: a tower slot posts at its art origin plus the DT-11 socket × 2, main attachments at main X ∓ 11 000;
    /// a new arrow first seen within 2 000 subunits of a post's release point (6 850 high) starts one release. The
    /// left tower's archer looks left, away from the camp.
    /// </summary>
    [Fact]
    public void WorldArt_Guards_PostsAndReleases()
    {
        Art art = Packaged();
        object tower = Site(id: Tower, kind: "Tower", x: -21_000, health: 300, maximum: 300);
        object main = Site(id: "main", kind: "Main", side: "Center", x: 0, tier: 3, health: 3200, maximum: 3200);
        ImmutableArray<CampCueSite> sites = State.Sites(world: World(sites: [tower, main], actorX: null));
        CampGuardPost post = art.Post(guard: Guard(id: Tower + ".guard-0", structure: Tower), sites: sites);
        (post.X, post.Height, post.Facing, post.IntervalMilliseconds).ShouldBe(
                expected: (-21_000m, (48 - 6) * 2, -1, 1400L));
        art.Post(guard: Guard(id: "main.guard-left", structure: "main"), sites: sites).X.ShouldBe(expected: -11_000);
        art.Post(guard: Guard(id: "main.guard-right", structure: "main"), sites: sites).X.ShouldBe(expected: 11_000);
        art.Released(post: post, arrows: [(1, -21_500m, 6_850m)]).ShouldBeTrue();
        art.Released(post: post, arrows: [(1, -21_400m, 6_850m)]).ShouldBeFalse();
        art.Released(post: post, arrows: [(2, -25_000m, 6_850m)]).ShouldBeFalse();
        art.Released(post: post, arrows: [(3, -19_000m, 4_850m)]).ShouldBeTrue();
        art.Released(post: post, arrows: [(4, -21_000m, 1_600m)]).ShouldBeFalse();
        Reject(build: () => art.Post(guard: Guard(id: "left.tower.9.guard-0", structure: "left.tower.9"),
                sites: sites));
    }

    /// <summary>
    /// A left tower is the right tower's mirror image: every archer stands at the same height at the mirrored
    /// distance from its tower and, without a target, looks the opposite way. The main building's left watch platform
    /// is mirrored too, its right one is not.
    /// </summary>
    [Fact]
    public void WorldArt_Guards_LeftTowerMirrorsTheRight()
    {
        Art art = Packaged();
        const string Right = "right.tower.1";
        foreach (int tier in new[] { 1, 2, 3 })
        {
            object left = Site(id: Tower, kind: "Tower", x: -21_000, tier: tier, health: 300, maximum: 300);
            object right = Site(id: Right, kind: "Tower", side: "Right", x: 21_000, tier: tier, health: 300,
                    maximum: 300);
            ImmutableArray<CampCueSite> sites = State.Sites(world: World(sites: [left, right], actorX: null));
            (decimal X, int Height, int Facing)[] authored = [.. Enumerable.Range(start: 0, count: tier).Select(
                    selector: slot => art.Post(guard: Guard(id: Right + ".guard-" + slot.ToString(
                            provider: CultureInfo.InvariantCulture), structure: Right), sites: sites))
                    .Select(selector: post => (post.X - 21_000, post.Height, post.Facing))];
            (decimal X, int Height, int Facing)[] mirrored = [.. Enumerable.Range(start: 0, count: tier).Select(
                    selector: slot => art.Post(guard: Guard(id: Tower + ".guard-" + slot.ToString(
                            provider: CultureInfo.InvariantCulture), structure: Tower), sites: sites))
                    .Select(selector: post => (post.X + 21_000, post.Height, post.Facing))];
            mirrored.Order().ShouldBe(expected: authored.Select(selector: post => (-post.X, post.Height,
                    -post.Facing)).Order(), customMessage: tier.ToString(provider: CultureInfo.InvariantCulture));
        }

        object main = Site(id: "main", kind: "Main", side: "Center", x: 0, tier: 3, health: 3200, maximum: 3200);
        ImmutableArray<CampCueSite> camp = State.Sites(world: World(sites: [main], actorX: null));
        art.Post(guard: Guard(id: "main.guard-left", structure: "main"), sites: camp).Platform.ShouldNotBeNull()
                .Mirrored.ShouldBeTrue();
        art.Post(guard: Guard(id: "main.guard-right", structure: "main"), sites: camp).Platform.ShouldNotBeNull()
                .Mirrored.ShouldBeFalse();
    }

    /// <summary>
    /// AN-11 to AN-13: Building and Repairing within 3 u, Clearing within the clearing extent and Gathering within the
    /// plant radius pose with Build, Repair, Chop and Gather; Hauling and Delivering carry; Foraging digs outside the
    /// border of the camp only; others and a leased survivor keep the delivered pose.
    /// </summary>
    [Fact]
    public void WorldArt_WorkActions_FollowActivityAndReach()
    {
        Art art = Packaged();
        (string Activity, string? Target, decimal X, string? Action)[] cases =
        [
            ("Building", Wall, -22_000, "Build"), ("Building", Wall, -21_999, null),
            ("Repairing", Wall, -28_000, "Repair"), ("Clearing", Clearing, -44_000, "Chop"),
            ("Clearing", Clearing, -43_999, null), ("Gathering", "left.berry.1", -13_000, "Gather"),
            ("Gathering", "left.berry.1", -13_001, null), ("Hauling", null, 0, "Carry"),
            ("Delivering", null, 0, "Carry"), ("Hunting", null, 0, null), ("Guarding", null, 0, null),
            ("Idle", null, 0, null),
        ];
        foreach ((string activity, string? target, decimal x, string? action) in cases)
        {
            var rows = new CampWorkRows(world: Workers(activity: activity, target: target, x: x, slot: null));
            State.WorkAction(rows: rows, survivorId: Second, art: art).ShouldBe(expected: action,
                    customMessage: activity + " " + x);
        }

        var leased = new CampWorkRows(world: Workers(activity: "Building", target: Wall, x: -25_000, slot: 2));
        State.WorkAction(rows: leased, survivorId: Second, art: art).ShouldBeNull();
        foreach ((decimal x, int? slot, string? action) in new (decimal, int?, string?)[]
        {
            (-30_001, null, "Forage"), (-30_000, null, null), (0, null, null), (30_000, null, null),
            (30_001, null, "Forage"), (30_001, 2, null),
        })
        {
            var rows = new CampWorkRows(world: Workers(activity: "Foraging", target: null, x: x, slot: slot));
            State.WorkAction(rows: rows, survivorId: Second, art: art).ShouldBe(expected: action,
                    customMessage: "Foraging " + x);
        }
    }

    /// <summary>
    /// The packaged documents parse; every key a rule can return resolves; a duplicate key, a rect outside the atlas
    /// or a missing state fails closed with CAMP_CUE_ART.
    /// </summary>
    [Fact]
    public void WorldArt_PackagedContent_ResolvesEveryKey()
    {
        Art art = Packaged();
        foreach (string kind in new[] { "Wall", "Tower", "Main", "Barracks", "Sawmill", "Workshop" })
        {
            foreach (string state in new[] { "Unbuilt", "Frame", "Completed", "Destroyed" })
            {
                for (int tier = 0; tier <= 3; tier++)
                {
                    if (art.Structure(site: Row(kind: kind, state: state, tier: tier, orderTier: Math.Max(val1: tier,
                            val2: 1), order: state is "Frame" ? "Construction" : null)) is { } part)
                    {
                        art.Region(pack: part.Pack, key: part.Key).ShouldNotBeNull(customMessage: part.Key);
                    }
                }
            }
        }

        foreach (string pack in new[]
        {
            "defenses", "main-buildings", "world", "work-special", "common", "camp-buildings",
        })
        {
            art.Atlas(pack: pack).ShouldNotBeNull().ShouldStartWith(expected: "res://assets/");
        }

        art.Region(pack: "main-buildings", key: "scaffold").ShouldNotBeNull();
        foreach (string action in Art.WorkActions)
        {
            art.WorkPose(action: action, seconds: 0.3).ShouldNotBeNull();
        }

        art.WorkPose(action: "Build", seconds: 0.3).ShouldBe(expected: ("strike", 0.7, "hammer"));
        Tampered(edit: root => Member(root: root, name: "parts", index: 3)["key"] = "wall-1");
        Tampered(edit: root => Member(root: root, name: "parts", index: 2)["atlasRect"].ShouldNotBeNull()[0] = 1020);
        Tampered(edit: root => Member(root: root, name: "tiers", index: 0)["states"].ShouldNotBeNull()["intact"]
                = "wall-9");
    }

    /// <summary>
    /// AC-41: OrderCompleted plays complete-wood for tiers 1 and 2, complete-metal for tier 3 and tree-fall for a
    /// clearing; an accepted clearing order adds tree-mark; 07-09's bindings are unchanged.
    /// </summary>
    [Fact]
    public void CueAudio_Completion_PlaysMaterialOnce()
    {
        object[] sites =
        [
            Site(id: "left.wall.1", tier: 1, health: 250, maximum: 250),
            Site(id: "left.wall.2", tier: 2, health: 900, maximum: 900),
            Site(id: "left.wall.3", tier: 3, health: 2200, maximum: 2200),
            Site(id: Clearing, kind: "Clearing", tier: 0, state: "Completed"),
            Site(id: "left.wall.4", tier: 1, state: "Destroyed"),
        ];
        (string Kind, string Subject, string[] Keys)[] cases =
        [
            ("OrderCompleted", "left.wall.1", ["complete-wood"]), ("OrderCompleted", "left.wall.2", ["complete-wood"]),
            ("OrderCompleted", "left.wall.3", ["complete-metal"]), ("OrderCompleted", Clearing, ["tree-fall"]),
            ("OrderCompleted", "left.wall.4", []), ("OrderCompleted", "left.wall.9", []),
            ("OrderAccepted", Clearing, ["order-begin", "tree-mark"]), ("OrderAccepted", "left.wall.1",
                    ["order-begin"]),
        ];
        foreach ((string kind, string subject, string[] keys) in cases)
        {
            var ledger = new CampAudioLedger(routes: Routes());
            JsonElement world = World(sites: sites, actorX: null, events: [Event(id: 3, kind: kind, at: 5000,
                    subject: subject)]);
            ledger.Take(world: world, sessionId: "run").Select(selector: play => play.CueKey).ShouldBe(
                    expected: keys, customMessage: kind + " " + subject);
            ledger.Take(world: world, sessionId: "run").ShouldBeEmpty();
        }

        CampAudio.EventCue(eventKind: "OrderCompleted").ShouldBeNull();
        CampAudio.EventCue(eventKind: "OrderAccepted").ShouldBe(expected: "order-begin");
        CampAudio.BoundKeys.ShouldBe(expected: ["day", "night", "payment", "sale-proceeds", "recruit", "job",
            "order-begin"]);
        CampAudio.TriggerKeys.ShouldAllBe(elementPredicate: key => CampAudio.CueOf(key: key).Key == key);
        (CampAudio.Material(tier: 1), CampAudio.Material(tier: 2), CampAudio.Material(tier: 3)).ShouldBe(
                expected: ("wood", "wood", "metal"));
    }

    /// <summary>
    /// Interpretation 3: work progress within 20 u plays once per observed increase of whole worker-seconds (repairs:
    /// whole 10-health steps); first observations, republishes, restores, falls, other order kinds and far sites
    /// play nothing.
    /// </summary>
    [Fact]
    public void CueAudio_WorkProgress_PlaysOnIncreaseOnly()
    {
        var progress = new CampAudioProgress(routes: Routes());
        Progress(progress: progress, site: Building(done: 3.9)).ShouldBeEmpty();
        CampAudioPlay play = Progress(progress: progress, site: Building(done: 4.0)).ShouldHaveSingleItem();
        (play.CueKey, play.Kind, play.EventId, play.SampleId).ShouldBe(
                expected: ("work-wood", "Work", 0L, "work.build-repair.wood-build-repair#4"));
        Progress(progress: progress, site: Building(done: 4.5)).ShouldBeEmpty();
        Progress(progress: progress, site: Building(done: 4.5)).ShouldBeEmpty();
        Progress(progress: progress, site: Building(done: 4.0)).ShouldBeEmpty();
        Progress(progress: progress, site: Building(done: 4.9)).ShouldBeEmpty();
        Progress(progress: progress, site: Building(done: 4.9, order: "Upgrade", orderTier: 3)).ShouldBeEmpty();
        Progress(progress: progress, site: Building(done: 5.0, order: "Upgrade", orderTier: 3))
                .ShouldHaveSingleItem().CueKey.ShouldBe(expected: "work-metal");
        object clearing = Site(id: Clearing, kind: "Clearing", x: -25_000, tier: 0, state: "Unbuilt",
                order: "Clearing", done: 1, total: 20, workers: 1);
        Progress(progress: progress, site: clearing).ShouldBeEmpty();
        Progress(progress: progress, site: Site(id: Clearing, kind: "Clearing", x: -25_000, tier: 0,
                state: "Unbuilt", order: "Clearing", done: 2, total: 20, workers: 1)).ShouldHaveSingleItem()
                .CueKey.ShouldBe(expected: "tree-chop");
        Progress(progress: progress, site: Repairing(health: 1110)).ShouldBeEmpty();
        Progress(progress: progress, site: Repairing(health: 1120)).ShouldHaveSingleItem().CueKey.ShouldBe(
                expected: "work-wood");
        Progress(progress: progress, site: Repairing(health: 1000)).ShouldBeEmpty();
        var far = new CampAudioProgress(routes: Routes());
        Progress(progress: far, site: Building(done: 3.9), actorX: 0).ShouldBeEmpty();
        Progress(progress: far, site: Building(done: 4.0), actorX: 0).ShouldBeEmpty();
        Progress(progress: far, site: Building(done: 5.0), actorX: -25_000, session: "other").ShouldBeEmpty();
    }

    /// <summary>
    /// AU-25 and AU-26 requests: rejected is kept; cancel supersedes confirm and hover, confirm supersedes hover;
    /// duplicates collapse; the queue stays within 16; any other key throws.
    /// </summary>
    [Fact]
    public void CueAudio_Requests_CollapseAndSupersede()
    {
        var requests = new CampAudioRequests();
        foreach (string key in new[] { "ui-hover", "ui-hover", "rejected", "ui-confirm", "ui-hover", "rejected" })
        {
            requests.Add(key: key);
        }

        requests.Take().ShouldBe(expected: ["rejected", "ui-confirm"]);
        requests.Take().ShouldBeEmpty();
        requests.Add(key: "ui-hover");
        requests.Add(key: "ui-confirm");
        requests.Add(key: "ui-cancel");
        requests.Add(key: "ui-confirm");
        requests.Take().ShouldBe(expected: ["ui-cancel"]);
        requests.Add(key: "ui-hover");
        requests.Take().ShouldBe(expected: ["ui-hover"]);
        for (int index = 0; index < 40; index++)
        {
            requests.Add(key: CampAudio.RequestKeys[index % 4]);
            requests.Count.ShouldBeLessThanOrEqualTo(expected: CampAudioRequests.Limit);
        }

        Should.Throw<ArgumentOutOfRangeException>(actual: () => requests.Add(key: "day"));
    }

    /// <summary>
    /// uniform-random-avoid-immediate-repeat: the drawn variant, or the next one when it repeats the previous;
    /// single-variant routes always give their only variant.
    /// </summary>
    [Fact]
    public void CueAudio_Variants_AvoidImmediateRepeat()
    {
        ImmutableDictionary<string, CampAudioRoute> routes = Routes();
        CampAudioRoute wood = routes[CampAudio.CueOf(key: "work-wood").RouteId];
        wood.Variants.Length.ShouldBe(expected: 2);
        CampAudio.Variant(route: wood, previous: null, draw: 0).ShouldBe(expected: wood.Variants[0]);
        CampAudio.Variant(route: wood, previous: wood.Variants[0], draw: 0).ShouldBe(expected: wood.Variants[1]);
        CampAudio.Variant(route: wood, previous: null, draw: 3).ShouldBe(expected: wood.Variants[1]);
        CampAudio.Variant(route: wood, previous: wood.Variants[1], draw: 3).ShouldBe(expected: wood.Variants[0]);
        CampAudio.Variant(route: wood, previous: null, draw: -1).ShouldBe(expected: wood.Variants[1]);
        foreach (string key in new[] { "tree-chop", "tree-fall", "ui-hover" })
        {
            routes[CampAudio.CueOf(key: key).RouteId].Variants.Length.ShouldBe(expected: 2);
        }

        CampAudioRoute confirm = routes[CampAudio.CueOf(key: "ui-confirm").RouteId];
        confirm.Variants.Length.ShouldBe(expected: 1);
        CampAudio.Variant(route: confirm, previous: confirm.Variants[0], draw: 5)
                .ShouldBe(expected: confirm.Variants[0]);
    }

    /// <summary>
    /// The presentation-only draw (R-73: no System.Random outside Core's ReplayRandom) is a pure function of the
    /// player seed and pick serial, nonnegative, and spreads a two-variant route's first picks evenly.
    /// </summary>
    [Fact]
    public void CueAudio_PresentationDraw_SpreadsWithoutRandom()
    {
        CampAudio.Draw(seed: 7, serial: 3).ShouldBe(expected: CampAudio.Draw(seed: 7, serial: 3));
        CampAudio.Draw(seed: 7, serial: 3).ShouldNotBe(expected: CampAudio.Draw(seed: 7, serial: 4));
        CampAudio.Draw(seed: 7, serial: 3).ShouldNotBe(expected: CampAudio.Draw(seed: 8, serial: 3));
        int[] odd = [0, 0];
        for (long serial = 0; serial < 2000; serial++)
        {
            int draw = CampAudio.Draw(seed: int.MaxValue, serial: serial);
            draw.ShouldBeGreaterThanOrEqualTo(expected: 0);
            odd[draw % 2]++;
        }

        odd.ShouldAllBe(elementPredicate: count => count > 900);
    }

    /// <summary>
    /// D-32 drawn extent, executed (repair1R-IN-01): a Label's text band sits at its vertical alignment with margins,
    /// lines and line spacing, capped at the rect; Fill and no visible line keep the rect.
    /// </summary>
    [Fact]
    public void DrawnExtent_TextBand_FollowsAlignmentAndCap()
    {
        Band(alignment: Align.Top, lines: 1).ShouldBe(expected: (600f, 22f));
        Band(alignment: Align.Center, lines: 1).ShouldBe(expected: (706.5f, 22f));
        Band(alignment: Align.Bottom, lines: 1).ShouldBe(expected: (813f, 22f));
        Band(alignment: Align.Fill, lines: 1).ShouldBe(expected: (600f, 235f));
        Band(alignment: Align.Center, lines: 0).ShouldBe(expected: (600f, 235f));
        FoundationPresentation.TextBand(top: 600, height: 235, alignment: Align.Center, lines: 3, lineHeight: 22,
                lineSpacing: 4, marginTop: 2, marginBottom: 3).ShouldBe(expected: (678f, 79f));
        FoundationPresentation.TextBand(top: 600, height: 235, alignment: Align.Bottom, lines: 3, lineHeight: 22,
                lineSpacing: 4, marginTop: 2, marginBottom: 3).ShouldBe(expected: (756f, 79f));
        Band(alignment: Align.Center, lines: 20).ShouldBe(expected: (600f, 235f));
        Band(alignment: Align.Bottom, lines: 20).ShouldBe(expected: (600f, 235f));
    }

    /// <summary>
    /// D-32 clipping, executed (repair1R-IN-01): every clipping ancestor cuts the extent in turn, and an extent that
    /// leaves no area (disjoint or only touching) is null even if a later clip would cover it.
    /// </summary>
    [Fact]
    public void DrawnExtent_Clipped_IntersectsEveryAncestor()
    {
        (float, float, float, float) extent = (10, 600, 98, 835);
        FoundationPresentation.Clipped(extent: extent, clips: []).ShouldBe(expected: extent);
        FoundationPresentation.Clipped(extent: extent, clips: [(0, 100, 1280, 650)])
                .ShouldBe(expected: (10f, 600f, 98f, 650f));
        FoundationPresentation.Clipped(extent: extent, clips: [(0, 100, 1280, 650), (40, 620, 1280, 720)])
                .ShouldBe(expected: (40f, 620f, 98f, 650f));
        FoundationPresentation.Clipped(extent: extent, clips: [(0, 100, 1280, 598)]).ShouldBeNull();
        FoundationPresentation.Clipped(extent: extent, clips: [(0, 100, 1280, 600)]).ShouldBeNull();
        FoundationPresentation.Clipped(extent: extent, clips: [(98, 0, 1280, 720)]).ShouldBeNull();
        FoundationPresentation.Clipped(extent: extent, clips: [(0, 100, 1280, 598), (0, 0, 1280, 720)]).ShouldBeNull();
        (float Top, float Height) band = Band(alignment: Align.Center, lines: 1);
        FoundationPresentation.Clipped(extent: (10, band.Top, 98, band.Top + band.Height), clips: [(0, 100, 1280, 720)])
                .ShouldBe(expected: (10f, 706.5f, 98f, 720f), customMessage: "a band partly inside the clip");
        FoundationPresentation.Clipped(extent: (10, band.Top, 98, band.Top + band.Height), clips: [(0, 100, 1280, 696)])
                .ShouldBeNull(customMessage: "a band wholly below the clip draws nothing");
    }

    /// <summary>Parses the packaged camp art documents that FoundationAppearanceAssets.CampArt reads.</summary>
    internal static Art Packaged()
    {
        Art art = CampArtReader.Parse(defenses: Content(path: "packs/defenses.json"),
                mainBuildings: Content(path: "packs/main-buildings.json"), world: Content(path: "packs/world.json"),
                map: Content(path: "world/map.json"), corpses: Content(path: "packs/corpses-wildlife.json"),
                common: Content(path: "packs/common.json"), portals: Content(path: "packs/effects-portals.json"),
                assemblies: Content(path: "world/portal-assemblies.json"),
                work: Content(path: "animation/work-special.json"), structures: Content(path: "config/structures.json"),
                towers: Content(path: "config/towers.json"), inventory: Content(path: "config/inventory.json"));
        art.Buildings = CampBuildingReader.Parse(pack: Content(path: "packs/camp-buildings.json"),
                buildings: Content(path: "config/buildings.json"), model: art.Model);
        return art;
    }

    private const string Owner = "survivor-01";
    private const string Tower = "left.tower.1";
    private const string Wall = "left.wall.1";
    private const string Second = "survivor-02";
    private const string Clearing = "left.clearing.1";
    private const double Zoom = 2.5;

    /// <summary>The text band of an 88 × 235 slot label at y 600 with 22 px lines and no margins or spacing.</summary>
    private static (float Top, float Height) Band(Align alignment, int lines)
    {
        return FoundationPresentation.TextBand(top: 600, height: 235, alignment: alignment, lines: lines,
                lineHeight: 22, lineSpacing: 0, marginTop: 0, marginBottom: 0);
    }

    /// <summary>Reads every part key of a packaged art pack with its atlas height.</summary>
    private static ImmutableDictionary<string, int> Heights(string path)
    {
        using var pack = JsonDocument.Parse(utf8Json: Content(path: path));
        ImmutableDictionary<string, int>.Builder heights = ImmutableDictionary.CreateBuilder<string, int>(
                keyComparer: StringComparer.Ordinal);
        foreach (JsonElement part in pack.RootElement.GetProperty(propertyName: "parts").EnumerateArray())
        {
            heights.Add(key: part.GetProperty(propertyName: "key").GetString().ShouldNotBeNull(),
                    value: part.GetProperty(propertyName: "atlasRect")[3].GetInt32());
        }

        return heights.ToImmutable();
    }

    private static byte[] Content(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/content",
                path3: path));
    }

    /// <summary>Starts a solo coordinator on the authored camp with its camp scope requested.</summary>
    private static FoundationCoordinator Ordinary()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return solo;
    }

    /// <summary>Walks the survivor in 100 ms steps until its tower distance meets the condition, then stops.</summary>
    private static FoundationRunReadback Walk(FoundationCoordinator coordinator, int direction,
            Func<decimal, bool> until)
    {
        for (int step = 0; step < 300; step++)
        {
            coordinator.SubmitRunMotion(direction: direction, sprint: false, jump: false).ShouldBeTrue();
            coordinator.Update(elapsedMilliseconds: 100);
            FoundationRunReadback readback = coordinator.ReadRunRender().ShouldNotBeNull();
            if (until(arg: Math.Abs(value: ActorX(readback: readback) - Row(readback: readback).X)))
            {
                coordinator.SubmitRunMotion(direction: 0, sprint: false, jump: false).ShouldBeTrue();
                coordinator.Update(elapsedMilliseconds: 0);
                return coordinator.ReadRunRender().ShouldNotBeNull();
            }
        }

        throw new ShouldAssertException(message: "The survivor never met the distance condition.");
    }

    /// <summary>Steps the session in 100 ms steps until a worker contributes to the tower (07-22 dispatch).</summary>
    private static FoundationRunReadback Staffed(FoundationCoordinator coordinator)
    {
        for (int step = 0; step < 900; step++)
        {
            coordinator.Update(elapsedMilliseconds: 100);
            FoundationRunReadback readback = coordinator.ReadRunRender().ShouldNotBeNull();
            if (Row(readback: readback).Workers >= 1)
            {
                return readback;
            }
        }

        throw new ShouldAssertException(message: "No worker reached the tower.");
    }

    private static ImmutableArray<Cue> Build(State state, FoundationCampCopy copy, FoundationRunReadback readback,
            Art art)
    {
        return state.Build(copy: copy, world: readback.World, local: Owner, worldOffsetX: Offset(readback: readback),
                viewportWidth: 1280, sessionId: readback.Roster.SessionId, art: art, names: []);
    }

    private static ImmutableArray<Cue> Cues(FoundationCampCopy copy, Art art, JsonElement? world,
            string? local = Owner, params Rect[] names)
    {
        return new State().Build(copy: copy, world: world, local: local, worldOffsetX: 640, viewportWidth: 1280,
                sessionId: "seeded", art: art, names: [.. names]);
    }

    private static CampCueSite Row(FoundationRunReadback readback)
    {
        return State.Sites(world: readback.World.ShouldNotBeNull()).Single(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: Tower));
    }

    private static CampCueSite FrameRow(string kind, int tier, double health)
    {
        return new CampCueSite(id: "left." + kind.ToLowerInvariant() + ".1", kind: kind, side: "Left",
                x: -25_000, tier: 0, state: "Frame", health: health, maximum: 1000, order: "Construction",
                orderTier: tier, workDone: 0, workTotal: 20, workers: 0, waiting: "Worker");
    }

    private static decimal ActorX(FoundationRunReadback readback)
    {
        return readback.World.ShouldNotBeNull().GetProperty(propertyName: "Actors").EnumerateArray()
                .Single(predicate: actor => StringComparer.Ordinal.Equals(x: actor.GetProperty(propertyName: "Id")
                        .GetString(), y: Owner)).GetProperty(propertyName: "X").GetDecimal();
    }

    /// <summary>
    /// Gets the world node's screen offset: 640 minus the camera centred on the local survivor, at the 2.5 world zoom.
    /// </summary>
    private static double Offset(FoundationRunReadback readback)
    {
        decimal origin = readback.World.ShouldNotBeNull().GetProperty(propertyName: "OriginX").GetDecimal();
        return 640 - ((double)(ActorX(readback: readback) - origin) * 16 / 1000 * Zoom);
    }

    private static double Anchor(FoundationRunReadback readback, long x)
    {
        decimal origin = readback.World.ShouldNotBeNull().GetProperty(propertyName: "OriginX").GetDecimal();
        return Offset(readback: readback) + ((double)(x - origin) * 16 / 1000 * Zoom);
    }

    private static void Inside(Cue cue)
    {
        (cue.Frame.X >= 24 && cue.Frame.Y >= 136 && cue.Frame.X + cue.Frame.Width <= 1256
                && cue.Frame.Y + cue.Frame.Height <= 640).ShouldBeTrue(customMessage: cue.Key);
    }

    /// <summary>Builds one public Sites row with 07-05's exact field names.</summary>
    private static object Site(string id, string kind = "Wall", string side = "Left", long x = -25_000, int tier = 1,
            string state = "Completed", double? health = null, double? maximum = null, string? order = null,
            int? orderTier = null, double? done = null, double? total = null, int workers = 0, string? waiting = null)
    {
        return new
        {
            Id = id,
            Kind = kind,
            Side = side,
            X = x,
            Tier = tier,
            State = state,
            Health = health,
            Maximum = maximum,
            Order = order,
            OrderTier = orderTier,
            WorkDone = done,
            WorkTotal = total,
            Workers = workers,
            Waiting = waiting,
        };
    }

    /// <summary>Builds a seeded public world with 07-05's field names and an optional local actor row.</summary>
    private static JsonElement World(object[] sites, decimal? actorX, long elapsed = 5000, object[]? events = null,
            object[]? actors = null)
    {
        object[] rows = actors ?? (actorX is { } x ? [new { Id = Owner, X = x, Y = 0m }] : []);
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
            OriginX = 0L,
            Ground = 0L,
            Actors = rows,
            Sites = sites,
            CampEvents = events ?? [],
        });
    }

    private static void Reject(Action build)
    {
        Should.Throw<InvalidDataException>(actual: build).Message.ShouldStartWith(expected: "CAMP_CUE_ROW ");
    }

    /// <summary>Parses a tampered defenses.json and requires CAMP_CUE_ART.</summary>
    private static void Tampered(Action<JsonNode> edit)
    {
        JsonNode root = JsonNode.Parse(utf8Json: Content(path: "packs/defenses.json")).ShouldNotBeNull();
        edit(obj: root);
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(s: root.ToJsonString());
        Should.Throw<InvalidDataException>(actual: () => CampArtReader.Parse(defenses: bytes)).Message.ShouldStartWith(
                expected: "CAMP_CUE_ART ");
    }

    private static JsonNode Member(JsonNode root, string name, int index)
    {
        return root[name].ShouldNotBeNull()[index].ShouldNotBeNull();
    }

    private static ImmutableDictionary<string, CampAudioRoute> Routes()
    {
        return CampAudio.ParseCatalog(catalog: Content(path: "audio/events.json")).Routes;
    }

    /// <summary>Builds a seeded world over a reused cue state with the local survivor and a centred camera.</summary>
    private static ImmutableArray<Cue> Build(State state, FoundationCampCopy copy, Art art, JsonElement world)
    {
        return state.Build(copy: copy, world: world, local: Owner, worldOffsetX: 640, viewportWidth: 1280,
                sessionId: "seeded", art: art, names: []);
    }

    /// <summary>Builds a spectator's interruption cues with the camera centred on survivor-02.</summary>
    private static ImmutableArray<Cue> Live(State state, FoundationCampCopy copy, Art art, JsonElement world,
            string sessionId = "combat")
    {
        decimal origin = world.GetProperty(propertyName: "OriginX").GetDecimal();
        decimal x = world.GetProperty(propertyName: "Actors").EnumerateArray().Single(predicate: actor =>
                StringComparer.Ordinal.Equals(x: actor.GetProperty(propertyName: "Id").GetString(), y: Second))
                .GetProperty(propertyName: "X").GetDecimal();
        return [.. state.Build(copy: copy, world: world, local: null, worldOffsetX: 640 - ((double)(x - origin) * 16
                / 1000 * Zoom), viewportWidth: 1280, sessionId: sessionId, art: art, names: []).Where(predicate: cue =>
                        cue.Kind is CueKind.Danger or CueKind.Nightfall)];
    }

    /// <summary>
    /// A real session restored from a snapshot edit (07-05 seeded camp) holding an InterruptedDanger event for
    /// survivor-02 and an OrderCompleted event for the completed tier-1 right.tower.1, both at the current Elapsed.
    /// </summary>
    private static FoundationSession Interrupted()
    {
        (FoundationSession probe, byte[] _) = CampSeamTests.Seeded(seed: CampSeamTests.SeedSites);
        long at = CampClockTests.World(session: probe).GetProperty(propertyName: "Elapsed").GetInt64();
        (FoundationSession session, byte[] _) = CampSeamTests.Seeded(seed: root =>
        {
            CampSeamTests.SeedSites(root: root);
            JsonObject camp = CampSeamTests.Camp(root: root);
            camp["Events"] = JsonNode.Parse(json: FormattableString.Invariant(formattable: $$"""
                    [{"Sequence":1,"Kind":9,"At":{{at}},"Subject":"survivor-02"},
                    {"Sequence":2,"Kind":7,"At":{{at}},"Subject":"right.tower.1"}]
                    """));
            camp["NextEventSequence"] = 3;
        });
        return session;
    }

    private static ImmutableArray<CampAudioPlay> Progress(
            CampAudioProgress progress,
            object site,
            decimal actorX = -25_000,
            string session = "run")
    {
        return progress.Take(world: World(sites: [site], actorX: actorX), sessionId: session, local: Owner,
                variant: Sample);
    }

    private static string Sample(string route, int units)
    {
        return route + "#" + units.ToString(provider: System.Globalization.CultureInfo.InvariantCulture);
    }

    private static JsonElement Raw(string json)
    {
        using var document = JsonDocument.Parse(json: json);
        return document.RootElement.Clone();
    }

    private static string Key(Art art, CampCueSite site)
    {
        return art.Structure(site: site).ShouldNotBeNull().Key;
    }

    private static CampCueSite Row(string kind, string state, int tier, double? health = null, string? order = null,
            int? orderTier = null, string id = Wall)
    {
        return new CampCueSite(id: id, kind: kind, side: "Left", x: -25_000, tier: tier, state: state,
                health: health, maximum: health is null ? null : 1000, order: order, orderTier: orderTier,
                workDone: order is null or "Repair" ? null : 0, workTotal: order is null or "Repair" ? null : 20,
                workers: 0, waiting: null);
    }

    private static object Repairing(double health)
    {
        return Site(id: Wall, tier: 2, health: health, maximum: 1400, order: "Repair", workers: 1);
    }

    private static object Staffed(string id, long x, string kind = "Wall")
    {
        return Site(id: id, kind: kind, x: x, tier: 0, state: "Frame", health: 62.5, maximum: 250,
                order: "Construction", orderTier: 1, done: 1, total: 20, workers: 1);
    }

    private static object Building(double done, string order = "Construction", int orderTier = 1)
    {
        bool build = order is "Construction";
        return Site(id: Wall, tier: build ? 0 : 2, state: build ? "Frame" : "Completed", health: 900, maximum: 900,
                order: order, orderTier: orderTier, done: done, total: 30, workers: 1);
    }

    private static object Event(long id, string kind, long at, string subject)
    {
        return new { Id = id, Kind = kind, At = at, Subject = subject };
    }

    /// <summary>A world with survivor-01 at X 0 and survivor-02 (when placed) at the given X, both grounded.</summary>
    private static JsonElement Pair(object[] events, long elapsed = 5000, decimal? secondX = 1000)
    {
        object[] actors = secondX is { } x ? [new { Id = Owner, X = 0m, Y = 0m }, new { Id = Second, X = x, Y = 0m }]
                : [new { Id = Owner, X = 0m, Y = 0m }];
        return World(sites: [], actorX: null, elapsed: elapsed, events: events, actors: actors);
    }

    private static JsonElement Animal(string id, string species, long x, int facing)
    {
        return JsonSerializer.SerializeToElement(value: new { Id = id, Species = species, X = x, Facing = facing });
    }

    private static JsonElement Guard(string id, string structure)
    {
        string? target = null;
        return JsonSerializer.SerializeToElement(value: new { Id = id, StructureId = structure, TargetId = target });
    }

    /// <summary>A world where survivor-02 has one People activity and stands at the given X.</summary>
    private static JsonElement Workers(string activity, string? target, decimal x, int? slot)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = 5000L,
            OriginX = 0L,
            Ground = 0L,
            CampLeft = -30_000,
            CampRight = 30_000,
            Actors = new[] { new { Id = Second, X = x, Y = 0m } },
            Sites = new[]
            {
                Staffed(id: Wall, x: -25_000),
                Site(id: Clearing, kind: "Clearing", x: -50_000, tier: 0, state: "Unbuilt"),
            },
            Plants = new[] { new { Id = "left.berry.1", Food = "IT-10", X = -10_000L, Stock = 4 } },
            People = new[]
            {
                new
                {
                    Id = Second, Ordinal = 2, Role = "worker", Activity = activity, TargetId = target,
                    Reason = (string?)null, AtMainBuilding = false, ControllerSlot = slot,
                },
            },
        });
    }
}
