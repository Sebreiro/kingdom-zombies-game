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

    /// <summary>A burst starts at the body on the ground, grows for 600 ms to the radius and gets thinner.</summary>
    [Fact]
    public void Burst_AgeSteps_ShowsFor600Milliseconds()
    {
        EffectPicture?[] steps = [.. new[] { 4999L, 5000, 5300, 5599, 5600 }.Select(selector: elapsed =>
                Of(kind: EffectKind.Burst, frame: Frame(elapsed: elapsed, corpses: [Body()])))];
        steps[0].ShouldBeNull();
        (steps[1]?.Progress, steps[1]?.Alpha, steps[1]?.Frame).ShouldBe(expected: (0, 0.8, 0));
        (steps[2]?.Progress, steps[2]?.Alpha, steps[2]?.Frame).ShouldBe(expected: (0.5, 0.4, 4));
        steps[3].ShouldNotBeNull().Progress.ShouldBe(expected: 599 / 600.0, tolerance: 1e-9);
        steps[4].ShouldBeNull();
        EffectPicture picture = Of(kind: EffectKind.Burst, frame: Frame(elapsed: 5000, corpses: [Body()]))
                .ShouldNotBeNull();
        (picture.Id, picture.X, picture.Y, picture.Radius).ShouldBe(expected: ("corpse-1", 40_000, 100, 48));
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
        EffectPicture before = EffectLedger.Show(sources: sources, elapsed: 14_999, stain: (lifetime, radius))
                .ShouldHaveSingleItem();
        (before.Radius * 2).ShouldBe(expected: 64);
        EffectLedger.Show(sources: sources, elapsed: 15_000, stain: (lifetime, radius)).ShouldBeEmpty();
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
        return EffectLedger.Show(sources: EffectLedger.Read(frame: frame), elapsed: frame.Elapsed, stain: _stain);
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
            double? diedAt = 5000)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-08", at: (40_000, 100), facing: 1, layers: [],
                crowned: false, hostile: true, movement: "idle", diedAt: diedAt)
        {
            Archetype = archetype,
        };
    }
}
