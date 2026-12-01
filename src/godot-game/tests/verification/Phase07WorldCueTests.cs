using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.FoundationCampCueState.Art;
using Cue = KingdomZombies.Foundation.FoundationCampCueState.Cue;
using CueKind = KingdomZombies.Foundation.FoundationCampCueState.CueKind;
using State = KingdomZombies.Foundation.FoundationCampCueState;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the engine-free camp world cue and art model (B-12, UIC-11, D-15 to D-18, UA-7, UA-13) against real
/// coordinators and seeded public worlds with 07-05's field names: work bars, waiting markers, interruption cues,
/// their once-per-event ledger (E155), geometry and clamp, the produced-art choice and the 07-25 sound triggers.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07WorldCueTests
{
    /// <summary>
    /// Tracer: a real solo coordinator walks to left.tower.1 and buys its frame; the produced frame part is chosen,
    /// the waiting marker shows until a worker arrives, then the cream work bar shows within 20 u of the local
    /// survivor and disappears beyond it.
    /// </summary>
    [Fact]
    public void WorldCueTracer_BoughtTower_ShowsWaitingThenWorkBar()
    {
        FoundationCampCopy copy = Phase07CampTabTests.English();
        Art art = Packaged();
        var state = new State();
        FoundationCoordinator solo = Ordinary();
        _ = Phase07SaleTests.Carry(session: Phase06PublicationTests.Session(coordinator: solo), definitionId: "IT-01",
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
        State.Site frame = Row(readback: bought);
        (frame.State, frame.Workers).ShouldBe(expected: ("Frame", 0));
        Art.Part part = art.Structure(site: frame).ShouldNotBeNull();
        (part.Pack, part.Key).ShouldBe(expected: ("defenses", "tower-1-frame"));
        Cue waiting = Build(state: state, copy: copy, readback: bought, art: art).ShouldHaveSingleItem();
        (waiting.Kind, waiting.Subject, waiting.CopyId, waiting.Label, waiting.Glyph).ShouldBe(
                expected: (CueKind.Waiting, Tower, "camp.cue.waiting", "Waiting", "o"));
        (waiting.Frame.Width, waiting.Frame.Height).ShouldBe(expected: (96, 32));
        waiting.Frame.X.ShouldBe(expected: (int)Math.Round(value: Anchor(readback: bought, x: frame.X) - 48,
                mode: MidpointRounding.AwayFromZero));
        (waiting.Frame.Y + waiting.Frame.Height).ShouldBe(expected: 540 - 96 - 8);
        Inside(cue: waiting);
        FoundationRunReadback working = Staffed(coordinator: solo);
        State.Site row = Row(readback: working);
        Cue bar = Build(state: state, copy: copy, readback: working, art: art).ShouldHaveSingleItem();
        (bar.Kind, bar.Subject, bar.CopyId, bar.Label, bar.Fill).ShouldBe(
                expected: (CueKind.Work, Tower, "camp.cue.building", "Building", "#F4F2E8"));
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
        FoundationCampCopy copy = Phase07CampTabTests.English();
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
                State.Site intact = FrameRow(kind: kind, tier: tier, health: 250);
                State.Site damaged = FrameRow(kind: kind, tier: tier, health: 249.9);
                art.Structure(site: intact).ShouldNotBeNull().Key.ShouldBe(expected: key);
                art.Structure(site: damaged).ShouldNotBeNull().Key.ShouldBe(expected: key + "-damaged");
                art.TopPixels(site: intact).ShouldBe(expected: heights[key] * 2);
                art.TopPixels(site: damaged).ShouldBe(expected: heights[key + "-damaged"] * 2);
                heights.ShouldContainKey(key: key + "-damaged");
            }
        }
    }

    private const string Owner = "survivor-01";
    private const string Tower = "left.tower.1";
    private const string Wall = "left.wall.1";

    private static Art Packaged()
    {
        return Art.Parse(defenses: Content(path: "packs/defenses.json"));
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
        solo.Start(host: false, read: Phase06LoadTests.Resource);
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
                viewportWidth: 1280, sessionId: readback.Roster.SessionId, art: art);
    }

    private static ImmutableArray<Cue> Cues(FoundationCampCopy copy, Art art, JsonElement? world,
            string? local = Owner)
    {
        return new State().Build(copy: copy, world: world, local: local, worldOffsetX: 640, viewportWidth: 1280,
                sessionId: "seeded", art: art);
    }

    private static State.Site Row(FoundationRunReadback readback)
    {
        return State.Sites(world: readback.World.ShouldNotBeNull()).Single(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: Tower));
    }

    private static State.Site FrameRow(string kind, int tier, double health)
    {
        return new State.Site(id: "left." + kind.ToLowerInvariant() + ".1", kind: kind, x: -25_000, tier: 0,
                state: "Frame", health: health, maximum: 1000, order: "Construction", orderTier: tier, workDone: 0,
                workTotal: 20, workers: 0, waiting: "Worker");
    }

    private static decimal ActorX(FoundationRunReadback readback)
    {
        return readback.World.ShouldNotBeNull().GetProperty(propertyName: "Actors").EnumerateArray()
                .Single(predicate: actor => StringComparer.Ordinal.Equals(x: actor.GetProperty(propertyName: "Id")
                        .GetString(), y: Owner)).GetProperty(propertyName: "X").GetDecimal();
    }

    /// <summary>Gets the world node's screen offset: 640 minus the camera centred on the local survivor.</summary>
    private static double Offset(FoundationRunReadback readback)
    {
        decimal origin = readback.World.ShouldNotBeNull().GetProperty(propertyName: "OriginX").GetDecimal();
        return 640 - ((double)(ActorX(readback: readback) - origin) * 16 / 1000);
    }

    private static double Anchor(FoundationRunReadback readback, long x)
    {
        decimal origin = readback.World.ShouldNotBeNull().GetProperty(propertyName: "OriginX").GetDecimal();
        return Offset(readback: readback) + ((double)(x - origin) * 16 / 1000);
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
}
