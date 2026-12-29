using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the typed campaign tables, the stage of a day and the refusal of bad or retired values.</summary>
[Trait("Tier", "1")]
public sealed class CampaignDefinitionsTests
{
    /// <summary>E051: a stage changes on its first day, and every day after the table keeps the last stage.</summary>
    [Fact]
    public void Phase08_E051_Stage_FollowsTheDayAndStopsAtTheLastRow()
    {
        (int day, int stage)[] expected =
        [
            (1, 0), (3, 0), (4, 1), (6, 1), (7, 2), (9, 2), (10, 3), (12, 3), (13, 4), (14, 4), (1000000, 4),
        ];
        foreach ((int day, int stage) in expected)
        {
            Packaged.StageIndex(day: day).ShouldBe(expected: stage, customMessage: $"day {day}");
        }

        Packaged.StageIndex(day: int.MaxValue).ShouldBe(expected: 4);
        Should.Throw<ArgumentOutOfRangeException>(actual: () => Packaged.StageIndex(day: 0));
    }

    /// <summary>E052: stage rows follow each other in order, and only the last row is open.</summary>
    [Fact]
    public void Phase08_E052_StageRows_LeaveNoGapAndNoDuplicate()
    {
        Packaged.Stages.Select(selector: stage => stage.Index).ShouldBe(expected: [0, 1, 2, 3, 4]);
        string order = ": the stages run from 0 in order, without a gap or a repeat";
        Refused(path: ProgressionPath, edit: root => Rows(root: root, field: "stages").RemoveAt(index: 2),
                expected: "stages.2.stageId, value 3, must be 2" + order);
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 2)["stageId"] = 1,
                expected: "stages.2.stageId, value 1, must be 2" + order);
        Refused(path: ProgressionPath, edit: Swap, expected: "stages.1.stageId, value 2, must be 1" + order);
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 0)["days"] = Days(first: 2, last: 3),
                expected: "stages.0.days, value [2,3], must start on day 1 and name the last day");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 1)["days"] = Days(first: 3, last: 6),
                expected: "stages.1.days, value [3,6], must start on day 4 and name the last day");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 1)["days"] = Days(first: 4, last: 7),
                expected: "stages.1.days, value [4,7], must end on day 6: only the last stage stays open");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 4)["days"] = Days(first: 13, last: 15),
                expected: "stages.4.days, value [13,15], must end with \"onward\": the last stage stays open");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 3)["days"] =
                Days(first: 10, last: "onward"),
                expected: "stages.3.days, value [10,\"onward\"], must end on day 12: only the last stage stays open");
        Refused(path: ProgressionPath, edit: root => root["extendStages"] = false,
                expected: "extendStages, value false, must be true");
    }

    /// <summary>A sixth stage needs no code: the fifth row gets an end, and the new row takes over.</summary>
    [Fact]
    public void CampaignProgression_AddedStage_CountsFromItsFirstDay()
    {
        ProgressionSettings longer = Load(path: ProgressionPath, edit: root => AddStages(root: root, count: 1))
                .Campaign.Progression;
        longer.Stages.Length.ShouldBe(expected: 6);
        (int day, int stage)[] expected = [(12, 3), (13, 4), (15, 4), (16, 5), (1000000, 5)];
        foreach ((int day, int stage) in expected)
        {
            longer.StageIndex(day: day).ShouldBe(expected: stage, customMessage: $"day {day}");
        }

        Load(path: ProgressionPath, edit: root => AddStages(root: root, count: 95)).Campaign.Progression.Stages
                .Length.ShouldBe(expected: 100);
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => Load(path: ProgressionPath,
                edit: root => AddStages(root: root, count: 96)));
        error.Message.ShouldEndWith(expected: ", must hold 1 to 100 rows");
    }

    /// <summary>The packaged table has exactly the five rows of the specification.</summary>
    [Fact]
    public void CampaignProgression_PackagedTable_HoldsTheFiveStages()
    {
        (Packaged.OriginDay, Packaged.IntervalDays, Packaged.FirstScheduledNight, Packaged.WavesPerSource,
                Packaged.RegularRelease).ShouldBe(expected: (1, 3, 2, 1, 90000m));
        Packaged.Stages.Select(selector: stage => (stage.Regular, stage.Retaliation, stage.Quality))
                .ShouldBe(expected: [(6, 6, "Q0"), (12, 10, "Q1"), (24, 16, "Q2"), (40, 24, "Q3"), (50, 32, "Q4")]);
        int[][] weights =
        [
            [75, 20, 0, 0, 0, 5, 0], [55, 20, 5, 5, 5, 8, 2], [35, 20, 12, 10, 8, 10, 5],
            [25, 20, 15, 15, 10, 10, 5], [20, 15, 20, 20, 10, 10, 5],
        ];
        for (int index = 0; index < weights.Length; index++)
        {
            Packaged.Stages[index].Weights.Weights.ShouldBe(expected: weights[index]);
        }
    }

    /// <summary>An edit of one stage value changes that value and nothing else.</summary>
    [Fact]
    public void CampaignProgression_SeparateEdits_ChangeOneValue()
    {
        ImmutableArray<string> packaged = Describe(progression: Packaged);
        (string field, JsonNode value, string row)[] edits =
        [
            ("regularPerPortal", 25, "2|25|16|Q2|35,20,12,10,8,10,5"),
            ("retaliationPerPortal", 17, "2|24|17|Q2|35,20,12,10,8,10,5"),
            ("variantWeights", new JsonArray(34, 21, 12, 10, 8, 10, 5), "2|24|16|Q2|34,21,12,10,8,10,5"),
            ("qualityRef", "Q3", "2|24|16|Q3|35,20,12,10,8,10,5"),
        ];
        foreach ((string field, JsonNode value, string row) in edits)
        {
            ProgressionSettings changed = Load(path: ProgressionPath, edit: root =>
                    Stage(root: root, index: 2)[field] = value.DeepClone()).Campaign.Progression;
            Describe(progression: changed).ShouldBe(expected: packaged.SetItem(index: 2, item: row),
                    customMessage: field);
        }
    }

    /// <summary>E053: an empty list and weights without any chance stop the run before it starts.</summary>
    [Fact]
    public void Phase08_E053_EmptyStagesOrWeights_AreRefused()
    {
        string list = ", value [], must be a list with at least one entry";
        Refused(path: ProgressionPath, edit: root => root["stages"] = new JsonArray(), expected: "stages" + list);
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 1)["variantWeights"] = new JsonArray(),
                expected: "stages.1.variantWeights" + list);
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 1)["variantWeights"] =
                new JsonArray(0, 0, 0, 0, 0, 0, 0),
                expected: "stages.1.variantWeights, value [0,0,0,0,0,0,0], adds up to 0 and must add up to 100");
        Refused(path: ProgressionPath, edit: root => root["variantOrder"] = new JsonArray(),
                expected: "variantOrder" + list);
        Refused(path: ZombiesPath, edit: root => root["archetypes"] = new JsonArray(), expected: "archetypes" + list);
        Refused(path: LootPath, edit: root => root["qualities"] = new JsonArray(), expected: "qualities" + list);
    }

    /// <summary>E055: over the rolls 0 to 99 every archetype comes up exactly as often as its weight says.</summary>
    [Fact]
    public void Phase08_E055_WeightsOfHundred_PickEveryEntryExactly()
    {
        foreach (StageSettings stage in Packaged.Stages)
        {
            PickShares(table: stage.Weights).ShouldBe(expected: stage.Weights.Weights);
        }

        foreach (QualitySettings quality in RunDefinitions.Default.Campaign.Loot.Qualities.Values)
        {
            PickShares(table: quality.WeaponWeights).ShouldBe(expected: quality.WeaponWeights.Weights);
        }

        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 0)["weaponWeights"] =
                new JsonArray(55, 25, 15, 0, 0, 6), expected: "qualities.0.weaponWeights, value [55,25,15,0,0,6], "
                        + "adds up to 101 and must add up to 100");
        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 0)["weaponWeights"] =
                new JsonArray(55, 25, 15, 0, 0, 4), expected: "qualities.0.weaponWeights, value [55,25,15,0,0,4], "
                        + "adds up to 99 and must add up to 100");

        Should.Throw<ArgumentOutOfRangeException>(actual: () => Packaged.Stages[0].Weights.Pick(roll: 100));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => Packaged.Stages[0].Weights.Pick(roll: -1));
        Should.Throw<ArgumentException>(actual: () => new WeightTable(weights: [50, 49]));
        Should.Throw<ArgumentException>(actual: () => new WeightTable(weights: [101, -1]));
        string field = "stages.0.variantWeights, value ";
        (JsonArray weights, string reason)[] refused =
        [
            (new JsonArray(74, 20, 0, 0, 0, 5, 0), "adds up to 99 and must add up to 100"),
            (new JsonArray(76, 20, 0, 0, 0, 5, 0), "adds up to 101 and must add up to 100"),
            (new JsonArray(80, 25, 0, 0, 0, -5, 0), "must hold whole weights from 0 to 100"),
            (new JsonArray(74.5, 20.5, 0, 0, 0, 5, 0), "must hold whole weights from 0 to 100"),
            (new JsonArray(75, 20, 0, 0, 0, 5), "must hold 7 weights"),
        ];
        foreach ((JsonArray weights, string reason) in refused)
        {
            Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 0)["variantWeights"] =
                    weights.DeepClone(), expected: field + weights.ToJsonString() + ", " + reason);
        }
    }

    /// <summary>E056: a stage is computed from the day, so neither order nor repetition of questions matters.</summary>
    [Fact]
    public void Phase08_E056_StageQuestions_NeverChangeAnything()
    {
        ImmutableArray<string> before = Describe(progression: Packaged);
        int[] days = [13, 1, 1000000, 7, 7, 4, 13, 1, 10];
        int[] first = [.. days.Select(selector: day => Packaged.StageIndex(day: day))];
        first.ShouldBe(expected: [4, 0, 4, 2, 2, 1, 4, 0, 3]);
        days.Reverse().Select(selector: day => Packaged.StageIndex(day: day)).ShouldBe(expected: first.Reverse());
        ProgressionSettings again = RunDefinitions.Load(read: ReadFixture).Campaign.Progression;
        days.Select(selector: day => again.StageIndex(day: day)).ShouldBe(expected: first);
        Describe(progression: Packaged).ShouldBe(expected: before);
        Describe(progression: again).ShouldBe(expected: before);
    }

    /// <summary>The limits of living zombies and the old wave rules are refused by name.</summary>
    [Fact]
    public void CampaignProgression_ZombieCap_IsRefusedWithReason()
    {
        string retired = ", the field is retired: living zombies have no limit";
        Refused(path: RunPath, edit: root => root["activeZombieCap"] = 300,
                expected: "activeZombieCap, value 300" + retired);
        Refused(path: TimePath, edit: root => root["regularWavesPerLivingPortalPerNight"] = 1,
                expected: "regularWavesPerLivingPortalPerNight, value 1, the field is retired: "
                        + "only the nearest surviving portal of each side sends regular waves");
        Refused(path: ProgressionPath, edit: root => Part(root: root, field: "queues")["activeLivingCap"] = 300,
                expected: "queues.activeLivingCap, value 300" + retired);
        Refused(path: ProgressionPath, edit: root => Part(root: root, field: "queues")["includes"] =
                new JsonArray("regular"), expected: "queues.includes, value [\"regular\"]" + retired);
        Refused(path: ProgressionPath, edit: root => Part(root: root, field: "queues")["full"] = "wait",
                expected: "queues.full, value \"wait\"" + retired);
        Refused(path: ProgressionPath, edit: root => Rows(root: Part(root: root, field: "queues"), field: "saved")[2] =
                "warnings", expected: "queues.saved, value [\"spawning\",\"queues\",\"warnings\",\"event-identities\","
                        + "\"created-inve, the entry \"warnings\" is retired: no wave announces itself");
        foreach (string source in _oldSources)
        {
            Refused(path: ProgressionPath, edit: root => Part(root: root, field: "regular")["source"] = source,
                    expected: "regular.source, value \"" + source + "\"" + RetiredSource);
        }
    }

    /// <summary>A missing, wrong or impossible progression value names field, value and reason.</summary>
    [Fact]
    public void CampaignProgression_BadValues_NameFieldValueAndReason()
    {
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 0).Remove(
                propertyName: "regularPerPortal"),
                expected: "stages.0.regularPerPortal, value missing, must be a whole number from 1 to 1000");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 0)["retaliationPerPortal"] = -6,
                expected: "stages.0.retaliationPerPortal, value -6, must be a whole number from 1 to 1000");
        Refused(path: ProgressionPath, edit: root => Part(root: root, field: "regular")["releaseSeconds"] = -90,
                expected: "regular.releaseSeconds, value -90, must be a number from 0.001 to 600");
        Refused(path: ProgressionPath, edit: root => root["intervalDays"] = 4,
                expected: "intervalDays, value 4, must equal content/config/time.json escalationIntervalDays, "
                        + "which is 3");
        Refused(path: ProgressionPath, edit: root => root["playerCountScaling"] = true,
                expected: "playerCountScaling, value true, must be false");
        Refused(path: ProgressionPath, edit: root => root["retreat"] = 5,
                expected: "retreat, value 5, must be an object");
        Refused(path: TimePath, edit: root => root["firstScheduledNight"] = 3,
                expected: "firstScheduledNight, value 3, must be the night after the openingWaveFreeDays");
        RunDefinitions.MaximumDocumentBytes.ShouldBe(expected: 65536);
        string indented = Encoding.UTF8.GetString(bytes: ReadFixture(path: ProgressionPath, limit: 65536))
                .Replace(oldValue: "        1,\n        3\n", newValue: "        1,\n        4\n",
                        comparisonType: StringComparison.Ordinal);
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (path, limit) => path is ProgressionPath ? Encoding.UTF8.GetBytes(s: indented)
                        : ReadFixture(path: path, limit: limit)));
        error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + ProgressionPath
                + ": stages.0.days, value [ 1, 4 ], must end on day 3: only the last stage stays open");
    }

    /// <summary>The seven archetypes hold the values of the specification, in the order of the weights.</summary>
    [Fact]
    public void CampaignZombies_SevenArchetypes_HoldTheTableValues()
    {
        ZombieSettings zombies = RunDefinitions.Default.Campaign.Zombies;
        (string id, string body, decimal health, decimal speed, decimal damage, decimal pace, decimal factor)[] rows =
        [
            ("shambler", "CH-02", 65m, 1.5m, 8m, 1200m, 1m), ("runner", "CH-03", 45m, 2.7m, 6m, 650m, 0.9m),
            ("brute", "CH-04", 240m, 1m, 22m, 1600m, 1.35m), ("armored", "CH-05", 120m, 1.3m, 10m, 1200m, 1m),
            ("spitter", "CH-06", 80m, 1.2m, 6m, 1400m, 0.85m), ("archer", "CH-07", 65m, 1.4m, 6m, 1100m, 1m),
            ("bloater", "CH-08", 180m, 1m, 12m, 1500m, 1m),
        ];
        zombies.Order.Select(selector: id => zombies.Archetypes[id]).Select(selector: row => (row.Id, row.BodyId,
                row.Health, row.WalkSpeed, row.UnarmedDamage, row.UnarmedInterval, row.WeaponFactor))
                .ShouldBe(expected: rows);
        zombies.Archetypes.Count.ShouldBe(expected: 7);
        (zombies.Stamina, zombies.StaminaPerSecond, zombies.StaminaDelay, zombies.UnarmedStamina,
                zombies.UnarmedReach, zombies.ThreatRange).ShouldBe(expected: (100m, 12m, 500m, 3m, 1100L, 12000L));
        Refused(path: ZombiesPath, edit: root => Row(root: root, field: "archetypes", index: 1)["health"] = 0,
                expected: "archetypes.1.health, value 0, must be a number from 0.001 to 1000000");
        Refused(path: ZombiesPath, edit: root => Row(root: root, field: "archetypes", index: 1)["archetypeId"] =
                "shambler", expected: "archetypes.1.archetypeId, value \"shambler\", must be \"runner\"");
        Refused(path: ZombiesPath, edit: root => Row(root: root, field: "archetypes", index: 1)["bodyRef"] = "CH-01",
                expected: "archetypes.1.bodyRef, value \"CH-01\", must be a zombie body from CH-02 to CH-08");
        Refused(path: ZombiesPath, edit: root => Row(root: root, field: "archetypes", index: 1)["bodyRef"] = "CH-02",
                expected: "archetypes.bodyRef, value CH-02, CH-02, CH-04, CH-05, CH-06, CH-07, CH-08, "
                        + "must be a different body in each row");
        Refused(path: ZombiesPath, edit: root => Part(root: root, field: "bloater")["damage"] = 1,
                expected: "bloater.damage, value 1, must be a whole number from 0 to 0");
        Refused(path: ZombiesPath, edit: root => Part(root: root, field: "common")["unarmedReachUnits"] = 1.0005,
                expected: "common.unarmedReachUnits, value 1.0005, must be a multiple of 0.001 units");
    }

    /// <summary>The spit has the damage, pace, reach and flight of the combat table.</summary>
    [Fact]
    public void CampaignSpit_Table_GivesDamageReachAndFlight()
    {
        SpitSettings spit = RunDefinitions.Default.Campaign.Zombies.Spit;
        (spit.Damage, spit.Interval, spit.Reach, spit.Stamina, spit.Speed, spit.Lifetime).ShouldBe(
                expected: (12m, 3000m, 16000L, 6m, 8m, 3000m));
        Refused(path: CombatPath, edit: root => Row(root: root, field: "projectiles", index: 1)["areaDamage"] = true,
                expected: "projectiles.spit.areaDamage, value true, must be false");
        Refused(path: CombatPath, edit: root => Row(root: root, field: "projectiles", index: 1)["targetRangeUnits"] =
                15, expected: "attacks.spitter.spit.reachUnits, value 16, must equal "
                        + "projectiles.spit.targetRangeUnits, which is 15");
    }

    /// <summary>Each of the six portals of the map has the row of its rank on its side.</summary>
    [Fact]
    public void CampaignPortals_SixProfiles_JoinTablesByRank()
    {
        PortalSettings portals = RunDefinitions.Default.Campaign.Portals;
        portals.Profiles.Values.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => (row.Id, row.Side, row.Ordinal, row.X, row.SpawnX, row.Health, row.Defenders,
                        row.MinimumStage)).ShouldBe(expected:
                [
                    ("left.portal.1", MapSide.Left, 1, -100000L, -102000L, 2500m, 6, 0),
                    ("left.portal.2", MapSide.Left, 2, -190000L, -192000L, 5000m, 10, 1),
                    ("left.portal.3", MapSide.Left, 3, -280000L, -282000L, 8000m, 14, 2),
                    ("right.portal.1", MapSide.Right, 1, 100000L, 102000L, 2500m, 6, 0),
                    ("right.portal.2", MapSide.Right, 2, 190000L, 192000L, 5000m, 10, 1),
                    ("right.portal.3", MapSide.Right, 3, 280000L, 282000L, 8000m, 14, 2),
                ]);
        portals.Profiles.ShouldAllBe(elementPredicate: pair => pair.Key == pair.Value.Id && pair.Value.HitBox
                == new SubunitRect(x: -1000, y: -9000, width: 2000, height: 9000));
        (portals.DefenseDelay, portals.DefenseRelease, portals.DefenseCooldown, portals.RetaliationRelease)
                .ShouldBe(expected: (2000m, 10000m, 30000m, 60000m));
        (portals.ThreatenedPortalRange, portals.ThreatenedDefenderRange, portals.RevealRange)
                .ShouldBe(expected: (16000L, 12000L, 24000L));
    }

    /// <summary>A bad portal value, a missing rank and a bad map field stop the run.</summary>
    [Fact]
    public void CampaignPortals_BadValues_NameFieldValueAndReason()
    {
        const string NoSpawn = ", must be a place on the ground, outside the portal and inside the map";
        Refused(path: PortalsPath, edit: root => Row(root: root, field: "profiles", index: 2)["minimumStage"] = 5,
                expected: "profiles.2.minimumStage, value 5, must be a stage of "
                        + "content/config/zombie-progression.json, which ends at 4");
        Refused(path: PortalsPath, edit: root => Row(root: root, field: "profiles", index: 0)["health"] = -1,
                expected: "profiles.0.health, value -1, must be a number from 0.001 to 1000000");
        Refused(path: PortalsPath, edit: root => Rows(root: root, field: "profiles").RemoveAt(index: 1),
                expected: "profiles, value 2 rows, must be the rows nearest, middle and farthest");
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "defense")["releaseSeconds"] = 0,
                expected: "defense.releaseSeconds, value 0, must be a number from 0.001 to 600");
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "retaliation").Remove(
                propertyName: "releaseSeconds"),
                expected: "retaliation.releaseSeconds, value missing, must be a number from 0.001 to 600");
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "regular")["releaseSeconds"] = 80,
                expected: "regular.releaseSeconds, value 80, must equal content/config/zombie-progression.json "
                        + "regular.releaseSeconds, which is 90");
        Refused(path: PortalsPath, edit: root => Rows(root: Part(root: root, field: "rally"), field: "unavailable")
                .RemoveAt(index: 5), expected: "rally.unavailable, value "
                        + "[\"insufficient-ready-warriors\",\"existing-assault-on-side\",\"squad, must be "
                        + "insufficient-ready-warriors, existing-assault-on-side, squad-returning, "
                        + "no-surviving-portal, insufficient-carried-money, out-of-reach in this order");
        Refused(path: MapPath, edit: root => Rows(root: root, field: "portals").RemoveAt(index: 5),
                expected: "profiles, value 3 rows, must fit content/config/map-sites.json, which has 2 portals on "
                        + "side Right", reported: PortalsPath);
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 0)["spawnOffset"] =
                new JsonArray(2, 0), expected: "portals.0.spawnOffset, value [2,0]" + NoSpawn);
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 2)["spawnOffset"] =
                new JsonArray(-40, 0), expected: "portals.2.spawnOffset, value [-40,0]" + NoSpawn);
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 0)["projectileRect"] =
                new JsonArray(-1, -9, 2, 10), expected: "portals.0.projectileRect, value [-1,-9,2,10], "
                        + "must stand on the ground and be as wide as the blocker");
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 0)["revealRadius"] = 25,
                expected: "portals.0.revealRadius, value 25, must equal reveal.radiusUnits, which is 24");
    }

    /// <summary>The assault numbers come from DT-15, and the copies in DT-07 must be the same.</summary>
    [Fact]
    public void CampaignAssault_Numbers_ComeFromOneTable()
    {
        AssaultSettings assault = RunDefinitions.Default.Campaign.Assault;
        (assault.Price, assault.SquadSize, assault.PreferredMelee, assault.PreferredArchers).ShouldBe(
                expected: (25, 8, 4, 4));
        (assault.InsideWall, assault.InteractionRange, assault.ThreatEngagement, assault.ArcherFiring,
                assault.RebalanceInterval).ShouldBe(expected: (5000L, 3000L, 15000L, 16000L, 20000m));
        (string field, string army, int packaged)[] shared =
        [
            ("price", "assaultPrice", 25), ("squadSize", "squadSize", 8), ("preferredMelee", "preferredMelee", 4),
            ("preferredArchers", "preferredArchers", 4), ("locationInsideWallUnits", "rallyInsideWallUnits", 5),
            ("threatEngagementUnits", "threatEngagementUnits", 15), ("archerFiringUnits", "archerFiringUnits", 16),
            ("rebalanceSeconds", "rebalanceIntervalSeconds", 20), ("simultaneousPerSide", "simultaneousPerSide", 1),
            ("recallPrice", "recallPrice", 0),
        ];
        foreach ((string field, string army, int packaged) in shared)
        {
            string expected = $"rally.{field}, value {packaged}, must equal content/config/jobs.json army.{army}, "
                    + "which is ";
            Refused(path: JobsPath, edit: root => Part(root: root, field: "army")[army] = packaged + 1,
                    expected: $"{expected}{packaged + 1}", reported: PortalsPath);
            Refused(path: JobsPath, edit: root => Part(root: root, field: "army").Remove(propertyName: army),
                    expected: expected + "no number", reported: PortalsPath);
        }

        Refused(path: JobsPath, edit: root => root.Remove(propertyName: "army"), expected:
                "army, value missing, must be an object");
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "rally")["preferredMelee"] = 5,
                expected: "rally.squadSize, value 8, must be preferredMelee plus preferredArchers, which is 9");
    }

    /// <summary>The limits of defenders, the warnings and the old source rules are refused by name.</summary>
    [Fact]
    public void CampaignPortals_RetiredRules_AreRefusedWithReason()
    {
        Refused(path: PortalsPath, edit: root => Row(root: root, field: "profiles", index: 1)["activeDefenderCap"] =
                60, expected: "profiles.1.activeDefenderCap, value 60, the field is retired: "
                        + "living defenders have no limit");
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "defense")["warningSeconds"] = 2,
                expected: "defense.warningSeconds, value 2, the field is retired: the delay is silent, "
                        + "use delaySeconds");
        string warning = ", the field is retired: a retaliation wave starts without a warning";
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "retaliation")["warningTo"] = "all-players",
                expected: "retaliation.warningTo, value \"all-players\"" + warning);
        Refused(path: PortalsPath, edit: root => Part(root: root, field: "retaliation")["warningSeconds"] = 10,
                expected: "retaliation.warningSeconds, value 10" + warning);
        foreach (string source in _oldSources)
        {
            Refused(path: PortalsPath, edit: root => Part(root: root, field: "retaliation")["sources"] = source,
                    expected: "retaliation.sources, value \"" + source + "\"" + RetiredSource);
            Refused(path: PortalsPath, edit: root => Part(root: root, field: "regular")["source"] = source,
                    expected: "regular.source, value \"" + source + "\"" + RetiredSource);
        }

        Refused(path: PortalsPath, edit: root => Part(root: root, field: "retaliation")["sources"] = "random-portal",
                expected: "retaliation.sources, value \"random-portal\", must be "
                        + "\"nearest-surviving-portal-of-each-side\"");
    }

    /// <summary>The five qualities hold the values of the specification.</summary>
    [Fact]
    public void CampaignLoot_FiveQualities_HoldTheTableValues()
    {
        ZombieLootSettings loot = RunDefinitions.Default.Campaign.Loot;
        loot.Qualities.Values.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => string.Join(separator: '|', row.Id, row.Money.lowest, row.Money.highest,
                        string.Join(separator: ',', values: row.WeaponWeights.Weights), row.BodyArmorPercent,
                        row.PlatedSharePercent, row.HelmetPercent, row.BackpackPercent, row.MinimumConditionPercent,
                        row.CoatSharePercent, row.FieldBackpackSharePercent, row.SecondMeleePercent)).ShouldBe(expected:
                [
                    "Q0|1|3|55,25,15,0,0,5|5|0|0|10|60|0|0|0", "Q1|2|5|40,25,20,8,2,5|15|10|5|15|65|10|0|0",
                    "Q2|3|7|25,20,20,15,10,10|30|30|10|20|70|25|25|5",
                    "Q3|4|9|20,15,15,20,15,15|45|60|20|25|80|40|50|10",
                    "Q4|5|12|15,10,10,25,20,20|55|80|25|30|90|50|75|15",
                ]);
        (loot.MoneyItem, loot.TrousersItem, loot.ArrowsItem, loot.BowItem, loot.HelmetItem).ShouldBe(
                expected: ("IT-01", "IT-12", "IT-02", "IT-07", "IT-18"));
        loot.WeaponPool.ShouldBe(expected: ["fists", "IT-04", "IT-03", "IT-05", "IT-06", "IT-07"]);
        loot.ArmorPool.ShouldBe(expected: ["IT-19", "IT-20"]);
        loot.FoodPool.ShouldBe(expected: ["IT-08", "IT-09", "IT-10"]);
        loot.Backpacks.ShouldBe(expected: ["IT-23", "IT-24"]);
        (loot.ArcherArrows, loot.BowArrows, loot.HandArrows).ShouldBe(expected: ((24, 48), (15, 30), 30));
    }

    /// <summary>The eleven optional rolls hold chance, amount, items and weights.</summary>
    [Fact]
    public void CampaignLoot_OptionalRolls_HoldChanceAmountAndItems()
    {
        ImmutableDictionary<string, LootRoll> rolls = RunDefinitions.Default.Campaign.Loot.Optional;
        rolls.ShouldAllBe(elementPredicate: pair => pair.Key == pair.Value.Id);
        rolls.Values.Select(selector: roll => string.Join(separator: '|', roll.Id, roll.Percent, roll.Lowest,
                roll.Highest, string.Join(separator: ',', values: roll.Items),
                string.Join(separator: ',', values: roll.Weights))).ShouldBe(ignoreOrder: true, expected:
                [
                    "arrows|35|8|20|IT-02|", "food|25|1|2|IT-08,IT-09,IT-10|1,1,1", "pouch|10|1|1|IT-22|",
                    "spare-weapon|10|1|1|IT-04,IT-03,IT-05,IT-06,IT-07|", "spare-armor|5|1|1|IT-19,IT-20|",
                    "shirt-or-coat|70|1|1|IT-11,IT-13|", "boots|30|1|1|IT-17|", "cap|10|1|1|IT-14|",
                    "gloves|10|1|1|IT-16|", "face|10|1|1|IT-15|", "belt|15|1|1|IT-21|",
                ]);
    }

    /// <summary>A guaranteed item without a place on an empty body stops the run and names the guarantee.</summary>
    [Fact]
    public void CampaignLoot_MandatoryItemsWithoutRoom_AreRefused()
    {
        string full = ", does not fit an empty body: ";
        Edited(edits: [(LootPath, root => Guarantee(root: root, field: "archer")["arrows"] = new JsonArray(24, 60)),
            (ZombiesPath, root => Row(root: root, field: "archetypes", index: 5)["guarantee"] =
                    "usable-bow-and-24-60-arrows")]).Campaign.Loot.ArcherArrows.ShouldBe(expected: (24, 60));
        Refused(path: LootPath, edit: root => Guarantee(root: root, field: "archer")["arrows"] =
                new JsonArray(24, 61), expected: "guarantees.archer.arrows, value 61" + full
                        + "archer with quality Q0");
        Refused(path: LootPath, edit: root => Guarantee(root: root, field: "archer")["arrows"] =
                new JsonArray(24, 200), expected: "guarantees.archer.arrows, value 200" + full
                        + "archer with quality Q0");
        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 4)["money"] =
                new JsonArray(5, 1001), expected: "guarantees.archer.arrows, value 48" + full
                        + "archer with quality Q4");
        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 4)["money"] =
                new JsonArray(5, 2001), expected: "qualities.4.money, value 2001" + full
                        + "shambler with quality Q4");
        Refused(path: LootPath, edit: root => Guarantee(root: root, field: "incidentalBow")["arrows"] =
                new JsonArray(15, 31), expected: "guarantees.incidentalBow.arrows, value 31" + full
                        + "a bow user, whose hand holds 30");
        Refused(path: LootPath, edit: root => Guarantee(root: root, field: "armored")["armorItemRefs"] =
                new JsonArray("IT-19", "IT-18"), expected: "guarantees.armored.armorItemRefs, value "
                        + "[\"IT-19\",\"IT-18\"]" + full + "IT-18 is no body armor of content/config/items.json");
    }

    /// <summary>A bad amount, an item of the wrong kind and an unknown quality name field, value and reason.</summary>
    [Fact]
    public void CampaignLoot_BadValues_NameFieldValueAndReason()
    {
        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 1)["money"] =
                new JsonArray(5, 2), expected: "qualities.1.money, value [5,2], "
                        + "must be the lowest and the highest amount, from 1 to 10000");
        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 1)["helmetPercent"] = 101,
                expected: "qualities.1.helmetPercent, value 101, must be a whole number from 0 to 100");
        Refused(path: LootPath, edit: root => Row(root: root, field: "qualities", index: 1)["qualityId"] = "Q0",
                expected: "qualities.qualityId, value Q0, must be a different text in each row");
        Refused(path: LootPath, edit: root => root["armorPool"] = new JsonArray("IT-19", "IT-99"),
                expected: "armorPool, value [\"IT-19\",\"IT-99\"], must name two body armors of "
                        + "content/config/items.json");
        Refused(path: LootPath, edit: root => root["weaponPool"] = new JsonArray("fists", "IT-08"),
                expected: "weaponPool, value [\"fists\",\"IT-08\"], must hold fists and weapons of "
                        + "content/config/combat.json");
        Refused(path: LootPath, edit: root => Part(root: root, field: "generation")["clothingItemRef"] = "IT-11",
                expected: "generation.clothingItemRef, value \"IT-11\", must be trousers with pockets of "
                        + "content/config/items.json");
        Refused(path: LootPath, edit: root => Guarantee(root: root, field: "archer")["weaponItemRef"] = "IT-06",
                expected: "guarantees.archer.weaponItemRef, value \"IT-06\", must be a bow of "
                        + "content/config/combat.json");
        Refused(path: LootPath, edit: root => Row(root: root, field: "optional", index: 6)["itemRefs"] =
                new JsonArray("IT-14"), expected: "optional.6.itemRefs, value [\"IT-14\"], must name one item for "
                        + "boots of content/config/items.json");
        Refused(path: LootPath, edit: root => Row(root: root, field: "optional", index: 0)["quantity"] =
                new JsonArray(8, 31), expected: "optional.0.quantity, value [8,31], must be at most one stack, "
                        + "which holds 30");
        Refused(path: LootPath, edit: root => Row(root: root, field: "optional", index: 1)["weights"] =
                new JsonArray(0, 0, 0), expected: "optional.1.weights, value [0,0,0], must hold 3 whole weights, "
                        + "at least one above 0");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 3)["qualityRef"] = "Q9",
                expected: "stages.3.qualityRef, value \"Q9\", must be a quality of content/config/zombie-loot.json");
    }

    /// <summary>The game reads seventeen files, and each fits the limit of one document.</summary>
    [Fact]
    public void CampaignTables_AllSeventeenDocuments_FitTheLimit()
    {
        (ImmutableArray<string> paths, int maximumBytes) = FoundationSession.RequiredRunResources;
        paths.Length.ShouldBe(expected: 17);
        paths.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 17);
        maximumBytes.ShouldBe(expected: 65536);
        foreach (string path in paths)
        {
            ReadFixture(path: path, limit: maximumBytes).Length.ShouldBeGreaterThan(expected: 0);
            InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                    read: (candidate, limit) => StringComparer.Ordinal.Equals(x: candidate, y: path)
                            ? null : ReadFixture(path: candidate, limit: limit)));
            error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + path + ": bytes");
        }
    }

    /// <summary>
    /// A saved run holds waves of at most 1000 zombies, so no table may ask for a larger one. The next wave of the
    /// highest accepted size stays restorable.
    /// </summary>
    [Fact]
    public void CampaignCounts_AboveTheSavedLimit_AreRefused()
    {
        const string Reason = ", value 1001, must be at most 1000, the largest wave that a saved run can hold";
        foreach (string field in new[] { "regularPerPortal", "retaliationPerPortal" })
        {
            Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 4)[field] = 1001,
                    expected: "stages.4." + field + Reason);
        }

        Refused(path: PortalsPath, edit: root => Row(root: root, field: "profiles", index: 2)["defenders"] = 1001,
                expected: "profiles.2.defenders" + Reason);
        Load(path: PortalsPath, edit: root => Row(root: root, field: "profiles", index: 2)["defenders"] = 1000)
                .Campaign.Portals.Profiles["left.portal.3"].Defenders.ShouldBe(expected: 1000);
        Load(path: ProgressionPath, edit: root => Stage(root: root, index: 0)["retaliationPerPortal"] = 1000)
                .Campaign.Progression.Stages[0].Retaliation.ShouldBe(expected: 1000);
        RunDefinitions largest = Load(path: ProgressionPath, edit: root => Stage(root: root, index: 0)[
                "regularPerPortal"] = 1000);
        RunPublication dusk = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(
                root: ReleaseQueueTests.Start(at: RegularWaveTests.Dusk - 1)), definitions: largest),
                now: RegularWaveTests.Dusk);
        ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: dusk), definitions: largest).Campaign.Waves
                .Select(selector: wave => wave.Inputs.Count).ShouldBe(expected: [1000, 1000]);
    }

    /// <summary>
    /// A saved run refuses a hit above 10000, so the strongest weapon may not pass that number with the factor of any
    /// archetype. The highest product is accepted.
    /// </summary>
    [Fact]
    public void CampaignZombies_WeaponDamageAboveTheSavedLimit_IsRefused()
    {
        static void Strong(JsonObject root)
        {
            Row(root: root, field: "attacks", index: 1)["damage"] = 1000;
        }

        Edited(edits: [(CombatPath, Strong), (ZombiesPath, root =>
                Row(root: root, field: "archetypes", index: 6)["weaponDamageMultiplier"] = 10)])
                .Campaign.Zombies.Archetypes["bloater"].WeaponFactor.ShouldBe(expected: 10);
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => Edited(edits:
                [(CombatPath, Strong), (ZombiesPath, root =>
                        Row(root: root, field: "archetypes", index: 6)["weaponDamageMultiplier"] = 10.001)]));
        error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + ZombiesPath + ": archetypes.6."
                + "weaponDamageMultiplier, value 10.001, gives the strongest weapon of content/config/combat.json more "
                + "than 10000 damage, which a saved run cannot hold");
    }

    /// <summary>
    /// E054: a wave of day 3 that starts after the dawn of day 4 keeps the count, weights and quality of its trigger,
    /// also when the table changed before a restore. The next nightfall reads the row of day 4. A quality that the
    /// table no longer has is no fault: the zombies get the closest one. Other weapons change only where they stop.
    /// </summary>
    [Fact]
    public void Phase08_E054_QueuedWaveKeepsItsInputs()
    {
        const long Dawn = 2_700_000;
        const long Dusk = 3_300_000;
        RunPublication start = ReleaseQueueTests.Settle(root: ReleaseQueueTests.With(
                root: ReleaseQueueTests.Start(at: Dawn - 10_000), waves:
                [
                    ReleaseQueueTests.Wave(kind: WaveKind.Defense, trigger: 1, count: 6, window: 20_000,
                            at: Dawn - 10_000),
                    ReleaseQueueTests.Wave(kind: WaveKind.Retaliation, trigger: 2, count: 6, window: 60_000,
                            at: Dawn - 8000),
                ]), now: Dawn - 5000);
        byte[] captured = ReleaseQueueTests.Bytes(root: start);
        RunPublication control = ReleaseQueueTests.Settle(root: start, now: Dawn + 80_000);
        RunDefinitions changed = Load(path: ProgressionPath, edit: root =>
        {
            Stage(root: root, index: 0)["variantWeights"] = new JsonArray(0, 0, 100, 0, 0, 0, 0);
            Stage(root: root, index: 0)["regularPerPortal"] = 9;
            Stage(root: root, index: 0)["retaliationPerPortal"] = 11;
        });
        RunDefinitions reduced = Edited(edits:
        [
            (LootPath, root => Rows(root: root, field: "qualities").RemoveAt(index: 0)),
            (ProgressionPath, root => Stage(root: root, index: 0)["qualityRef"] = "Q1"),
        ]);
        foreach ((RunDefinitions table, string quality) in new[] { (changed, "Q0"), (reduced, "Q1") })
        {
            RunPublication run = ReleaseQueueTests.Restored(data: captured, definitions: table);
            ReleaseQueueTests.Bytes(root: run).ShouldBe(expected: captured);
            run = ReleaseQueueTests.Settle(root: run, now: Dawn + 15_000);
            CampaignWave wave = run.Campaign.Waves.ShouldHaveSingleItem();
            (wave.Id, wave.StartedAt).ShouldBe(expected: (ReleaseQueueTests.Retaliation, Dawn + 10_000));
            (wave.Inputs.Stage, wave.Inputs.Count, wave.Inputs.Quality).ShouldBe(expected: (0, 6, "Q0"));
            wave.Inputs.Weights.ShouldBe(expected: [75, 20, 0, 0, 0, 5, 0]);
            run = ReleaseQueueTests.Settle(root: run, now: Dawn + 80_000);
            if (quality is "Q0")
            {
                run.Campaign.Zombies.ShouldBe(expected: control.Campaign.Zombies);
            }
            else
            {
                SameButStops(run: run, control: control);
            }

            Rolls(run: run, wave: ReleaseQueueTests.Retaliation, count: 6, quality: quality,
                    weights: Packaged.Stages[0].Weights);
            run.Population.Survivors.ShouldBe(expected: control.Population.Survivors);
            RunInventoryRules.IsValid(inventory: run.Inventory, definitions: table, population: run.Population)
                    .ShouldBeTrue();
            if (quality is "Q0")
            {
                ReleaseQueueTests.Same(first: run, second: control);
            }
        }

        foreach (CampaignWave wave in ReleaseQueueTests.Settle(root: control, now: Dusk).Campaign.Waves)
        {
            (wave.TriggeredAt, wave.Inputs.Stage, wave.Inputs.Count, wave.Inputs.Quality).ShouldBe(
                    expected: (Dusk, 1, 12, "Q1"));
            wave.Inputs.Weights.ShouldBe(expected: [55, 20, 5, 5, 5, 8, 2]);
        }
    }

    /// <summary>
    /// AC-17: an added or edited row changes no zombie, item or wave that exists, also none that a queued wave still
    /// has to send. From its first nightfall on, the new waves have the new values, and only those.
    /// </summary>
    [Fact]
    public void Stages_AddedAndEditedRows_ChangeFutureWavesOnly()
    {
        const long Capture = 13_230_000;
        const long Dusk = 14_100_000;
        RunPublication start = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Capture - 30_001),
                now: Capture - 30_000);
        start = ReleaseQueueTests.With(root: start, waves:
        [
            .. start.Campaign.Waves, ReleaseQueueTests.Wave(kind: WaveKind.Retaliation, trigger: 3, count: 32,
                    window: 60_000, ready: 29_000, at: Capture - 30_000),
        ]);
        start = ReleaseQueueTests.Settle(root: start, now: Capture);
        start.Campaign.Waves.Select(selector: wave => (wave.Inputs.Count, wave.Released)).ShouldBe(expected:
                [(50, 17), (50, 17), (32, 0)]);
        byte[] captured = ReleaseQueueTests.Bytes(root: start);
        RunPublication control = ReleaseQueueTests.Settle(root: start, now: Dusk - 1);
        control.Campaign.LastZombie.ShouldBe(expected: 132);
        ImmutableArray<int> packaged = Packaged.Stages[4].Weights.Weights;
        ImmutableArray<int> mixed = [10, 10, 10, 10, 10, 10, 40];
        foreach ((Action<JsonObject> edit, int stage, int count, ImmutableArray<int> weights, string quality) in
                new (Action<JsonObject>, int, int, ImmutableArray<int>, string)[]
                {
                    (AddSixth, 5, 60, mixed, "Q4"),
                    (root => Stage(root: root, index: 4)["regularPerPortal"] = 44, 4, 44, packaged, "Q4"),
                    (root => Stage(root: root, index: 4)["variantWeights"] = Weights(values: mixed), 4, 50, mixed,
                        "Q4"),
                    (root => Stage(root: root, index: 4)["qualityRef"] = "Q3", 4, 50, packaged, "Q3"),
                })
        {
            RunDefinitions table = Load(path: ProgressionPath, edit: edit);
            RunPublication run = ReleaseQueueTests.Restored(data: captured, definitions: table);
            ReleaseQueueTests.Bytes(root: run).ShouldBe(expected: captured);
            foreach (long now in new[] { Capture + 60_000, 13_500_000, Dusk - 1 })
            {
                run = ReleaseQueueTests.Settle(root: run, now: now);
            }

            ReleaseQueueTests.Same(first: run, second: control);
            run = ReleaseQueueTests.Settle(root: run, now: Dusk);
            run.Campaign.Waves.Select(selector: wave => (wave.TriggeredAt, wave.Inputs.Stage, wave.Inputs.Count,
                    wave.Inputs.WindowMs, wave.Inputs.Quality, Numbers(weights: wave.Inputs.Weights))).ShouldBe(
                            expected: Enumerable.Repeat(element: (Dusk, stage, count, 90_000L, quality,
                                    Numbers(weights: weights)), count: 2));
            run = ReleaseQueueTests.Settle(root: run, now: Dusk + 90_000);
            run.Campaign.Waves.ShouldBeEmpty();
            foreach (string source in new[] { "left.portal.1", "right.portal.1" })
            {
                Rolls(run: run, wave: "wave.regular.16." + source, count: count, quality: quality,
                        weights: new WeightTable(weights: weights));
            }
        }
    }

    /// <summary>
    /// E057: a guest that still holds the world of day 3 sends progression data of its own while the host reaches day 4
    /// and a portal falls. Whether its packets come before or after the event, the waves are those of a host without a
    /// guest and follow the table, and the guest shows the new stage.
    /// </summary>
    [Fact]
    public void Phase08_E057_StaleGuestProgression_HostDataDecides()
    {
        string alone = Raced(joined: false, early: false);
        alone.ShouldBe(expected: "wave.retaliation.right.portal.1.left.portal.1|1|10|60000|55,20,5,5,5,8,2|Q1;"
                + "wave.retaliation.right.portal.1.right.portal.2|1|10|60000|55,20,5,5,5,8,2|Q1");
        Raced(joined: true, early: true).ShouldBe(expected: alone);
        Raced(joined: true, early: false).ShouldBe(expected: alone);
    }

    /// <summary>Reads the packaged content with a sixth row in the stage table, from day 16 on.</summary>
    internal static byte[]? WithSixthStage(string path, int limit)
    {
        byte[] bytes = SurvivorsLoadTests.Resource(path: path, limit: limit);
        if (path is not ProgressionPath)
        {
            return bytes;
        }

        JsonObject root = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull().AsObject();
        AddSixth(root: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private const string RunPath = "content/config/run.json";
    private const string LootPath = "content/config/zombie-loot.json";
    private const string CombatPath = "content/config/combat.json";
    private const string JobsPath = "content/config/jobs.json";
    private const string MapPath = "content/config/map-sites.json";
    private const string ZombiesPath = "content/config/zombies.json";
    private const string PortalsPath = "content/config/portals-assaults.json";
    private const string TimePath = "content/config/time.json";
    private const string ProgressionPath = "content/config/zombie-progression.json";
    private const string RetiredSource = ", the rule is retired: only the nearest surviving portal of each side sends "
            + "a wave, use \"nearest-surviving-portal-of-each-side\"";
    private static readonly string[] _oldSources = ["each-surviving-portal", "every-surviving-portal"];
    private static ProgressionSettings Packaged => RunDefinitions.Default.Campaign.Progression;

    private static void Swap(JsonObject root)
    {
        JsonArray stages = Rows(root: root, field: "stages");
        JsonNode second = stages[1].ShouldNotBeNull();
        stages.RemoveAt(index: 1);
        stages.Insert(index: 2, item: second);
    }

    private static void AddStages(JsonObject root, int count)
    {
        JsonArray stages = Rows(root: root, field: "stages");
        for (int added = 0; added < count; added++)
        {
            int index = stages.Count;
            JsonObject last = Stage(root: root, index: index - 1);
            JsonObject next = last.DeepClone().AsObject();
            last["days"] = Days(first: 1 + (index - 1) * 3, last: index * 3);
            next["stageId"] = index;
            next["days"] = Days(first: 1 + index * 3, last: "onward");
            stages.Add(item: next);
        }
    }

    /// <summary>Ends the last packaged row with day 15 and adds a larger one with other weights.</summary>
    private static void AddSixth(JsonObject root)
    {
        AddStages(root: root, count: 1);
        Stage(root: root, index: 5)["regularPerPortal"] = 60;
        Stage(root: root, index: 5)["variantWeights"] = Weights(values: [10, 10, 10, 10, 10, 10, 40]);
    }

    private static JsonArray Weights(ImmutableArray<int> values)
    {
        return new JsonArray(items: [.. values.Select(selector: value => JsonValue.Create(value: value))]);
    }

    private static string Numbers(ImmutableArray<int> weights)
    {
        return string.Join(separator: ',', values: weights);
    }

    /// <summary>
    /// Asserts that a wave sent its count, each zombie with the type of its first roll, and with the money and the
    /// conditions of the quality.
    /// </summary>
    private static void Rolls(RunPublication run, string wave, int count, WeightTable weights, string quality)
    {
        ZombieRecord[] records = [.. run.Campaign.Zombies.Where(predicate: row => StringComparer.Ordinal.Equals(
                x: row.WaveId, y: wave))];
        records.Length.ShouldBe(expected: count);
        QualitySettings row = run.Definitions.Campaign.Loot.Qualities[quality];
        foreach ((int index, ZombieRecord record) in records.Index())
        {
            run.Population.Survivors.Single(predicate: body => StringComparer.Ordinal.Equals(x: body.Id,
                    y: record.Id)).Role.ShouldBe(expected: RegularWaveTests.Drawn(root: run, record: record,
                            index: index, weights: weights, quality: quality));
            ImmutableArray<InventoryItem> items = run.Inventory.CarriedBy(survivorId: record.Id);
            items.Where(predicate: item => item.DefinitionId is "IT-01").Sum(selector: item => item.Quantity)
                    .ShouldBeInRange(from: row.Money.lowest, to: row.Money.highest);
            foreach (InventoryItem item in items.Where(predicate: item => item.Condition is not null))
            {
                decimal highest = run.Definitions.Items[item.DefinitionId].MaximumCondition.ShouldNotBeNull();
                item.Condition.ShouldNotBeNull().ShouldBeInRange(from: highest * row.MinimumConditionPercent / 100,
                        to: highest);
            }
        }
    }

    /// <summary>
    /// Asserts that two runs have the same zombie records except for the stop positions, and that each attacking zombie
    /// of the first run walks to the main building and stops where its own hands reach the near side of it: the
    /// shortest reach of the melee weapons that it holds, or that of its fists. A zombie that was out before the dawn
    /// walks to exactly its portal, whatever it holds. Both kinds occur.
    /// </summary>
    private static void SameButStops(RunPublication run, RunPublication control)
    {
        run.Campaign.Zombies.Select(selector: row => row with { StopX = null }).ShouldBe(expected:
                control.Campaign.Zombies.Select(selector: row => row with { StopX = null }));
        long main = run.World.MainBuilding.X;
        run.Campaign.Zombies.Select(selector: row => row.Mode).Distinct().Count().ShouldBe(expected: 2);
        foreach (ZombieRecord record in run.Campaign.Zombies)
        {
            if (record.Mode == ZombieMode.Retreat)
            {
                long home = run.Camp.Territory.Portals.Single(predicate: portal => StringComparer.Ordinal.Equals(
                        x: portal.Id, y: record.DestinationId)).X;
                (record.TargetId, Math.Abs(value: record.Direction)).ShouldBe(expected: (null, 1));
                (run.World.Origin.X + record.StopX).ShouldBe(expected: home);
                continue;
            }

            InventoryItem?[] hands =
            [
                run.Inventory.Equipped(survivorId: record.Id, slot: "left-hand"),
                run.Inventory.Equipped(survivorId: record.Id, slot: "right-hand"),
            ];
            decimal reach = hands.Where(predicate: item => item is { Condition: > 0 }).Select(selector: item =>
                    run.Definitions.Combat.Weapons.GetValueOrDefault(key: item.ShouldNotBeNull().DefinitionId)?.Reach)
                    .Min() ?? 1100;
            (record.TargetId, Math.Abs(value: record.Direction)).ShouldBe(expected: (RunCampSites.MainId, 1));
            (run.World.Origin.X + record.StopX).ShouldBe(expected: main - record.Direction * (250 + reach));
        }
    }

    private static JsonArray Days(int first, JsonNode last)
    {
        return new JsonArray(first, last);
    }

    private static JsonArray Rows(JsonObject root, string field)
    {
        return root[field].ShouldNotBeNull().AsArray();
    }

    private static JsonObject Part(JsonObject root, string field)
    {
        return root[field].ShouldNotBeNull().AsObject();
    }

    private static JsonObject Guarantee(JsonObject root, string field)
    {
        return Part(root: Part(root: root, field: "guarantees"), field: field);
    }

    private static JsonObject Stage(JsonObject root, int index)
    {
        return Row(root: root, field: "stages", index: index);
    }

    private static JsonObject Row(JsonObject root, string field, int index)
    {
        return Rows(root: root, field: field)[index].ShouldNotBeNull().AsObject();
    }

    private static ImmutableArray<string> Describe(ProgressionSettings progression)
    {
        return [.. progression.Stages.Select(selector: stage => string.Join(separator: '|', stage.Index, stage.Regular,
                stage.Retaliation, stage.Quality, string.Join(separator: ',', values: stage.Weights.Weights)))];
    }

    private static int[] PickShares(WeightTable table)
    {
        int[] shares = new int[table.Weights.Length];
        for (int roll = 0; roll < 100; roll++)
        {
            shares[table.Pick(roll: roll)]++;
        }

        return shares;
    }

    /// <summary>
    /// Lets a host come from day 3 to day 4 and lose a portal, with the packets of a guest before or after that event,
    /// and gives every value of its waves.
    /// </summary>
    private static string Raced(bool joined, bool early)
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationCoordinator? guest = joined ? room.Join(sender: 2) : null;
        ZombieRetreatTests.SetClock(session: host, at: (3 * 900_000) - 1);
        byte[][] stale = guest is null ? [] : Stale(room: room, guest: guest);
        if (early)
        {
            Send(room: room, packets: stale);
        }

        room.Host.Update(elapsedMilliseconds: 1);
        CampVictoryTests.Destroy(session: host, portal: "right.portal.1", id: "survivor-06");
        if (!early)
        {
            Send(room: room, packets: stale);
        }

        if (guest is not null)
        {
            long rejected = room.Host.RejectedPackets;
            room.Host.PendingPublication = true;
            room.Exchange(sender: 2, guest: guest);
            (room.Host.RejectedPackets - rejected).ShouldBe(expected: early ? 0 : 4);
            ShownStage(guest: guest).ShouldBe(expected: 1);
        }

        return string.Join(separator: ';', values: CampSeamTests.Root(session: host).Campaign.Waves.Select(
                selector: wave => FormattableString.Invariant(
                        formattable: $"{wave.Id}|{wave.Inputs.Stage}|{wave.Inputs.Count}|{wave.Inputs.WindowMs}|")
                        + Numbers(weights: wave.Inputs.Weights) + "|" + wave.Inputs.Quality));
    }

    /// <summary>
    /// Gives the packets of a guest that shows stage 0. It moves once for real. This action comes with a later number
    /// and with progression data in each part of the message, then the world of the host comes back as it was and under
    /// the name of the guest, and at last the action as it was.
    /// </summary>
    private static byte[][] Stale(SurvivorsPublicationTests.Room room, FoundationCoordinator guest)
    {
        guest.Submit(direction: 1).ShouldBeTrue();
        byte[] action = room.GuestPort(sender: 2).WireSent[^1].Payload;
        room.Host.PendingPublication = true;
        room.Exchange(sender: 2, guest: guest);
        ShownStage(guest: guest).ShouldBe(expected: 0);
        byte[] world = room.History.Last(predicate: packet => FoundationProtocol.Decode(bytes: packet.Payload).Kind is
                "state" or "world-part").Payload;
        JsonObject own = Message(bytes: world);
        foreach (string name in new[] { "PlayerId", "ActorId", "BindingId", "AttemptId" })
        {
            own[name] = Message(bytes: action)[name].ShouldNotBeNull().DeepClone();
        }

        return
        [
            Forged(action: action, number: 1, place: message => message),
            Forged(action: action, number: 2, place: message => message["Game"].ShouldNotBeNull().AsObject()),
            Forged(action: action, number: 3, place: message => message["Game"].ShouldNotBeNull()["Body"]
                    .ShouldNotBeNull().AsObject()),
            world, Encoding.UTF8.GetBytes(s: own.ToJsonString()), action,
        ];
    }

    /// <summary>Writes the progression of the last stage into one part of a later action.</summary>
    private static byte[] Forged(byte[] action, int number, Func<JsonObject, JsonObject> place)
    {
        JsonObject message = Message(bytes: action);
        message["Sequence"] = message["Sequence"].ShouldNotBeNull().GetValue<long>() + number;
        JsonObject part = place(arg: message);
        part["Stage"] = 4;
        part["Waves"] = JsonNode.Parse(json: """
                [{"Id":"wave.regular.4.left.portal.1","Stage":4,"Count":50,"Quality":"Q4"}]
                """);
        return Encoding.UTF8.GetBytes(s: message.ToJsonString());
    }

    private static JsonObject Message(byte[] bytes)
    {
        return JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull().AsObject();
    }

    private static void Send(SurvivorsPublicationTests.Room room, byte[][] packets)
    {
        foreach (byte[] packet in packets)
        {
            room.HostPort.Raw(sender: 2, payload: packet);
        }
    }

    private static int ShownStage(FoundationCoordinator guest)
    {
        return CampaignWorld.Read(readback: guest.ReadRunRender(), binding: guest.BindingId).Stage;
    }

    /// <summary>Loads all tables with one edit of one table, written without spaces.</summary>
    private static RunDefinitions Load(string path, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: ReadFixture(path: path, limit: RunDefinitions
                .MaximumDocumentBytes)).ShouldNotBeNull().AsObject();
        edit(obj: root);
        byte[] bytes = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        return RunDefinitions.Load(read: (candidate, limit) => StringComparer.Ordinal.Equals(x: candidate, y: path)
                ? bytes : ReadFixture(path: candidate, limit: limit));
    }

    /// <summary>Loads the packaged tables with edits in several of them.</summary>
    private static RunDefinitions Edited(params (string path, Action<JsonObject> edit)[] edits)
    {
        return RunDefinitions.Load(read: (candidate, limit) =>
        {
            byte[] bytes = ReadFixture(path: candidate, limit: limit);
            foreach ((_, Action<JsonObject> edit) in edits.Where(predicate: row => StringComparer.Ordinal.Equals(
                    x: row.path, y: candidate)))
            {
                JsonObject root = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull().AsObject();
                edit(obj: root);
                bytes = Encoding.UTF8.GetBytes(s: root.ToJsonString());
            }

            return bytes;
        });
    }

    /// <summary>
    /// Asserts the complete message of a refused table; reported is the table that names the fault, when it differs.
    /// </summary>
    private static void Refused(string path, Action<JsonObject> edit, string expected, string? reported = null)
    {
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => Load(path: path, edit: edit),
                customMessage: expected);
        error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + (reported ?? path) + ": " + expected);
    }

    private static byte[] ReadFixture(string path, int limit)
    {
        using Stream stream = typeof(FoundationSession).Assembly.GetManifestResourceStream(name: path)
                ?? throw new InvalidOperationException(message: path);
        stream.Length.ShouldBeLessThanOrEqualTo(expected: limit);
        byte[] bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(buffer: bytes);
        return bytes;
    }
}
