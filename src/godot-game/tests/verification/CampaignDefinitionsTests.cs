using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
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
    }

    /// <summary>E055: over the rolls 0 to 99 every archetype comes up exactly as often as its weight says.</summary>
    [Fact]
    public void Phase08_E055_WeightsOfHundred_PickEveryEntryExactly()
    {
        foreach (StageSettings stage in Packaged.Stages)
        {
            PickShares(table: stage.Weights).ShouldBe(expected: stage.Weights.Weights);
        }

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
                expected: "stages.0.regularPerPortal, value missing, must be a whole number from 1 to 10000");
        Refused(path: ProgressionPath, edit: root => Stage(root: root, index: 0)["retaliationPerPortal"] = -6,
                expected: "stages.0.retaliationPerPortal, value -6, must be a whole number from 1 to 10000");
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
                expected: "projectiles.spit");
        Refused(path: CombatPath, edit: root => Row(root: root, field: "projectiles", index: 1)["targetRangeUnits"] =
                15, expected: "projectiles.spit.targetRangeUnits != attacks.spitter.spit.reachUnits");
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
                new JsonArray(2, 0), expected: "spawnOffset");
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 2)["spawnOffset"] =
                new JsonArray(-40, 0), expected: "spawnOffset");
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 0)["projectileRect"] =
                new JsonArray(-1, -9, 2, 10), expected: "projectileRect");
        Refused(path: MapPath, edit: root => Row(root: root, field: "portals", index: 0)["revealRadius"] = 25,
                expected: "portals.revealRadius != reveal.radiusUnits");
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

        Refused(path: JobsPath, edit: root => root.Remove(propertyName: "army"), expected: "army");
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

    private const string RunPath = "content/config/run.json";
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
