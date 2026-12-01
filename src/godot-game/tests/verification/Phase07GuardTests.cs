using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the structural tower guards: slots by completed tier, authored socket conversion, structure-sourced
/// friendly arrows, their snapshot validation, targeting with attacker memory, and that guards are never survivors.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07GuardTests
{
    /// <summary>A completed tier-1 tower shoots the nearest stand-in once with a structure-sourced arrow.</summary>
    [Fact]
    public void GuardTracer_CompletedTower_ShootsNearestHostile()
    {
        FoundationSession session = Tracer();
        RunInventory inventory = Root(session: session).Inventory;
        string items = Items(session: session);
        session.Step(elapsedMilliseconds: 1000);
        RunCampGuards.Slot slot = Slots(session: session).ShouldHaveSingleItem();
        (slot.Id, slot.StructureId, slot.TargetId, slot.ReadyAt).ShouldBe(
                expected: (Slot0, TowerId, "hostile-a", 2400m));
        RunProjectiles.Arrow arrow = Arrows(session: session).ShouldHaveSingleItem();
        (arrow.SourceKind, arrow.SourceId, arrow.Hostile, arrow.Damage, arrow.LaunchedAt, arrow.Position).ShouldBe(
                expected: (RunDamage.SourceKind.Structure, Slot0, false, 14m, 1000m, (-22_500m, 6625m)));
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        world.GetProperty(propertyName: "Guards").EnumerateArray().Single().GetRawText().ShouldBe(
                expected: "{\"Id\":\"left.tower.1.guard-0\",\"StructureId\":\"left.tower.1\","
                        + "\"TargetId\":\"hostile-a\"}");
        world.GetProperty(propertyName: "Arrows").EnumerateArray().Single().GetProperty(propertyName: "Id")
                .GetInt64().ShouldBe(expected: arrow.Id);
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Impacts(session: session).ShouldHaveSingleItem();
        RunDamage.Hit hit = impact.Hit.ShouldNotBeNull();
        (impact.Kind, impact.TargetId, hit.SourceKind, hit.SourceId, hit.Damage).ShouldBe(expected:
                (RunProjectiles.Kind.Survivor, "hostile-a", RunDamage.SourceKind.Structure, Slot0, 14m));
        Health(session: session, id: "hostile-a").ShouldBe(expected: 86);
        Arrows(session: session).ShouldBeEmpty();
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrow.Id);
        Root(session: session).Inventory.ShouldBeSameAs(expected: inventory);
        Items(session: session).ShouldBe(expected: items);
    }

    /// <summary>The authored-pixel scale equals the packaged map scale and the runtime art scale.</summary>
    [Fact]
    public void GuardGeometry_AuthoredScale_MatchesMapAndRuntime()
    {
        RunCampGuards.SubunitsPerAuthoredPixel.ShouldBe(expected: 125);
        byte[] map = Phase06LoadTests.Resource(path: "content/config/map-sites.json",
                limit: FoundationSession.RequiredRunResources.maximumBytes);
        long authored = JsonNode.Parse(utf8Json: map).ShouldNotBeNull()["pixelsPerUnit"].ShouldNotBeNull()
                .GetValue<long>();
        RunCampGuards.AuthoredPixelsPerUnit.ShouldBe(expected: authored);
        RunCampGuards.AuthoredPixelsPerUnit.ShouldBe(
                expected: FoundationSpectator.PixelsPerUnit / FoundationSpectator.AuthoredArtScale);
        (RunCampGuards.SubunitsPerAuthoredPixel * RunCampGuards.AuthoredPixelsPerUnit)
                .ShouldBe(expected: RunWorld.SubunitsPerUnit);
    }

    /// <summary>Each tower tier's sockets convert to exact release points toward a target on either side.</summary>
    [Fact]
    public void GuardGeometry_TowerSockets_ConvertExactly()
    {
        (int tier, decimal height, decimal[] bodies)[] cases =
        [
            (1, 6625, [0]), (2, 6750, [-1750, 1750]), (3, 8250, [-3750, 0, 3750]),
        ];
        foreach ((int tier, decimal height, decimal[] bodies) in cases)
        {
            FoundationSession session = Phase07OrderTests.Plain();
            Tower(session: session, id: TowerId, x: TowerX, tier: tier);
            FoundationSession.RunPublication root = Root(session: session);
            ImmutableArray<RunCampGuards.Mount> mounts = Mounts(session: session);
            mounts.Select(selector: mount => mount.SlotId).ShouldBe(expected: [.. Enumerable.Range(start: 0,
                    count: tier).Select(selector: index => TowerId + ".guard-" + index.ToString(
                            provider: System.Globalization.CultureInfo.InvariantCulture))]);
            for (int index = 0; index < tier; index++)
            {
                RunCampGuards.Mount mount = mounts[index];
                (mount.PostX, mount.BodyX, mount.StructureId).ShouldBe(expected: (TowerX, bodies[index], TowerId));
                mount.Profile.ShouldBe(expected: root.Definitions.Camp.Guards.Profile(tier: tier));
                RunCampGuards.Release(mount: mount, world: root.World, targetX: TowerX - 1).ShouldBe(
                        expected: (TowerX + bodies[index] - 1500, height));
                RunCampGuards.Release(mount: mount, world: root.World, targetX: TowerX + 1).ShouldBe(
                        expected: (TowerX + bodies[index] + 1500, height));
            }
        }
    }

    /// <summary>Tower and wall tiers expose their DT-10 frame rects, and malformed rects reject at load.</summary>
    [Fact]
    public void StructureCollision_PackagedTiers_ExposeFrameRects()
    {
        RunCampDefinitions.StructureSettings structures = RunDefinitions.Default.Camp.Structures;
        RunCampDefinitions.StructureKind[] kinds =
        [
            RunCampDefinitions.StructureKind.Tower, RunCampDefinitions.StructureKind.Wall,
            RunCampDefinitions.StructureKind.Main,
        ];
        kinds.Select(selector: kind => string.Join(separator: ';', values: Enumerable.Range(start: 1, count: 3)
                .Select(selector: tier => structures.Tier(kind: kind, tier: tier).CollisionPixels?.ToString()
                        ?? "none"))).ShouldBe(expected:
                [
                    Rect(x: 18, height: 40) + ";" + Rect(x: 32, height: 56) + ";" + Rect(x: 44, height: 72),
                    Rect(x: 12, height: 27) + ";" + Rect(x: 12, height: 35) + ";" + Rect(x: 20, height: 40),
                    "none;none;none",
                ]);
        RejectCollision(tier: "tower-2", edit: collision => collision.Remove(propertyName: "rect"));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(32, 8, 8));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(32, 8, 8, 56, 1));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(32, 8, 0, 56));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(-1, 8, 8, 56));
        RejectCollision(tier: "main-1", edit: collision => collision["rect"] = new JsonArray(0, 0, 8, 8));
    }

    /// <summary>Delivered player, hostile and melee sources stay Survivor; only survivor arrows hit wildlife.</summary>
    [Fact]
    public void ArrowSources_DeliveredShots_KeepSurvivorKind()
    {
        FoundationSession player = Phase07OrderTests.Plain();
        _ = Phase06MeleeTests.Equip(session: player, id: "IT-07", slot: "left-hand");
        _ = Phase06MeleeTests.Equip(session: player, id: "IT-02", slot: "right-hand", quantity: 3);
        player.Attack(controller: Phase06MeleeTests.Control(), sequence: 1, aim: new RunCombat.Aim(x: 10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        RunProjectiles.Arrow friendly = Arrows(session: player).ShouldHaveSingleItem();
        (friendly.SourceKind, friendly.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Survivor,
                Phase06MeleeTests.Owner));
        RunProjectiles.HitsWildlife(arrow: friendly).ShouldBeTrue();
        FoundationSession enemy = Phase07OrderTests.Plain();
        Hostile(session: enemy, id: "archer", contactX: -20_000, bow: true);
        enemy.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: -10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        RunProjectiles.Arrow hostile = Arrows(session: enemy).ShouldHaveSingleItem();
        (hostile.SourceKind, hostile.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Survivor, "archer"));
        RunProjectiles.HitsWildlife(arrow: hostile).ShouldBeFalse();
        FoundationSession melee = Phase06MeleeTests.Start();
        Phase06MeleeTests.Enemy(session: melee, id: "first", x: -7500);
        RunDamage.Hit strike = melee.Attack(controller: Phase06MeleeTests.Control(), sequence: 1).Hits
                .ShouldHaveSingleItem();
        (strike.SourceKind, strike.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Survivor,
                Phase06MeleeTests.Owner));
        FoundationSession tower = Tracer();
        tower.Step(elapsedMilliseconds: 1000);
        RunProjectiles.HitsWildlife(arrow: Arrows(session: tower).ShouldHaveSingleItem()).ShouldBeFalse();
    }

    /// <summary>Structure arrows, hits and kills round-trip byte-identically, also after their tower falls.</summary>
    [Fact]
    public void GuardSnapshot_StructureShots_RoundTripByteIdentical()
    {
        FoundationSession session = Tracer();
        session.Step(elapsedMilliseconds: 1000);
        Kind(node: Combat(session: session, name: "Arrows").Single()).ShouldBe(expected: 1);
        Phase07OrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 1000);
        JsonObject impact = Combat(session: session, name: "Impacts").Single().ShouldNotBeNull().AsObject();
        (impact["SourceId"].ShouldNotBeNull().GetValue<string>(), Kind(node: impact),
                Kind(node: impact["Hit"])).ShouldBe(expected: (Slot0, 1, 1));
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession lethal = Tracer(health: 10);
        lethal.Step(elapsedMilliseconds: 1000);
        lethal.Step(elapsedMilliseconds: 1000);
        RunDamage.Hit fatal = Root(session: lethal).Combat.FatalHits.ShouldHaveSingleItem();
        (fatal.SourceKind, fatal.SourceId, fatal.TargetId, fatal.HealthAfter).ShouldBe(
                expected: (RunDamage.SourceKind.Structure, Slot0, "hostile-a", 0m));
        Root(session: lethal).Loot.Deaths.Count.ShouldBe(expected: 1);
        Kind(node: Combat(session: lethal, name: "FatalHits").Single()).ShouldBe(expected: 1);
        Phase07OrderTests.RoundTrip(session: lethal);
        FoundationSession fallen = Tracer();
        fallen.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Seed(session: fallen, edit: root => Fall(root: root, id: TowerId));
        Phase07OrderTests.RoundTrip(session: fallen);
        fallen.Step(elapsedMilliseconds: 100);
        Slots(session: fallen).ShouldBeEmpty();
        Arrows(session: fallen).ShouldHaveSingleItem().SourceId.ShouldBe(expected: Slot0);
        Phase07OrderTests.RoundTrip(session: fallen);
    }

    /// <summary>Forged arrow, hit and impact sources each reject atomically, while valid kinds restore.</summary>
    [Fact]
    public void GuardSnapshot_ForgedSources_RejectAtomically()
    {
        FoundationSession session = Tracer();
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: "left.wall.1", kind: RunCampSites.SiteKind.Wall, x: -15_000);
            Phase07OrderTests.Place(root: root, id: RunCampSites.MainId, kind: RunCampSites.SiteKind.Main, x: 0,
                    tier: 1, last: 1);
        });
        session.Step(elapsedMilliseconds: 1000);
        byte[] flying = session.CaptureRunSnapshot();
        Accept(session: session, baseline: flying, edit: root => Arrow(root: root)["SourceId"] = "main.guard-left");
        Accept(session: session, baseline: flying, edit: root => Arrow(root: root)["SourceId"] = TowerId + ".guard-2");
        foreach (string forged in new[]
                {
                    "left.tower.9.guard-0", "left.wall.1.guard-0", "left.tower.1.guard-9", "left.tower.1.guard-left",
                    "main.guard-0", "guard0", ".guard-0", "left.tower.1.", Phase06MeleeTests.Owner,
                })
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: flying, edit: root =>
                    Arrow(root: root)["SourceId"] = forged);
        }

        Action<JsonObject>[] arrows =
        [
            root => Arrow(root: root)["Hostile"] = true,
            root => Arrow(root: root)["SourceKind"] = 0,
            root => Arrow(root: root)["SourceKind"] = 2,
            root => Arrow(root: root).Remove(propertyName: "SourceKind"),
            root => Arrow(root: root)["SourceKind"] = null,
        ];
        foreach (Action<JsonObject> edit in arrows)
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: flying, edit: edit);
        }

        session.Step(elapsedMilliseconds: 1000);
        RejectForgedImpacts(session: session);
    }

    /// <summary>A hostile's Defense impact and a Phase 6 bow shot name their survivor source and round-trip.</summary>
    [Fact]
    public void GuardSnapshot_SurvivorImpacts_NameTheirSource()
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: session, id: "archer", contactX: -30_000, bow: true);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: TowerX, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        long spent = Arrows(session: session).ShouldHaveSingleItem().Id;
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Impacts(session: session).ShouldHaveSingleItem();
        (impact.ArrowId, impact.Kind, impact.TargetId, impact.SourceKind, impact.SourceId).ShouldBe(expected:
                (spent, RunProjectiles.Kind.Defense, TowerId, RunDamage.SourceKind.Survivor, "archer"));
        Arrows(session: session).Any(predicate: arrow => arrow.Id == spent).ShouldBeFalse();
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession bow = Phase07OrderTests.Plain();
        Hostile(session: bow, id: "first", contactX: -5000);
        _ = Phase06MeleeTests.Equip(session: bow, id: "IT-07", slot: "left-hand");
        _ = Phase06MeleeTests.Equip(session: bow, id: "IT-02", slot: "right-hand", quantity: 3);
        bow.Attack(controller: Phase06MeleeTests.Control(), sequence: 1, aim: new RunCombat.Aim(x: 10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        Kind(node: Combat(session: bow, name: "Arrows").Single()).ShouldBe(expected: 0);
        Phase07OrderTests.RoundTrip(session: bow);
        bow.Step(elapsedMilliseconds: 200);
        RunProjectiles.Impact shot = Impacts(session: bow).ShouldHaveSingleItem();
        RunDamage.Hit hit = shot.Hit.ShouldNotBeNull();
        (shot.Kind, shot.SourceKind, shot.SourceId, hit.SourceKind, hit.SourceId).ShouldBe(expected:
                (RunProjectiles.Kind.Survivor, RunDamage.SourceKind.Survivor, Phase06MeleeTests.Owner,
                        RunDamage.SourceKind.Survivor, Phase06MeleeTests.Owner));
        JsonNode? row = Combat(session: bow, name: "Impacts").Single();
        (Kind(node: row), Kind(node: row?["Hit"])).ShouldBe(expected: (0, 0));
        Phase07OrderTests.RoundTrip(session: bow);
    }

    internal const string TowerId = "left.tower.1";

    internal const string Slot0 = "left.tower.1.guard-0";

    internal const long TowerX = -21_000;

    /// <summary>Seeds a completed tower with no order and its completed, living Defense at the given health.</summary>
    internal static void Tower(FoundationSession session, string id, long x, int tier, decimal? health = null)
    {
        decimal maximum = RunCampSites.TierOf(definitions: session.Definitions, kind: RunCampSites.SiteKind.Tower,
                tier: tier).MaximumHealth;
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: id, kind: RunCampSites.SiteKind.Tower, x: x, tier: tier,
                    last: tier);
            Phase07OrderTests.Body(root: root, id: id, x: x, completed: true, wall: false,
                    health: health ?? maximum, maximum: maximum);
        });
    }

    /// <summary>Adds a hostile stand-in whose contact is the world x, optionally armed with bow and arrows.</summary>
    internal static void Hostile(FoundationSession session, string id, decimal contactX, decimal health = 100,
            bool bow = false)
    {
        Phase06MeleeTests.Enemy(session: session, id: id,
                x: contactX - Root(session: session).World.Origin.X, health: health);
        if (bow)
        {
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id, quantity: 30);
        }
    }

    /// <summary>Starts the tracer: a plain session, a completed tier-1 left.tower.1 and hostile-a 15 u away.</summary>
    internal static FoundationSession Tracer(decimal health = 100)
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: session, id: "hostile-a", contactX: -36_000, health: health);
        return session;
    }

    /// <summary>Reads the committed publication.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Reads the committed guard slots.</summary>
    internal static ImmutableArray<RunCampGuards.Slot> Slots(FoundationSession session)
    {
        return Root(session: session).Camp.Guards.Slots;
    }

    /// <summary>Reads the committed arrows in flight.</summary>
    internal static ImmutableArray<RunProjectiles.Arrow> Arrows(FoundationSession session)
    {
        return Root(session: session).Combat.Arrows;
    }

    /// <summary>Reads the impacts resolved by the last step.</summary>
    internal static ImmutableArray<RunProjectiles.Impact> Impacts(FoundationSession session)
    {
        return Root(session: session).Combat.Impacts;
    }

    /// <summary>Derives the guard mounts of the committed camp.</summary>
    internal static ImmutableArray<RunCampGuards.Mount> Mounts(FoundationSession session)
    {
        FoundationSession.RunPublication root = Root(session: session);
        return RunCampGuards.Mounts(sites: root.Camp.Sites, world: root.World, definitions: root.Definitions);
    }

    /// <summary>Reads one survivor's committed health.</summary>
    internal static decimal Health(FoundationSession session, string id)
    {
        return Root(session: session).Population.Survivors.Single(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: id)).Health;
    }

    /// <summary>Describes the inventory counter and every item for unchanged-inventory comparisons.</summary>
    internal static string Items(FoundationSession session)
    {
        RunInventory inventory = Root(session: session).Inventory;
        return inventory.NextItemId.ToString(provider: System.Globalization.CultureInfo.InvariantCulture) + "|"
                + string.Join(separator: '|', values: inventory.Items.Select(selector: item => item.ToString()));
    }

    /// <summary>Reads one combat array of the captured snapshot.</summary>
    internal static JsonArray Combat(FoundationSession session, string name)
    {
        return JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull()["Combat"].ShouldNotBeNull()
                [name].ShouldNotBeNull().AsArray();
    }

    /// <summary>Reads the numeric SourceKind member of a captured arrow, hit or impact row.</summary>
    internal static int Kind(JsonNode? node)
    {
        return node.ShouldNotBeNull()["SourceKind"].ShouldNotBeNull().GetValue<int>();
    }

    /// <summary>Gets the first captured arrow row.</summary>
    internal static JsonObject Arrow(JsonObject root)
    {
        return root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }

    /// <summary>Gets the first captured impact row.</summary>
    internal static JsonObject Impact(JsonObject root)
    {
        return root["Combat"].ShouldNotBeNull()["Impacts"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }

    /// <summary>Destroys a completed structure in a captured snapshot: CompletedTier 0, a dead Defense row.</summary>
    internal static void Fall(JsonObject root, string id)
    {
        JsonObject defense = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row =>
                        StringComparer.Ordinal.Equals(x: row["Id"].ShouldNotBeNull().GetValue<string>(), y: id));
        defense["Living"] = false;
        defense["Health"] = 0;
        Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row =>
                        StringComparer.Ordinal.Equals(x: row["Id"].ShouldNotBeNull().GetValue<string>(), y: id))
                ["CompletedTier"] = 0;
    }

    /// <summary>Restores an edited snapshot successfully, then restores the baseline again.</summary>
    internal static void Accept(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changed = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changed);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changed.ToJsonString()),
                error: out string? error).ShouldBeTrue(customMessage: error);
        session.TryRestoreRunSnapshot(data: baseline, error: out error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    private static void RejectForgedImpacts(FoundationSession session)
    {
        byte[] struck = session.CaptureRunSnapshot();
        Accept(session: session, baseline: struck, edit: root => Retarget(impact: Impact(root: root),
                kind: RunProjectiles.Kind.Defense, sourceKind: 0, sourceId: "hostile-a"));
        Accept(session: session, baseline: struck, edit: root => Retarget(impact: Impact(root: root),
                kind: RunProjectiles.Kind.Wildlife, sourceKind: 0, sourceId: Phase06MeleeTests.Owner));
        Action<JsonObject>[] edits =
        [
            root =>
            {
                Impact(root: root)["TargetId"] = "survivor-02";
                Impact(root: root)["Hit"].ShouldNotBeNull()["TargetId"] = "survivor-02";
            },
            root => Impact(root: root)["SourceId"] = TowerId + ".guard-1",
            root => Impact(root: root)["SourceKind"] = 0,
            root => Retarget(impact: Impact(root: root), kind: RunProjectiles.Kind.Defense, sourceKind: 1,
                    sourceId: Slot0),
            root => Retarget(impact: Impact(root: root), kind: RunProjectiles.Kind.Defense, sourceKind: 0,
                    sourceId: Phase06MeleeTests.Owner),
            root => Retarget(impact: Impact(root: root), kind: RunProjectiles.Kind.Wildlife, sourceKind: 1,
                    sourceId: Slot0),
            root => Impact(root: root)["Hit"].ShouldNotBeNull().AsObject().Remove(propertyName: "SourceKind"),
            root => Impact(root: root)["Hit"].ShouldNotBeNull()["SourceKind"] = null,
            root => Impact(root: root).Remove(propertyName: "SourceKind"),
            root => Impact(root: root)["SourceKind"] = null,
            root => Impact(root: root).Remove(propertyName: "SourceId"),
            root => Impact(root: root)["SourceId"] = null,
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: struck, edit: edit);
        }
    }

    private static void Retarget(JsonObject impact, RunProjectiles.Kind kind, int sourceKind, string sourceId)
    {
        impact["Kind"] = (int)kind;
        impact["Hit"] = null;
        impact["TargetId"] = kind == RunProjectiles.Kind.Defense ? TowerId : "animal.1";
        impact["SourceKind"] = sourceKind;
        impact["SourceId"] = sourceId;
    }

    private static string Rect(int x, int height)
    {
        return new RunCampDefinitions.PixelRect(x: x, y: 8, width: 8, height: height).ToString();
    }

    private static void RejectCollision(string tier, Action<JsonObject> edit)
    {
        const string Path = "content/config/structures.json";
        int limit = FoundationSession.RequiredRunResources.maximumBytes;
        JsonObject document = JsonNode.Parse(utf8Json: Phase06LoadTests.Resource(path: Path, limit: limit))
                .ShouldNotBeNull().AsObject();
        JsonObject row = document["tiers"].ShouldNotBeNull().AsArray().Select(selector: node =>
                node.ShouldNotBeNull().AsObject()).Single(predicate: node => StringComparer.Ordinal.Equals(
                        x: node["structureId"].ShouldNotBeNull().GetValue<string>(), y: tier));
        edit(obj: row["collision"].ShouldNotBeNull().AsObject());
        byte[] changed = Encoding.UTF8.GetBytes(s: document.ToJsonString());
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (candidate, size) => StringComparer.Ordinal.Equals(x: candidate, y: Path) ? changed
                        : Phase06LoadTests.Resource(path: candidate, limit: size)));
        error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + Path + ": " + tier + ".collision");
    }
}
