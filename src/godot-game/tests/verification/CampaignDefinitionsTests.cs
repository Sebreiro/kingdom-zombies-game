using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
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

    private const string RunPath = "content/config/run.json";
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
        return Rows(root: root, field: "stages")[index].ShouldNotBeNull().AsObject();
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

    /// <summary>Asserts the complete message of a refused table.</summary>
    private static void Refused(string path, Action<JsonObject> edit, string expected)
    {
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => Load(path: path, edit: edit),
                customMessage: expected);
        error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + path + ": " + expected);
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
