using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which effect pictures show for a drawn state and a time: the spit in flight, its splash, and the burst and
/// the stain of a bloater.
/// </summary>
[Trait("Tier", "1")]
public sealed class EffectLedgerTests
{
    /// <summary>
    /// Animals, carcass piles and stumps stand in front of a stain, and so do the plants and the living portals of the
    /// map. The stumps stay behind the plants, animals and carcasses stand in front of them. The trees of the clearings
    /// are the background and lie behind a stain.
    /// </summary>
    [Fact]
    public void Stain_AmongTheThingsOnTheGround_LiesBehindThem()
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        int plants = Math.Min(val1: Z(art: art, id: "left.berry.1.base"), val2: Z(art: art, id: "right.berry.1.base"));
        int portals = Math.Min(val1: Z(art: art, id: "left.portal.1.0"), val2: Z(art: art, id: "right.portal.1.0"));
        CampWorldLayer.Stumps.ShouldBeGreaterThan(expected: EffectLedger.StainLayer);
        CampWorldLayer.Stumps.ShouldBeLessThan(expected: plants);
        CampWorldLayer.Ground.ShouldBeGreaterThan(expected: EffectLedger.StainLayer);
        Math.Min(val1: plants, val2: portals).ShouldBeGreaterThan(expected: EffectLedger.StainLayer);
        foreach (string tree in new[] { "left.clearing.1.trunk.0", "right.clearing.3.leaves.0" })
        {
            Z(art: art, id: tree).ShouldBeLessThan(expected: EffectLedger.StainLayer, customMessage: tree);
        }
    }

    /// <summary>
    /// A row of the public world becomes one picture at the place of the spit, whose number is not the one of the
    /// arrow beside it. The arrow gives none.
    /// </summary>
    [Fact]
    public void EffectTracer_SpitRow_ShowsOnePictureAtItsPlace()
    {
        using var world = JsonDocument.Parse(json: """
                {"Elapsed":2000,"OriginX":8000,"Ground":0,"Actors":[],"Hostiles":[],"Corpses":[],"Bodies":[],
                "Arrows":[{"Id":3,"X":9000,"Y":1400,"VelocityX":25,"VelocityY":1}],
                "Spits":[{"Id":7,"X":19201.436,"Y":1552.086,"VelocityX":-7.986,"VelocityY":-0.479}],"Impacts":[]}
                """);
        var frame = new CampaignViewFrame
        {
            Equipment = FoundationEquipmentProjection.Read(revision: 1, world: world.RootElement),
            Elapsed = 2000,
        };
        EffectSource source = EffectLedger.Read(frame: frame).ShouldHaveSingleItem();
        (source.Kind, source.Id, source.X, source.Y).ShouldBe(expected: (EffectKind.Spit, "7", 19201.436, 1552.086));
        EffectPicture picture = Show(frame: frame).ShouldHaveSingleItem();
        (picture.Kind, picture.Id, picture.X, picture.Y, picture.Alpha).ShouldBe(expected: (EffectKind.Spit, "7",
                19201.436, 1552.086, 1));
        EffectLedger.Read(frame: new CampaignViewFrame { Elapsed = 2000 }).ShouldBeEmpty(
                customMessage: "nothing is drawn before the first state");
    }

    /// <summary>The angles count clockwise on the screen, so a rising spit has a negative one.</summary>
    [Fact]
    public void Spit_Flight_TurnsAlongItsVelocity()
    {
        (double X, double Y, double Angle)[] flights = [(1000, 0, 0), (0, 1000, -Math.PI / 2), (0, -1000, Math.PI / 2)];
        foreach ((double x, double y, double angle) in flights)
        {
            Show(frame: Frame(elapsed: 0, arrows: [Spit(id: 1, velocity: (x, y))])).ShouldHaveSingleItem().Rotation
                    .ShouldBe(expected: angle, tolerance: 1e-9);
        }

        double back = Show(frame: Frame(elapsed: 0, arrows: [Spit(id: 1, velocity: (-1000, 0))]))
                .ShouldHaveSingleItem().Rotation;
        Math.Abs(value: back).ShouldBe(expected: Math.PI, tolerance: 1e-9);
    }

    /// <summary>The eight pictures of the spit follow the game time and start again after one second.</summary>
    [Fact]
    public void Spit_Frames_FollowTheGameTime()
    {
        new[] { 0L, 124, 125, 999, 1000 }.Select(selector: elapsed => Show(frame: Frame(elapsed: elapsed,
                arrows: [Spit(id: 1)])).ShouldHaveSingleItem().Frame).ShouldBe(expected: [0, 0, 1, 7, 0]);
    }

    /// <summary>A spit shows no longer than its row.</summary>
    [Fact]
    public void Spit_RowGone_ShowsNothing()
    {
        Show(frame: Frame(elapsed: 100, arrows: [Spit(id: 1), Spit(id: 2)])).Select(selector: picture => picture.Id)
                .ShouldBe(expected: ["1", "2"]);
        Show(frame: Frame(elapsed: 116, arrows: [Spit(id: 2)])).ShouldHaveSingleItem().Id.ShouldBe(expected: "2");
        Show(frame: Frame(elapsed: 132)).ShouldBeEmpty();
    }

    /// <summary>
    /// A guest gets a state every 50 ms and draws every 16 ms. The spit ends between two states. It flies on to its
    /// contact point, and only then its splash starts there: no picture is missing, and never do both show.
    /// </summary>
    [Fact]
    public void Spit_OnAGuest_ReachesItsSplash()
    {
        const long Start = 500;
        const double End = 1230.4;
        const double Contact = 20_000 + ((End - Start) * 8);
        var timeline = new AppearanceTimeline();
        var shown = new List<EffectPicture>();
        for (int now = 0; now < 2500; now += 16)
        {
            long elapsed = Math.Max(val1: 0, val2: now - 6) / 50 * 50;
            EquipmentProjectionFrame newest = State(elapsed: elapsed,
                    arrows: elapsed is >= Start and < (long)End ? [Spit(id: 5, x: 20_000 + ((elapsed - Start) * 8))]
                            : [], impacts: elapsed > End ? [Impact(id: 5, time: End, x: Contact)] : []);
            EffectPicture[] pictures = [.. Show(frame: View(drawn: timeline.Next(newest: newest, now: now,
                    direct: false)))];
            if (shown.Count == 0 && pictures.Length == 0)
            {
                continue;
            }

            if (pictures.Length == 0)
            {
                break;
            }

            shown.Add(item: pictures.ShouldHaveSingleItem());
        }

        EffectPicture[] spits = [.. shown.TakeWhile(predicate: picture => picture.Kind is EffectKind.Spit)];
        EffectPicture[] splashes = [.. shown.Skip(count: spits.Length)];
        spits.Length.ShouldBeGreaterThan(expected: 40);
        spits.Select(selector: picture => picture.X).ShouldBeInOrder();
        spits[^1].X.ShouldBe(expected: Contact, tolerance: 0.001);
        splashes.Length.ShouldBeGreaterThan(expected: 10);
        splashes.ShouldAllBe(elementPredicate: picture => picture.Kind == EffectKind.Splash && picture.X == Contact);
        splashes[^1].Frame.ShouldBe(expected: 7, customMessage: "the splash plays to its end");
    }

    /// <summary>A splash shows from its contact on for 240 ms and runs through its eight pictures.</summary>
    [Fact]
    public void Splash_AgeSteps_ShowsFor240Milliseconds()
    {
        int?[] frames = [.. new[] { 999L, 1000, 1029, 1030, 1120, 1239, 1240 }.Select(selector: elapsed =>
                Show(frame: Frame(elapsed: elapsed, impacts: [Impact(id: 4, time: 1000)])).SingleOrDefault()?.Frame)];
        frames.ShouldBe(expected: [null, 0, 0, 1, 4, 7, null]);
        EffectPicture splash = Show(frame: Frame(elapsed: 1010, impacts: [Impact(id: 4, time: 1000, x: 30_000)]))
                .ShouldHaveSingleItem();
        (splash.Kind, splash.Id, splash.X, splash.Y, splash.Alpha).ShouldBe(expected: (EffectKind.Splash, "4",
                30_000, 1500, 1));
    }

    /// <summary>
    /// Ten worlds repeat the same impact. The same time gives the same picture, and a later time gives a later one.
    /// </summary>
    [Fact]
    public void Splash_RepeatedWorld_GivesTheSamePicture()
    {
        ImmutableArray<EffectPicture> first = Show(frame: Frame(elapsed: 1010, impacts: [Impact(id: 4, time: 1000)]));
        first.ShouldHaveSingleItem();
        for (int repeat = 0; repeat < 10; repeat++)
        {
            Show(frame: Frame(elapsed: 1010, impacts: [Impact(id: 4, time: 1000)])).ShouldBe(expected: first);
        }

        int[] later = [.. Enumerable.Range(start: 1, count: 10).SelectMany(selector: step => Show(frame: Frame(
                elapsed: 1000 + (step * 30), impacts: [Impact(id: 4, time: 1000)]))).Select(selector: picture =>
                        picture.Frame)];
        later.ShouldBe(expected: [1, 2, 3, 4, 5, 6, 7]);
    }

    /// <summary>The end of an arrow has no splash.</summary>
    [Fact]
    public void Splash_ArrowImpact_ShowsNothing()
    {
        Show(frame: Frame(elapsed: 1010, impacts: [Impact(id: 4, time: 1000) with { Type = "Arrow" },
            Impact(id: 6, time: 1000)])).ShouldHaveSingleItem().Id.ShouldBe(expected: "6");
    }

    /// <summary>The host names an impact in terrain for 3 s, which does not make its splash longer.</summary>
    [Fact]
    public void Splash_SpitInTerrain_EndsAt240Milliseconds()
    {
        foreach (long elapsed in new[] { 1240L, 2500, 3999 })
        {
            Show(frame: Frame(elapsed: elapsed, impacts: [Impact(id: 4, time: 1000)])).ShouldBeEmpty();
        }

        Show(frame: Frame(elapsed: 1239, impacts: [Impact(id: 4, time: 1000)])).ShouldHaveSingleItem();
    }

    /// <summary>
    /// A burst belongs to the place of the body on the ground and grows for 600 ms to the radius. It keeps its opacity
    /// for 400 ms and is gone 200 ms later.
    /// </summary>
    [Fact]
    public void Burst_AgeSteps_ShowsFor600Milliseconds()
    {
        EffectPicture?[] steps = [.. new[] { 4999L, 5000, 5300, 5599, 5600, 5400, 5500 }.Select(selector: elapsed =>
                Of(kind: EffectKind.Burst, frame: Frame(elapsed: elapsed, corpses: [Body()])))];
        steps[0].ShouldBeNull();
        (steps[1]?.Progress, steps[1]?.Alpha, steps[1]?.Frame).ShouldBe(expected: (0, 0.8, 0));
        (steps[2]?.Progress, steps[2]?.Alpha, steps[2]?.Frame).ShouldBe(expected: (0.5, 0.8, 4));
        steps[3].ShouldNotBeNull().Progress.ShouldBe(expected: 599 / 600.0, tolerance: 1e-9);
        steps[4].ShouldBeNull();
        steps[5].ShouldNotBeNull().Alpha.ShouldBe(expected: 0.8, tolerance: 1e-9);
        steps[6].ShouldNotBeNull().Alpha.ShouldBe(expected: 0.4, tolerance: 1e-9);
        EffectPicture picture = Of(kind: EffectKind.Burst, frame: Frame(elapsed: 5000, corpses: [Body()]))
                .ShouldNotBeNull();
        (picture.Id, picture.X, picture.Y, picture.Radius).ShouldBe(expected: ("corpse-1", 40_000, 100, 48));
    }

    /// <summary>
    /// The pieces start together in the middle of the body and fly to the sides and up. The whole picture of each one
    /// stays above the ground, also with another radius.
    /// </summary>
    [Fact]
    public void Burst_Pieces_StayAboveTheGround()
    {
        int[] all = [.. Enumerable.Range(start: 0, count: EffectLedger.BurstPieces)];
        all.Select(selector: index => EffectLedger.Piece(index: index, progress: 0, radius: 48)).Distinct().Count()
                .ShouldBe(expected: 1);
        EffectLedger.Piece(index: 0, progress: 0, radius: 48).y.ShouldBeInRange(from: 15, to: 25);
        foreach (double radius in new[] { 0, 16, 48, 200.0 })
        {
            for (int step = 0; step <= 20; step++)
            {
                (double x, double y)[] places = [.. all.Select(selector: index => EffectLedger.Piece(index: index,
                        progress: step / 20.0, radius: radius))];
                places.Min(selector: place => place.y - (EffectLedger.SplashSize / 2.0)).ShouldBeGreaterThanOrEqualTo(
                        expected: 0);
                places.Max(selector: place => Math.Abs(value: place.x)).ShouldBe(expected: radius * step / 20,
                        tolerance: 1e-9);
                places.Sum(selector: place => place.x).ShouldBe(expected: 0, tolerance: 1e-9);
            }
        }
    }

    /// <summary>
    /// The visible part of a stain ends on the ground. The number follows the packed picture, whose last rows are
    /// empty, and every splash is as large as the rule of the pieces says.
    /// </summary>
    [Fact]
    public void Stain_VisiblePart_EndsOnTheGround()
    {
        using var pack = JsonDocument.Parse(utf8Json: Content(path: "content/packs/effects-portals.json"));
        JsonElement root = pack.RootElement;
        int[] Rect(string? key)
        {
            JsonElement part = root.GetProperty(propertyName: "parts").EnumerateArray().Single(predicate: row =>
                    row.GetProperty(propertyName: "key").ValueEquals(text: key));
            return [.. part.GetProperty(propertyName: "atlasRect").EnumerateArray().Select(selector: number =>
                    number.GetInt32())];
        }

        foreach (JsonElement key in root.GetProperty(propertyName: "splashFrames").EnumerateArray())
        {
            Rect(key: key.GetString())[2..].ShouldBe(expected: [EffectLedger.SplashSize, EffectLedger.SplashSize]);
        }

        int[] stain = Rect(key: root.GetProperty(propertyName: "effects").EnumerateArray().Single(predicate: row =>
                row.GetProperty(propertyName: "id").ValueEquals(text: "bloater.stain")).GetProperty(
                        propertyName: "part").GetString());
        (int width, byte[] rows) = PlantArtTests.Atlas(path: "effects/effects.png");
        int last = Enumerable.Range(start: 0, count: stain[3]).Last(predicate: y => Enumerable.Range(start: 0,
                count: stain[2]).Any(predicate: x => rows[((((stain[1] + y) * width) + stain[0] + x) * 4) + 3] > 0));
        double below = EffectLedger.StainHeight * (((last + 1) / (double)stain[3]) - 0.5);
        below.ShouldBe(expected: EffectLedger.StainRise, tolerance: 1e-9);
    }

    /// <summary>A stain is half transparent for 17 s and then fades evenly until it is gone at 20 s.</summary>
    [Fact]
    public void Stain_AgeSteps_FadesInTheLastThreeSeconds()
    {
        double?[] alphas = [.. new[] { -1L, 0, 17_000, 18_500, 19_999, 20_000 }.Select(selector: age =>
                Of(kind: EffectKind.Stain, frame: Frame(elapsed: 5000 + age, corpses: [Body()]))?.Alpha)];
        alphas[..4].ShouldBe(expected: [null, 0.5, 0.5, 0.25]);
        alphas[4].ShouldNotBeNull().ShouldBeInRange(from: 0.0001, to: 0.0002);
        alphas[5].ShouldBeNull();
        EffectPicture picture = Of(kind: EffectKind.Stain, frame: Frame(elapsed: 5000, corpses: [Body()]))
                .ShouldNotBeNull();
        (picture.Id, picture.X, picture.Y, picture.Radius).ShouldBe(expected: ("corpse-1", 40_000, 100, 48));
    }

    /// <summary>Who joins 12 s after the death sees the acid, and nothing bursts again.</summary>
    [Fact]
    public void Stain_LateGuest_SeesNoBurst()
    {
        Show(frame: Frame(elapsed: 17_000, corpses: [Body()])).ShouldHaveSingleItem().Kind.ShouldBe(
                expected: EffectKind.Stain);
    }

    /// <summary>The table decides how long a stain lies and how wide it is.</summary>
    [Fact]
    public void Stain_ChangedData_ChangesLengthAndRadius()
    {
        using var table = JsonDocument.Parse(json: """{"bloater":{"radiusUnits":2,"lifetimeSeconds":10}}""");
        (double lifetime, double radius) = EffectLedger.Stain(zombies: table.RootElement);
        ImmutableArray<EffectSource> sources = EffectLedger.Read(frame: Frame(elapsed: 0, corpses: [Body()]));
        EffectPicture before = EffectLedger.Show(sources: sources, elapsed: 14_999, cameraX: 0,
                stain: (lifetime, radius)).ShouldHaveSingleItem();
        (before.Radius * 2).ShouldBe(expected: 64);
        EffectLedger.Show(sources: sources, elapsed: 15_000, cameraX: 0, stain: (lifetime, radius))
                .ShouldBeEmpty();
        foreach (string broken in new[] { """{"radiusUnits":0,"lifetimeSeconds":10}""",
            """{"radiusUnits":2,"lifetimeSeconds":-1}""" })
        {
            using var wrong = JsonDocument.Parse(json: "{\"bloater\":" + broken + "}");
            JsonElement root = wrong.RootElement;
            Should.Throw<InvalidDataException>(actual: () => EffectLedger.Stain(zombies: root));
        }
    }

    /// <summary>A wrong radius or lifetime stops the start of a run and names the file, the field and the reason.
    /// </summary>
    [Fact]
    public void Stain_BadTable_IsRefusedByTheLoader()
    {
        const string Table = "content/config/zombies.json";
        (string Field, int Value, string Reason)[] rows =
        [
            ("radiusUnits", 0, "must be a number from 0.001 to 1000"),
            ("lifetimeSeconds", -1, FormattableString.Invariant(
                    formattable: $"must be a number from 0.001 to {RunDefinitions.MaximumDurationSeconds}")),
        ];
        foreach ((string field, int value, string reason) in rows)
        {
            JsonObject root = JsonNode.Parse(utf8Json: Content(path: Table)).ShouldNotBeNull().AsObject();
            root["bloater"].ShouldNotBeNull()[field] = value;
            byte[] edited = Encoding.UTF8.GetBytes(s: root.ToJsonString());
            Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(read: (path, _) => path is Table
                    ? edited : Content(path: path))).Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + Table
                            + ": bloater." + field + ", value " + value + ", " + reason);
        }

        RunDefinitions.Load(read: (path, _) => Content(path: path)).ShouldNotBeNull();
    }

    /// <summary>Only a dead bloater leaves acid, not another zombie and not a survivor.</summary>
    [Fact]
    public void Bloater_OtherArchetype_ShowsNothing()
    {
        string?[] others = [.. ProgressionReader.ArchetypeIds.Where(predicate: id => id is not "bloater"), null];
        others.Length.ShouldBe(expected: 7);
        ProgressionReader.ArchetypeIds.ShouldContain(elementPredicate: id => id == "bloater");
        Show(frame: Frame(elapsed: 5000, corpses: [.. others.Select(selector: (archetype, index) => Body(
                id: "corpse-" + index, archetype: archetype))])).ShouldBeEmpty();
        Show(frame: Frame(elapsed: 5000, corpses: [Body()])).Select(selector: picture => picture.Kind).ShouldBe(
                expected: [EffectKind.Burst, EffectKind.Stain]);
    }

    /// <summary>
    /// Of five stains the four nearest to the camera show, and another camera shows others. A stain that is gone takes
    /// no place, and bursts and splashes have their own four.
    /// </summary>
    [Fact]
    public void Limits_FiveStains_KeepTheFourNearest()
    {
        EquipmentProjectionSubject[] bodies = [.. Enumerable.Range(start: 1, count: 5).Select(selector: index =>
                Body(id: "corpse-" + index, x: index * 10_000))];
        CampaignViewFrame old = Frame(elapsed: 9000, corpses: bodies);
        Show(frame: old).Select(selector: picture => picture.Id).ShouldBe(
                expected: ["corpse-1", "corpse-2", "corpse-3", "corpse-4"]);
        Show(frame: old with { Camera = 31_000 }).Select(selector: picture => picture.Id).ShouldBe(
                expected: ["corpse-2", "corpse-3", "corpse-4", "corpse-5"]);
        bodies[0] = Body(id: "corpse-1", x: 10_000, diedAt: -20_000);
        Show(frame: Frame(elapsed: 9000, corpses: bodies)).Select(selector: picture => picture.Id).ShouldBe(
                expected: ["corpse-2", "corpse-3", "corpse-4", "corpse-5"]);
        EquipmentProjectionImpact[] hits = [.. Enumerable.Range(start: 1, count: 6).Select(selector: index =>
                Impact(id: index, time: 5000, x: index * 1000))];
        Show(frame: Frame(elapsed: 5000, impacts: hits, corpses: bodies)).CountBy(keySelector: picture =>
                picture.Kind).ShouldBe(expected: [new(key: EffectKind.Splash, value: 4),
                    new(key: EffectKind.Burst, value: 4), new(key: EffectKind.Stain, value: 4)]);
    }

    /// <summary>
    /// At the same distance the later death wins, and after that the smaller ID in the order of its characters. The
    /// order of the rows does not matter.
    /// </summary>
    [Fact]
    public void Limits_EqualDistance_KeepsTheYoungestThenTheSmallerId()
    {
        EquipmentProjectionSubject[] bodies =
        [
            Body(id: "corpse-30", x: 10_000, diedAt: 5000), Body(id: "corpse-1", x: -10_000, diedAt: 4000),
            Body(id: "corpse-4", x: -10_000, diedAt: 5000), Body(id: "corpse-20", x: 10_000, diedAt: 5000),
            Body(id: "corpse-9", x: 10_000, diedAt: 5000), Body(id: "corpse-10", x: -10_000, diedAt: 4500),
        ];
        string[] expected = ["corpse-20", "corpse-30", "corpse-4", "corpse-9"];
        Show(frame: Frame(elapsed: 9000, corpses: bodies)).Select(selector: picture => picture.Id).ShouldBe(
                expected: expected);
        Show(frame: Frame(elapsed: 9000, corpses: [.. bodies.Reverse()])).Select(selector: picture => picture.Id)
                .ShouldBe(expected: expected);
        bodies[4] = Body(id: "corpse-9", x: 10_000, diedAt: 4500);
        Show(frame: Frame(elapsed: 9000, corpses: bodies)).Select(selector: picture => picture.Id).ShouldBe(
                expected: ["corpse-10", "corpse-20", "corpse-30", "corpse-4"]);
    }

    /// <summary>Every spit in flight shows, also a far one and beside a full set of stains.</summary>
    [Fact]
    public void Limits_TwentyFlyingSpits_AreAllShown()
    {
        EquipmentProjectionArrow[] spits = [.. Enumerable.Range(start: 1, count: 20).Select(selector: index =>
                Spit(id: index, x: index * 5000))];
        Show(frame: Frame(elapsed: 9000, arrows: spits)).Length.ShouldBe(expected: 20);
        Show(frame: Frame(elapsed: 9000, arrows: spits, corpses: [.. Enumerable.Range(start: 1, count: 4).Select(
                selector: index => Body(id: "corpse-" + index, x: index))])).CountBy(keySelector: picture =>
                        picture.Kind).ShouldBe(expected: [new(key: EffectKind.Spit, value: 20),
                            new(key: EffectKind.Stain, value: 4)]);
    }

    /// <summary>The constants of the rule are the numbers of the packed effects.</summary>
    [Fact]
    public void Pack_Values_EqualTheLedger()
    {
        using var document = JsonDocument.Parse(utf8Json: Content(path: "content/packs/effects-portals.json"));
        JsonElement pack = document.RootElement;
        var effects = pack.GetProperty(propertyName: "effects").EnumerateArray().ToDictionary(keySelector: row =>
                row.GetProperty(propertyName: "id").GetString() ?? "", comparer: StringComparer.Ordinal);
        double Value(string id, string field)
        {
            return effects[key: id].GetProperty(propertyName: field).GetDouble();
        }

        double Alpha(string id)
        {
            return effects[key: id].GetProperty(propertyName: "color")[index: 3].GetDouble();
        }

        (Value(id: "spit.splash", field: "duration") * 1000).ShouldBe(expected: EffectLedger.SplashMilliseconds);
        (Value(id: "bloater.burst", field: "duration") * 1000).ShouldBe(expected: EffectLedger.BurstMilliseconds);
        (Value(id: "bloater.stain", field: "duration") * 1000).ShouldBe(expected: _stain.lifetime);
        (Value(id: "bloater.stain", field: "fadeSeconds") * 1000).ShouldBe(expected: EffectLedger.FadeMilliseconds);
        (Value(id: "spit.projectile", field: "duration") * 1000).ShouldBe(expected:
                EffectLedger.SpitPictureMilliseconds * EffectLedger.SeriesPictures);
        effects[key: "spit.projectile"].GetProperty(propertyName: "textureFrames")[index: 0].GetInt32().ShouldBe(
                expected: EffectLedger.SeriesPictures);
        pack.GetProperty(propertyName: "splashFrames").GetArrayLength().ShouldBe(
                expected: EffectLedger.SeriesPictures);
        (Alpha(id: "spit.projectile"), Alpha(id: "spit.splash"), Alpha(id: "bloater.burst"),
                Alpha(id: "bloater.stain")).ShouldBe(expected: (1, 1, EffectLedger.BurstAlpha,
                        EffectLedger.StainAlpha));
        JsonElement limits = pack.GetProperty(propertyName: "limits");
        limits.GetProperty(propertyName: "perEffect").GetInt32().ShouldBe(expected: EffectLedger.MostOfAKind);
        limits.GetProperty(propertyName: "total").GetInt32().ShouldBe(expected: EffectLedger.MostTogether);
    }

    /// <summary>Choosing the pictures changes nothing of what it reads.</summary>
    [Fact]
    public void Effects_Input_StaysUnchanged()
    {
        ImmutableArray<EffectSource> sources = EffectLedger.Read(frame: Frame(elapsed: 5000,
                arrows: [Spit(id: 2), Spit(id: 1)], impacts: [Impact(id: 3, time: 4990)], corpses: [Body()]));
        EffectSource[] before = [.. sources.Select(selector: source => source with { })];
        EffectLedger.Show(sources: sources, elapsed: 5000, cameraX: 0, stain: _stain).Length.ShouldBe(expected: 5);
        sources.ShouldBe(expected: before);
    }

    /// <summary>A place or a velocity that is no number gives nothing to draw.</summary>
    [Fact]
    public void Read_BrokenNumber_GivesNoSource()
    {
        foreach (double broken in new[] { double.NaN, double.PositiveInfinity })
        {
            EffectLedger.Read(frame: Frame(elapsed: 100, arrows: [Spit(id: 1), Spit(id: 2, x: broken),
                Spit(id: 3, velocity: (broken, 0)), Spit(id: 4, velocity: (0, broken))]))
                    .Select(selector: source => source.Id).ShouldBe(expected: ["1"]);
            EffectLedger.Read(frame: Frame(elapsed: 100, impacts: [Impact(id: 1, time: broken)],
                    corpses: [Body(diedAt: broken), Body(id: "corpse-2", diedAt: null)])).ShouldBeEmpty();
        }
    }

    /// <summary>The packaged lifetime in milliseconds and radius in units.</summary>
    private static readonly (double lifetime, double radius) _stain = PackagedStain();

    private static int Z(CampArtCatalog art, string id)
    {
        return art.MapNode(id: id).ShouldNotBeNull(customMessage: id).Z;
    }

    private static (double lifetime, double radius) PackagedStain()
    {
        using var table = JsonDocument.Parse(utf8Json: Content(path: "content/config/zombies.json"));
        return EffectLedger.Stain(zombies: table.RootElement);
    }

    private static byte[] Content(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }

    private static ImmutableArray<EffectPicture> Show(CampaignViewFrame frame)
    {
        return EffectLedger.Show(sources: EffectLedger.Read(frame: frame), elapsed: frame.Elapsed,
                cameraX: frame.Camera, stain: _stain);
    }

    private static EffectPicture? Of(EffectKind kind, CampaignViewFrame frame)
    {
        return Show(frame: frame).SingleOrDefault(predicate: picture => picture.Kind == kind);
    }

    private static CampaignViewFrame Frame(long elapsed, EquipmentProjectionArrow[]? arrows = null,
            EquipmentProjectionImpact[]? impacts = null, EquipmentProjectionSubject[]? corpses = null)
    {
        return View(drawn: State(elapsed: elapsed, arrows: arrows, impacts: impacts, corpses: corpses));
    }

    /// <summary>Gets what a view reads when this state is drawn, as RootCampaign fills it.</summary>
    private static CampaignViewFrame View(EquipmentProjectionFrame drawn)
    {
        return new CampaignViewFrame { Equipment = drawn, Elapsed = drawn.Elapsed };
    }

    private static EquipmentProjectionFrame State(long elapsed, EquipmentProjectionArrow[]? arrows = null,
            EquipmentProjectionImpact[]? impacts = null, EquipmentProjectionSubject[]? corpses = null)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 8000, ground: 100,
                actors: [], corpses: [.. corpses ?? []], arrows: [.. arrows ?? []], impacts: [.. impacts ?? []]);
    }

    private static EquipmentProjectionArrow Spit(long id, double x = 0, (double x, double y)? velocity = null)
    {
        return new EquipmentProjectionArrow(id: id, at: (x, 1500), velocity: velocity ?? (8, 0)) { Type = "Spit" };
    }

    private static EquipmentProjectionImpact Impact(long id, double time, double x = 0)
    {
        return new EquipmentProjectionImpact(id: id, at: (x, 1500), velocity: (8, 0), kind: "Terrain",
                target: "ground", time: time)
        {
            Type = "Spit",
        };
    }

    private static EquipmentProjectionSubject Body(string id = "corpse-1", string? archetype = "bloater",
            double? diedAt = 5000, double x = 40_000)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-08", at: (x, 100), facing: 1, layers: [],
                crowned: false, hostile: true, movement: "idle", diedAt: diedAt)
        {
            Archetype = archetype,
        };
    }
}
