using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Rig;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the campaign tables cannot load with values that give a run without a working campaign or a save that
/// does not load, and that each refusal names the file, the field, the value and the reason.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignTableRuleTests
{
    /// <summary>
    /// Each number that contradicts another one is refused. The last accepted value next to it loads.
    /// </summary>
    [Fact]
    public void ContradictingNumbers_AreRefused()
    {
        const string Defense = "/defense/cooldownSeconds";
        const string Late = ", must be at least releaseSeconds, which is 10, because a portal lets out one wave at "
                + "a time";
        const string Far = ", is farther than the arrow of content/config/combat.json flies";
        Loads(edits: Set(path: Portals, field: Defense, value: 10));
        Refused(expected: "defense.cooldownSeconds, value 9.999" + Late, edits: Set(path: Portals, field: Defense,
                value: 9.999m));
        Refused(expected: "defense.cooldownSeconds, value 0, must be a number from 0.001 to 600",
                edits: Set(path: Portals, field: Defense, value: 0));
        Refused(expected: "common.unarmedStaminaCost, value 0, must be a number from 0.001 to 10000",
                edits: Set(path: Zombies, field: "/common/unarmedStaminaCost", value: 0));
        Loads(edits: Set(path: Zombies, field: "/targeting/threatDistanceUnits", value: 55));
        Refused(expected: "targeting.threatDistanceUnits, value 56" + Far, edits: Set(path: Zombies,
                field: "/targeting/threatDistanceUnits", value: 56));
        Refused(expected: "rally.archerFiringUnits, value 56" + Far, edits:
                [.. Set(path: Portals, field: "/rally/archerFiringUnits", value: 56),
                    .. Set(path: Jobs, field: "/army/archerFiringUnits", value: 56)]);
        Refused(expected: "rally.locationInsideWallUnits, value 26, must be at most 25, where the innermost wall of "
                + "content/config/map-sites.json stands, so that a rally stays on its side", edits:
                [.. Set(path: Portals, field: "/rally/locationInsideWallUnits", value: 26),
                    .. Set(path: Jobs, field: "/army/rallyInsideWallUnits", value: 26)]);
        Refused(expected: "rally.interactionDistanceUnits, value 0.5, must be a number from 1 to 1000",
                edits: Set(path: Portals, field: "/rally/interactionDistanceUnits", value: 0.5m));
        Loads(edits: Set(path: Combat, field: "/projectiles/1/lifetimeSeconds", value: 2));
        Refused(expected: "attacks.spitter.spit.reachUnits, value 16, is farther than the spit flies, which is 15.992",
                edits: Set(path: Combat, field: "/projectiles/1/lifetimeSeconds", value: 1.999m));
        Refused(expected: "projectiles.spit.gravityUnitsPerSecondSquared, value 1, must be a whole number from 0 to 0",
                edits: Set(path: Combat, field: "/projectiles/1/gravityUnitsPerSecondSquared", value: 1));
    }

    /// <summary>
    /// A zombie can always get the stamina for its dearest attack with the heaviest load: with its hands, its spit, a
    /// bow or a melee weapon in each hand. Without recovery it would strike until it is tired and then never again.
    /// </summary>
    [Fact]
    public void ZombieWithoutTheStaminaToStrike_IsRefused()
    {
        const string Stamina = "/common/stamina";
        Loads(edits: Set(path: Zombies, field: Stamina, value: 30));
        foreach ((decimal stamina, string least, string attack, string field, decimal cost) in new[]
        {
            (29.999m, "30.0", "two weapons of content/config/combat.json", "/attacks/4/staminaCost", 10m),
            (100m, "100.50", "two weapons of content/config/combat.json", "/attacks/1/staminaCost", 33.5m),
            (100m, "100.5", "the bow of content/config/combat.json", "/attacks/5/staminaCost", 67m),
            (100m, "100.5", "the spit of content/config/combat.json", "/attacks/6/staminaCost", 67m),
        })
        {
            Refused(expected: FormattableString.Invariant(formattable: $"common.stamina, value {stamina}, must be at ")
                    + "least " + least + ", the price of the dearest attack with the heaviest load: " + attack,
                    path: Zombies, edits: [.. Set(path: Combat, field: field, value: cost),
                        .. Set(path: Zombies, field: Stamina, value: stamina)]);
        }

        Refused(expected: "common.stamina, value 100, must be at least 151.5, the price of the dearest attack with the "
                + "heaviest load: the hands", edits: Set(path: Zombies, field: "/common/unarmedStaminaCost",
                        value: 101));
        Refused(expected: "common.regenerationPerSecond, value 0, must be a number from 0.001 to 10000",
                edits: Set(path: Zombies, field: "/common/regenerationPerSecond", value: 0));
        Loads(edits: Set(path: Zombies, field: "/common/regenerationPerSecond", value: 0.001m));
    }

    /// <summary>
    /// A table that can fill the waves of a save is refused, by its zombies or by its number of waves. The largest
    /// wave still loads for each kind alone.
    /// </summary>
    [Fact]
    public void WavesWithoutRoom_AreRefused()
    {
        const string Rest = ", with the defenders and the times of this table and the wave sizes of "
                + "content/config/zombie-progression.json, and a save holds 10000 in 256 waves";
        (string, string, JsonNode?)[] night = Set(path: Progression, field: "/stages/0/regularPerPortal", value: 1000);
        (string, string, JsonNode?)[] fallen = Set(path: Progression, field: "/stages/0/retaliationPerPortal",
                value: 1000);
        Loads(edits: night);
        Loads(edits: fallen);
        Refused(expected: "defense.cooldownSeconds, value 30, lets 10112 zombies in 18 waves wait at one time" + Rest,
                edits: [.. night, .. fallen]);
        Loads(edits: Set(path: Portals, field: "/defense/delaySeconds", value: 600));
        Refused(expected: "defense.cooldownSeconds, value 10, lets 4012 zombies in 386 waves wait at one time" + Rest,
                edits: [.. Set(path: Portals, field: "/defense/delaySeconds", value: 600),
                    .. Set(path: Portals, field: "/defense/cooldownSeconds", value: 10)]);
    }

    /// <summary>
    /// A squad that is too small is filled with injured and unarmed warriors too. The old rule, "ready" warriors only,
    /// is refused in both tables, and the two tables hold the same word.
    /// </summary>
    [Fact]
    public void ReplacedSquadRule_IsRefused()
    {
        const string Rule = "fill-with-other-warriors-who-can-fight";
        foreach (string old in new[] { "fill-with-other-ready-warriors", "other-ready-warriors" })
        {
            Refused(expected: "rally.shortage, value \"" + old + "\", the rule is retired: injured and unarmed "
                    + "warriors fill the squad too, use \"" + Rule + "\"", path: Portals, edits: Set(path: Portals,
                            field: "/rally/shortage", value: old));
            Refused(expected: "rally.shortage, value \"" + Rule + "\", must equal content/config/jobs.json "
                    + "army.shortageMix, which is \"" + old + "\"", path: Portals, edits: Set(path: Jobs,
                            field: "/army/shortageMix", value: old));
        }
    }

    /// <summary>
    /// The highest numbers that the loader calculates are true: one second after the first dusk of the last stage four
    /// portals fall, and from then on the living one of each side is hit every second. With the shortest cooldown the
    /// queue comes close to the calculated numbers and never passes them, whichever portals live on.
    /// </summary>
    [Theory]
    [InlineData("1", 9, 5)]
    [InlineData("3", 8, 7)]
    public void CalculatedQueue_HoldsTheWorstNight(string living, int waveTenths, int zombieTenths)
    {
        RunDefinitions tables = Load(edits: [.. Set(path: Portals, field: "/defense/cooldownSeconds", value: 10),
            .. Set(path: Portals, field: "/retaliation/releaseSeconds", value: 90)]);
        (long waves, long zombies) = WaveLimits.Highest(portals: tables.Campaign.Portals,
                progression: tables.Campaign.Progression);
        long dusk = (12 * 900_000) + 600_000;
        RunPublication root = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: ReleaseQueueTests.Start(
                at: dusk - 2000)), definitions: tables);
        string[] last = ["left.portal." + living, "right.portal." + living];
        string[] fallen = [.. root.Campaign.Portals.Select(selector: portal => portal.Id).Except(second: last,
                comparer: StringComparer.Ordinal)];
        (int waves, int zombies) most = (0, 0);
        for (int second = 0; second <= 120; second++)
        {
            PortalHit[] hits = [.. last.Where(predicate: _ => second > 2).Select(selector: portal =>
                    PortalDefenseTests.Hit(portal: portal, damage: 1)), .. second == 3 ? fallen.Select(
                            selector: portal => PortalDefenseTests.Hit(portal: portal, damage: 8000)) : []];
            root = PortalDefenseTests.Struck(root: root, now: dusk - 2000 + (second * 1000), hits: hits);
            most = (Math.Max(val1: most.waves, val2: root.Campaign.Waves.Length), Math.Max(val1: most.zombies,
                    val2: WaveLimits.Waiting(waves: root.Campaign.Waves)));
        }

        ((long)most.waves).ShouldBeInRange(from: waves * waveTenths / 10, to: waves);
        ((long)most.zombies).ShouldBeInRange(from: zombies * zombieTenths / 10, to: zombies);
    }

    /// <summary>A text that a save cannot hold is refused by the check that a restored run uses.</summary>
    [Fact]
    public void TextsThatASaveRefuses_AreRefused()
    {
        const string Word = ", must be a text of 1 to 128 characters and not only spaces";
        (string, string, JsonNode?)[] Named(string first, string second)
        {
            return [.. Set(path: Map, field: "/portals/0/id", value: first), .. Set(path: Map, field: "/portals/1/id",
                    value: second), .. Renamed(old: "left.portal.1", name: first),
                .. Renamed(old: "left.portal.2", name: second)];
        }

        Refused(expected: "qualities.0.qualityId, value \" \"" + Word, edits: Set(path: Loot,
                field: "/qualities/0/qualityId", value: " "));
        Refused(expected: "stages.0.qualityRef, value \"\\t\"" + Word, edits: Set(path: Progression,
                field: "/stages/0/qualityRef", value: "\t"));
        string half = "p".PadRight(totalWidth: 55, paddingChar: 'p');
        Loads(edits: Named(first: half, second: half[1..]));
        Refused(expected: "portals.0.id, value " + half + "q, is too long: the ID of a wave names two portals, and a "
                + "saved run holds IDs of at most 128 characters", edits: Named(first: half + "q", second: "short"));
    }

    /// <summary>
    /// Every amount of the guaranteed items is proved. Here 1,500 money and 90 arrows fit the pockets, but two stacks
    /// of money leave no place for the second stack of arrows, and one stack of money leaves places again.
    /// </summary>
    [Fact]
    public void GuaranteedItems_FitAtEveryAmount()
    {
        (string, string, JsonNode?)[] items =
        [
            .. Set(path: Items, field: "/definitions/1/footprint", value: new JsonArray(1, 3)),
            .. Set(path: Items, field: "/definitions/11/storage", value: new JsonArray(3, 3)),
            .. Set(path: Loot, field: "/guarantees/archer/arrows", value: new JsonArray(24, 90)),
            .. Set(path: Zombies, field: "/archetypes/5/guarantee", value: "usable-bow-and-24-90-arrows"),
        ];
        Refused(expected: "guarantees.archer.arrows, value 90, does not fit an empty body: archer with quality Q0 and "
                + "1000 money", edits: [.. items, .. Set(path: Loot, field: "/qualities/0/money",
                        value: new JsonArray(1, 1500))]);
        RunDefinitions tables = Load(edits: [.. items, .. Set(path: Loot, field: "/qualities/0/money",
                value: new JsonArray(1001, 1500))]);
        tables.Campaign.Loot.Qualities["Q0"].Money.ShouldBe(expected: (1001, 1500));
    }

    /// <summary>Every portal stops people with the same box, and the first one of another size is named.</summary>
    [Fact]
    public void PortalWithAnotherBlocker_IsRefused()
    {
        const string Rect = "/blocker/rect";
        const string Taller = ", must equal portals.0.blocker.rect, because all portals stop people alike";
        Refused(expected: "portals.3.blocker.rect, value [-1,-64,2,71]" + Taller, path: Map, edits: Set(path: Map,
                field: "/portals/3" + Rect, value: new JsonArray(-1, -64, 2, 71)));
        Refused(expected: "portals.1.blocker.rect, value [-1,-64,2,70]" + Taller, path: Map, edits: Set(path: Map,
                field: "/portals/0" + Rect, value: new JsonArray(-1, -65, 2, 70)));
        Loads(edits: [.. Enumerable.Range(start: 0, count: 6).SelectMany(selector: index => Set(path: Map,
                field: "/portals/" + Text(number: index) + Rect, value: new JsonArray(-1, -64, 2, 71)))]);
    }

    /// <summary>A weapon pool with nothing but fists cannot give a spare weapon.</summary>
    [Fact]
    public void WeaponPoolWithoutAWeapon_IsRefused()
    {
        Refused(expected: "weaponPool, value [\"fists\"], must hold fists and weapons of content/config/combat.json",
                edits: [.. Set(path: Loot, field: "/weaponPool", value: new JsonArray("fists")),
                    .. Enumerable.Range(start: 0, count: 5).SelectMany(selector: index => Set(path: Loot,
                            field: "/qualities/" + Text(number: index) + "/weaponWeights",
                            value: new JsonArray(100)))]);
    }

    /// <summary>
    /// Each reader of the campaign gets one broken value of each kind. Every message names file, field, value and
    /// reason.
    /// </summary>
    [Fact]
    public void BrokenValues_AreNamedByEveryReader()
    {
        (string path, string field, string name, JsonNode? value, string shown, string? reason)[] rows =
        [
            (Run, "/activeZombieCap", "activeZombieCap", 40, "40",
                    "the field is retired: living zombies have no limit"),
            (Time, "/escalationIntervalDays", "escalationIntervalDays", 0, "0",
                    "must be a whole number from 1 to 1000"),
            (Jobs, "/army", "army", 7, "7", "must be an object"),
            (Combat, "/contactLimits", "contactLimits", null, "null", "must be an object"),
            (Combat, "/contactLimits/survivor", "contactLimits.survivor", 0, "0",
                    "must be a whole number from 1 to 1000"),
            (Combat, "/contactLimits/structure", "contactLimits.structure", "six", "\"six\"",
                    "must be a whole number from 1 to 1000"),
            (Combat, "/attacks/6/attackId", "attacks.spitter.spit", "spit", "missing", "must be a row of attacks"),
            (Combat, "/attacks/6/itemRef", "attacks.spitter.spit.itemRef", "IT-04", "\"IT-04\"", "must be null"),
            (Combat, "/attacks/6/projectile", "attacks.spitter.spit.projectile", "arrow", "\"arrow\"",
                    "must be \"spit\""),
            (Combat, "/attacks/6/damage", "attacks.spitter.spit.damage", -1, "-1", "must be a number from 0 to 10000"),
            (Combat, "/projectiles/1/projectileId", "projectiles.spit", "slime", "missing",
                    "must be a row of projectiles"),
            (Combat, "/projectiles/1/stopAtTerrain", "projectiles.spit.stopAtTerrain", false, "false", "must be true"),
            (Combat, "/projectiles/1/speedUnitsPerSecond", "projectiles.spit.speedUnitsPerSecond", 0, "0",
                    "must be a number from 0.001 to 1000"),
            (Combat, "/projectiles/1/targetRangeUnits", "projectiles.spit.targetRangeUnits", -1, "-1",
                    "must be a number from 1 to 1000"),
            (Combat, "/projectiles/1/targetRangeUnits", "projectiles.spit.targetRangeUnits", Missing, "missing",
                    "must be a number from 1 to 1000"),
            (Combat, "/projectiles/1/targetRangeUnits", "attacks.spitter.spit.reachUnits", 15, "16",
                    "must equal projectiles.spit.targetRangeUnits, which is 15"),
            (Combat, "/projectiles/0/gravityUnitsPerSecondSquared", "projectiles.arrow.gravityUnitsPerSecondSquared",
                    0.0009m, "0.0009", "must be 0 or a number from 0.001 to 1000"),
            (Combat, "/projectiles/0/gravityUnitsPerSecondSquared", "projectiles.arrow.gravityUnitsPerSecondSquared",
                    1001, "1001", "must be 0 or a number from 0.001 to 1000"),
            (Map, "/portals/3/revealRadius", "portals.3.revealRadius", Missing, "missing",
                    "must equal reveal.radiusUnits, which is 24"),
            (Map, "/reveal/radiusUnits", "reveal.radiusUnits", 0.5, "0.5", "must be a whole number from 1 to 1000"),
            (Map, "/portals/3/revealRadius", "portals.3.revealRadius", 23, "23",
                    "must equal reveal.radiusUnits, which is 24"),
            (Map, "/portals/3/spawnOffset", "portals.3.spawnOffset", new JsonArray(2), "[2]",
                    "must be 2 whole numbers of units"),
            (Map, "/portals/3/projectileRect", "portals.3.projectileRect", new JsonArray(0, -9, 1, 9), "[0,-9,1,9]",
                    "must stand on the ground and be as wide as the blocker"),
            (Loot, "/foodPool", "foodPool", new JsonArray(), "[]", "must be a list with at least one entry"),
            (Loot, "/optional/1/weights", "optional.1.weights", new JsonArray(0, 0, 0), "[0,0,0]",
                    "must hold 3 whole weights, at least one above 0"),
            (Loot, "/qualities/0/weaponWeights", "qualities.0.weaponWeights", new JsonArray(1, 1, 1, 1, 1, 1),
                    "[1,1,1,1,1,1]", null),
            (Zombies, "/bloater/damage", "bloater.damage", 1, "1", "must be a whole number from 0 to 0"),
            (Zombies, "/archetypes/6/deathEffect", "archetypes.6.deathEffect", "FX-08", "\"FX-08\"",
                    "must be \"FX-07\""),
            (Progression, "/queues/concurrentPerPortal", "queues.concurrentPerPortal", 2, "2",
                    "must be a whole number from 1 to 1"),
            (Portals, "/rally/failedCharge", "rally.failedCharge", 1, "1", "must be a whole number from 0 to 0"),
        ];
        foreach ((string path, string field, string name, JsonNode? value, string shown, string? reason) in rows)
        {
            Refused(expected: name + ", value " + shown + ", " + (reason ?? "adds up to 6 and must add up to 100"),
                    path: path, edits: Set(path: path, field: field, value: value));
        }
    }

    /// <summary>
    /// Every field of the four campaign tables is read, and every field of the combat table that belongs to the spit
    /// or to the places around a target: without it, and with half a character in its place, the table is refused with
    /// file, field, value and reason. The fields that only describe the game to an author are listed.
    /// </summary>
    [Theory]
    [InlineData(Zombies)]
    [InlineData(Loot)]
    [InlineData(Progression)]
    [InlineData(Portals)]
    [InlineData(Combat, "/attacks/6/", "attacks.releaseSound", "attacks.impactSound")]
    [InlineData(Combat, "/projectiles/1/")]
    [InlineData(Combat, "/contactLimits/")]
    public void EveryField_IsReadAndNamed(string path, string part = "/", params string[] sounds)
    {
        string[] described = path switch
        {
            Zombies => ["archetypes.label", "common.equipmentAppearance", "common.skin"],
            Loot => ["generation.continuingSources", "generation.exceptions"],
            _ => sounds,
        };
        var unread = new SortedSet<string>(comparer: StringComparer.Ordinal);
        foreach (string field in Fields(node: Table(path: path), at: "").Where(predicate: field =>
                field is not "/id" and not "/version" && field.StartsWith(value: part,
                        comparisonType: StringComparison.Ordinal)))
        {
            foreach (string broken in char.IsDigit(c: field.Split(separator: '/')[^1][0]) ? [Half]
                    : new[] { Missing, Half })
            {
                string? message = Message(edits: Set(path: path, field: field, value: broken));
                if (message is null)
                {
                    _ = unread.Add(item: string.Join(separator: '.', values: field.Split(separator: '/').Where(
                            predicate: part => part.Length > 0 && !char.IsDigit(c: part[0]))));
                    continue;
                }

                string start = "RUN_DEFINITION_INVALID " + path + ": ";
                message.ShouldStartWith(expected: start, customMessage: field);
                string[] parts = message[start.Length..].Split(separator: ", ");
                parts.Length.ShouldBeGreaterThanOrEqualTo(expected: 3, customMessage: field + " " + message);
                ("/" + parts[0].Replace(oldChar: '.', newChar: '/')).ShouldStartWith(expected: Owner(field: field),
                        customMessage: field + " " + message);
                parts[1].ShouldStartWith(expected: "value ", customMessage: field + " " + message);
            }
        }

        unread.ShouldBe(expected: described, ignoreOrder: true);
    }

    /// <summary>
    /// A text with half a character in a document that the campaign did not change gives at least the file.
    /// </summary>
    [Fact]
    public void HalfACharacter_IsNoStrangeError()
    {
        Message(edits: Set(path: Run, field: "/initialUncontrolledRole", value: Half)).ShouldNotBeNull()
                .ShouldStartWith(expected: "RUN_DEFINITION_INVALID " + Run + ": ");
    }

    /// <summary>The table names the body that the players see for each archetype.</summary>
    [Fact]
    public void BodiesOfTheTable_AreTheDrawnOnes()
    {
        Bodies(tables: RunDefinitions.Default).ShouldBeEmpty();
        Bodies(tables: Load(edits: [.. Set(path: Zombies, field: "/archetypes/0/bodyRef", value: "CH-08"),
            .. Set(path: Zombies, field: "/archetypes/6/bodyRef", value: "CH-02")])).ShouldBe(expected:
                    ["bloater", "shambler"]);
    }

    /// <summary>A reference to another file names the file that the game reads.</summary>
    [Theory]
    [InlineData(Portals, "/worldRef", "content/world/portal-assemblies.json")]
    [InlineData(Portals, "/mapRef", "content/config/map-sites.json")]
    [InlineData(Portals, "/progressionRef", Progression)]
    [InlineData(Progression, "/regular/openingGraceRef", Time)]
    [InlineData(Zombies, "/common/combatRef", Combat)]
    [InlineData(Zombies, "/common/weightPenaltyRef", "content/config/survivors.json")]
    [InlineData(Zombies, "/bloater/effectPackRef", "content/packs/effects-portals.json")]
    public void ReferenceToAnotherFile_IsRefused(string path, string field, string file)
    {
        string name = field[1..].Replace(oldChar: '/', newChar: '.');
        Refused(expected: name + ", value \"content/config/items.json\", must be \"" + file + "\"", path: path,
                edits: Set(path: path, field: field, value: Items));
    }

    /// <summary>The guarantee of the archer tells the arrows that it really gets.</summary>
    [Fact]
    public void ArcherGuarantee_TellsTheArrowsOfTheTable()
    {
        (string, string, JsonNode?)[] fewer = Set(path: Loot, field: "/guarantees/archer/arrows",
                value: new JsonArray(20, 40));
        Refused(expected: "archetypes.5.guarantee, value \"usable-bow-and-24-48-arrows\", must be "
                + "\"usable-bow-and-20-40-arrows\"", path: Zombies, edits: fewer);
        Load(edits: [.. fewer, .. Set(path: Zombies, field: "/archetypes/5/guarantee",
                value: "usable-bow-and-20-40-arrows")]).Campaign.Loot.ArcherArrows.ShouldBe(expected: (20, 40));
    }

    internal const string Zombies = "content/config/zombies.json";
    internal const string Loot = "content/config/zombie-loot.json";
    internal const string Progression = "content/config/zombie-progression.json";
    internal const string Portals = "content/config/portals-assaults.json";
    internal const string Combat = "content/config/combat.json";
    internal const string Jobs = "content/config/jobs.json";
    internal const string Map = "content/config/map-sites.json";

    /// <summary>Makes an edit of one field, named by the steps to it.</summary>
    internal static (string path, string field, JsonNode? value)[] Set(string path, string field, JsonNode? value)
    {
        return [(path, field, value)];
    }

    /// <summary>Loads the packaged tables with these edits.</summary>
    internal static RunDefinitions Load(params (string path, string field, JsonNode? value)[] edits)
    {
        return RunDefinitions.Load(read: (candidate, limit) =>
        {
            (string path, string field, JsonNode? value)[] own = [.. edits.Where(predicate: edit =>
                    StringComparer.Ordinal.Equals(x: edit.path, y: candidate))];
            if (own.Length == 0)
            {
                return SurvivorsLoadTests.Resource(path: candidate, limit: limit);
            }

            JsonNode root = Table(path: candidate);
            foreach ((_, string field, JsonNode? value) in own)
            {
                Put(root: root, field: field, value: value);
            }

            return Encoding.UTF8.GetBytes(s: root.ToJsonString().Replace(oldValue: '"' + Half + '"',
                    newValue: "\"\\ud800\"", comparisonType: StringComparison.Ordinal));
        });
    }

    internal static JsonNode Table(string path)
    {
        return JsonNode.Parse(utf8Json: SurvivorsLoadTests.Resource(path: path, limit: int.MaxValue))
                .ShouldNotBeNull();
    }

    /// <summary>Gets the message with which these edits are refused, or null when they load.</summary>
    internal static string? Message(params (string path, string field, JsonNode? value)[] edits)
    {
        try
        {
            _ = Load(edits: edits);
            return null;
        }
        catch (InvalidDataException error)
        {
            return error.Message;
        }
    }

    /// <summary>
    /// Renames a portal or another place in each field of the map that names it, and on request in its own ID.
    /// </summary>
    internal static IEnumerable<(string, string, JsonNode?)> Renamed(string old, string name, bool own = false)
    {
        JsonNode map = Table(path: Map);
        return Fields(node: map, at: "").Where(predicate: Names).SelectMany(selector: field => Set(path: Map,
                field: field, value: name));

        bool Names(string field)
        {
            return (own || !field.EndsWith(value: "/id", comparisonType: StringComparison.Ordinal))
                    && At(root: map, field: field) is JsonValue value && value.TryGetValue(value: out string? text)
                    && StringComparer.Ordinal.Equals(x: text, y: old);
        }
    }

    private const string Run = "content/config/run.json";
    private const string Time = "content/config/time.json";
    private const string Items = "content/config/items.json";
    private const string Missing = "@missing@";
    private const string Half = "@half@";

    private static void Put(JsonNode root, string field, JsonNode? value)
    {
        string[] steps = field.Split(separator: '/')[1..];
        JsonNode owner = steps[..^1].Aggregate(seed: root, func: (node, step) => (node is JsonArray list
                ? list[index: Number(step: step)] : node[step]).ShouldNotBeNull(customMessage: field));
        bool missing = value is JsonValue text && text.TryGetValue(value: out string? word) && word is Missing;
        if (owner is JsonArray rows)
        {
            rows.RemoveAt(index: Number(step: steps[^1]));
            if (!missing)
            {
                rows.Insert(index: Number(step: steps[^1]), item: value?.DeepClone());
            }
        }
        else if (missing)
        {
            _ = owner.AsObject().Remove(propertyName: steps[^1]);
        }
        else
        {
            owner[steps[^1]] = value?.DeepClone();
        }
    }

    private static int Number(string step)
    {
        return int.Parse(s: step, provider: CultureInfo.InvariantCulture);
    }

    private static string Text(int number)
    {
        return number.ToString(provider: CultureInfo.InvariantCulture);
    }

    private static void Loads(params (string path, string field, JsonNode? value)[] edits)
    {
        Message(edits: edits).ShouldBeNull();
    }

    /// <summary>Asserts the whole message. Without a path it names the table of the first edit.</summary>
    private static void Refused(string expected, (string path, string field, JsonNode? value)[] edits,
            string? path = null)
    {
        string? message = Message(edits: edits);
        (message ?? "loaded").ShouldEndWith(expected: ": " + expected);
        if (path is not null)
        {
            message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + path + ": " + expected);
        }
    }

    private static JsonNode? At(JsonNode root, string field)
    {
        return field.Split(separator: '/')[1..].Aggregate(seed: (JsonNode?)root, func: (node, step) =>
                node is JsonArray list ? list[index: Number(step: step)] : node?[step]);
    }

    /// <summary>Lists every property and every entry of a list below a node.</summary>
    private static IEnumerable<string> Fields(JsonNode? node, string at)
    {
        (string name, JsonNode? child)[] children = node switch
        {
            JsonObject part => [.. part.Select(selector: pair => (pair.Key, pair.Value))],
            JsonArray list => [.. list.Index().Select(selector: row => (Text(number: row.Index), row.Item))],
            _ => [],
        };
        return children.SelectMany(selector: child => Fields(node: child.child, at: at + "/" + child.name)
                .Prepend(element: at + "/" + child.name));
    }

    /// <summary>Gets the part of a field that every message about it names: the first step.</summary>
    private static string Owner(string field)
    {
        return "/" + field.Split(separator: '/')[1];
    }

    private static string[] Bodies(RunDefinitions tables)
    {
        return [.. tables.Campaign.Zombies.Archetypes.Values.Where(predicate: row => !StringComparer.Ordinal.Equals(
                x: row.BodyId, y: RigBodies.For(archetype: row.Id, hostile: true))).Select(selector: row => row.Id)
                .Order(comparer: StringComparer.Ordinal)];
    }
}
