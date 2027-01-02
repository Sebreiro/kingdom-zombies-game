using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves how the six values of the host get into the files of a run: which fields change together, which values are
/// allowed, and what a host reads about a wrong one.
/// </summary>
[Trait("Tier", "1")]
public sealed class RunSettingsTests
{
    /// <summary>The first night and the free days before it change together, and no other file changes.</summary>
    [Fact]
    public void Apply_StartNight_WritesBothFields()
    {
        RunDocuments shipped = Shipped();
        RunDocuments edited = (RunSettings.From(documents: shipped) with { StartNight = 4 }).Apply(documents: shipped);
        At(documents: edited, path: "firstScheduledNight").ShouldBe(expected: "4");
        At(documents: edited, path: "openingWaveFreeDays").ShouldBe(expected: "3");
        RunDocuments.Paths.Where(predicate: path => !Text(documents: edited, path: path).Equals(
                value: Text(documents: shipped, path: path), comparisonType: StringComparison.Ordinal)).ShouldBe(
                        expected: [TimePath]);
        RunSettings.From(documents: edited).StartNight.ShouldBe(expected: 4);
    }

    /// <summary>Without a change no byte is written again.</summary>
    [Fact]
    public void Apply_NothingChanged_ReturnsTheSameObject()
    {
        RunDocuments shipped = Shipped();
        RunSettings.From(documents: shipped).Apply(documents: shipped).ShouldBeSameAs(expected: shipped);
    }

    /// <summary>
    /// A run with these files plays through four dusks. The waves are those that the campaign itself planned.
    /// </summary>
    [Fact]
    public void FirstWave_StartNight4_IsInNight4()
    {
        RunDocuments shipped = Shipped();
        RunDocuments edited = (RunSettings.From(documents: shipped) with { StartNight = 4 }).Apply(documents: shipped);
        var session = FoundationSession.CreateFromResources(sessionId: "night-4", playerId: "player",
                actorId: "actor", secret: "night-4", read: edited.Bytes);
        for (int night = 1; night <= 4; night++)
        {
            long dusk = (night * 900_000) - 300_000;
            while (CampSeamTests.Root(session: session).ElapsedMilliseconds is var now && now < dusk)
            {
                session.Step(elapsedMilliseconds: Math.Min(val1: dusk - now, val2: 15_000));
            }

            RunPublication root = CampSeamTests.Root(session: session);
            root.Campaign.LastNightDay.ShouldBe(expected: night);
            root.Campaign.Waves.Count(predicate: wave => wave.Kind is WaveKind.Regular).ShouldBe(
                    expected: night < 4 ? 0 : 2, customMessage: "night " + night);
        }
    }

    /// <summary>
    /// Each value takes the smallest and the largest value of its range, and nothing one step outside.
    /// </summary>
    [Fact]
    public void Phase09_E023_EachValue_AcceptsItsEndsAndRefusesOneStepOutside()
    {
        RunDocuments shipped = Shipped();
        foreach ((RunSetting row, decimal[] right, decimal[] wrong) in new (RunSetting, decimal[], decimal[])[]
        {
            (RunSetting.StartNight, [1, 30], [0, 31]), (RunSetting.DayLength, [60, 1800], [30, 1830]),
            (RunSetting.NightLength, [120, 1800], [90, 1830]), (RunSetting.StageDays, [1, 30], [0, 31]),
            (RunSetting.NightWaves, [10, 200, 137], [9, 201]),
            (RunSetting.RetaliationWaves, [10, 200, 137], [9, 201]),
        })
        {
            foreach (decimal value in right)
            {
                RunSettings settings = With(documents: shipped, row: row, value: value);
                settings.Check(documents: shipped).ShouldBeNull(customMessage: row + " " + value);
                var read = RunSettings.From(documents: settings.Apply(documents: shipped));
                read.ShouldBe(expected: settings with { NightWavePercent = 100, RetaliationPercent = 100 });
            }

            foreach (decimal value in wrong)
            {
                RunSettings settings = With(documents: shipped, row: row, value: value);
                (RunSetting setting, DefinitionFault fault) = settings.Check(documents: shipped).ShouldNotBeNull(
                        customMessage: row + " " + value);
                setting.ShouldBe(expected: row);
                bool minutes = row is RunSetting.DayLength or RunSetting.NightLength;
                bool waves = row is RunSetting.NightWaves or RunSetting.RetaliationWaves;
                (fault.File, fault.Field, fault.Reason).ShouldBe(expected: (waves ? "zombie-progression.json"
                        : "time.json", row.ToString(), minutes ? DefinitionReason.Range
                                : DefinitionReason.WholeRange));
                (fault.Minimum * (minutes ? 60 : 1), fault.Maximum * (minutes ? 60 : 1)).ShouldBe(
                        expected: (right[0], right[1]));
                fault.Value.ShouldBe(expected: (value / (minutes ? 60 : 1)).ToString(format: "0.##",
                        provider: CultureInfo.InvariantCulture) + (waves ? "%" : ""));
                DefinitionFault.Of(error: Should.Throw<InvalidDataException>(actual: () => settings.Apply(
                        documents: shipped))).ShouldBe(expected: fault);
            }
        }
    }

    /// <summary>The ranges are those of the session file and stand nowhere in the code.</summary>
    [Fact]
    public void Range_FromTheFile_IsUsed()
    {
        RunDocuments edited = Edited(edits: (RunDocuments.SessionPath, "hostSettings.startNight.maximum", "12"));
        With(documents: edited, row: RunSetting.StartNight, value: 12).Check(documents: edited).ShouldBeNull();
        Fault(documents: edited, row: RunSetting.StartNight, value: 13).Maximum.ShouldBe(expected: 12);
    }

    /// <summary>Minutes have a step. The other values are whole numbers.</summary>
    [Fact]
    public void Step_BetweenTwoSteps_IsRefused()
    {
        RunDocuments shipped = Shipped();
        DefinitionFault day = Fault(documents: shipped, row: RunSetting.DayLength, value: 615);
        (day.Reason, day.Step, day.Value).ShouldBe(expected: (DefinitionReason.Step, 0.5m, "10.25"));
        DefinitionFault night = Fault(documents: shipped, row: RunSetting.StartNight, value: 2.5m);
        (night.Reason, night.Minimum, night.Maximum, night.Value).ShouldBe(
                expected: (DefinitionReason.WholeRange, 1m, 30m, "2.5"));
    }

    /// <summary>The ends of a range are allowed, also when they are no multiple of the step.</summary>
    [Fact]
    public void Step_EndOfTheRange_IsAlwaysAllowed()
    {
        RunDocuments edited = Edited(edits: (RunDocuments.SessionPath, "hostSettings.dayMinutes.step", "0.75"));
        With(documents: edited, row: RunSetting.DayLength, value: 60).Check(documents: edited).ShouldBeNull();
        With(documents: edited, row: RunSetting.DayLength, value: 90).Check(documents: edited).ShouldBeNull();
        Fault(documents: edited, row: RunSetting.DayLength, value: 120).Step.ShouldBe(expected: 0.75m);
    }

    /// <summary>The days of the stages stand in two files that check each other, and all of them follow.</summary>
    [Fact]
    public void Apply_StageDays_WritesEveryEdit()
    {
        RunDocuments shipped = Shipped();
        foreach (int days in new[] { 1, 5, 30 })
        {
            RunDocuments edited = With(documents: shipped, row: RunSetting.StageDays, value: days).Apply(
                    documents: shipped);
            string number = days.ToString(provider: CultureInfo.InvariantCulture);
            At(documents: edited, path: "escalationIntervalDays").ShouldBe(expected: number);
            At(documents: edited, path: "intervalDays", file: StagesPath).ShouldBe(expected: number);
            Enumerable.Range(start: 0, count: 5).Select(selector: stage => At(documents: edited, path: "stages."
                    + stage + ".days", file: StagesPath)).ShouldBe(expected: Enumerable.Range(start: 0, count: 5)
                            .Select(selector: stage => stage < 4 ? $"[{1 + (stage * days)},{(stage + 1) * days}]"
                                    : $"[{1 + (stage * days)},\"onward\"]"));
        }
    }

    /// <summary>All six values at their largest and at their smallest give a set that passes every check.</summary>
    [Fact]
    public void Apply_AllSixTogether_GivesOneValidSet()
    {
        RunDocuments shipped = Shipped();
        foreach (RunSettings settings in new[]
        {
            All(night: 30, day: 1800, dark: 1800, days: 30, percent: 200),
            All(night: 1, day: 60, dark: 120, days: 1, percent: 10),
        })
        {
            settings.Check(documents: shipped).ShouldBeNull();
            var read = RunSettings.From(documents: settings.Apply(documents: shipped));
            read.ShouldBe(expected: settings with { NightWavePercent = 100, RetaliationPercent = 100 });
        }
    }

    /// <summary>The five counts are those of the design page. A half rounds up, and no wave gets empty.</summary>
    [Fact]
    public void Counts_ShippedFiles_MatchTheTable()
    {
        RunDocuments shipped = Shipped();
        foreach ((decimal percent, int[] night, int[] after) in new (decimal, int[], int[])[]
        {
            (10, [1, 1, 2, 4, 5], [1, 1, 2, 2, 3]), (100, [6, 12, 24, 40, 50], [6, 10, 16, 24, 32]),
            (200, [12, 24, 48, 80, 100], [12, 20, 32, 48, 64]),
        })
        {
            RunSettings.Counts(documents: shipped, wave: RunSetting.NightWaves, percent: percent).ShouldBe(
                    expected: night);
            RunSettings.Counts(documents: shipped, wave: RunSetting.RetaliationWaves, percent: percent).ShouldBe(
                    expected: after);
            RunDocuments edited = (RunSettings.From(documents: shipped) with
            {
                NightWavePercent = percent,
                RetaliationPercent = percent,
            }).Apply(documents: shipped);
            Column(documents: edited, field: "regularPerPortal").ShouldBe(expected: night);
            Column(documents: edited, field: "retaliationPerPortal").ShouldBe(expected: after);
        }

        RunDocuments small = Edited(edits:
        [
            (StagesPath, "stages.0.regularPerPortal", "1"), (StagesPath, "stages.1.regularPerPortal", "5"),
            (StagesPath, "stages.2.regularPerPortal", "15"),
        ]);
        RunSettings.Counts(documents: small, wave: RunSetting.NightWaves, percent: 10).Take(count: 3).ShouldBe(
                expected: [1, 1, 2]);
    }

    /// <summary>A percentage changes one count of each stage and nothing else in the file.</summary>
    [Fact]
    public void Apply_Percentage_KeepsEverythingElseOfTheStage()
    {
        RunDocuments shipped = Shipped();
        string edited = Text(documents: With(documents: shipped, row: RunSetting.NightWaves, value: 200).Apply(
                documents: shipped), path: StagesPath);
        ConfigurationMutation.At(json: edited, path: "stages.0.regularPerPortal").ShouldNotBeNull().ToJsonString()
                .ShouldBe(expected: "12");
        for (int stage = 0; stage < 5; stage++)
        {
            string path = "stages." + stage + ".regularPerPortal";
            edited = ConfigurationMutation.With(json: edited, path: path, raw: At(documents: shipped, path: path,
                    file: StagesPath) ?? "");
        }

        edited.ShouldBe(expected: JsonNode.Parse(json: Text(documents: shipped, path: StagesPath))?.ToJsonString());
    }

    /// <summary>
    /// The host's file has a field that nobody knows, with half a character in it. Its row tells that the file is
    /// wrong. Another file with letters from outside of ASCII keeps them and does not grow by them.
    /// </summary>
    [Fact]
    public void Apply_StrangeTextInTheFile_IsNamedOrKept()
    {
        RunDocuments half = Noted(note: "\\uD800");
        DefinitionFault fault = Fault(documents: half, row: RunSetting.StartNight, value: 4);
        (fault.File, fault.Reason).ShouldBe(expected: ("time.json", DefinitionReason.Format));
        string words = string.Concat(values: Enumerable.Repeat(element: "\u0436", count: 10_000));
        RunDocuments foreign = Noted(note: words);
        RunSettings settings = With(documents: foreign, row: RunSetting.StartNight, value: 4);
        settings.Check(documents: foreign).ShouldBeNull();
        Text(documents: settings.Apply(documents: foreign), path: TimePath).ShouldContain(expected: words);
    }

    /// <summary>A file value outside the range stays while nobody touches it, and only then.</summary>
    [Fact]
    public void Apply_UntouchedFileValueOutsideTheRange_Stays()
    {
        RunDocuments edited = Edited(edits: [(TimePath, "daylightSeconds", "50"), (TimePath, "nightSeconds", "100")]);
        RunSettings settings = With(documents: edited, row: RunSetting.StartNight, value: 5);
        settings.Check(documents: edited).ShouldBeNull();
        var read = RunSettings.From(documents: settings.Apply(documents: edited));
        (read.StartNight, read.DaySeconds, read.NightSeconds).ShouldBe(expected: (5m, 50m, 100m));
        (settings with { DaySeconds = 48 }).Check(documents: edited).ShouldNotBeNull().setting.ShouldBe(
                expected: RunSetting.DayLength);
    }

    /// <summary>A count of the file that gets too large names the percentage and the number of zombies.</summary>
    [Fact]
    public void Check_ScaledAboveTheLimit_NamesTheRow()
    {
        RunDocuments edited = Edited(edits: (StagesPath, "stages.4.regularPerPortal", "600"));
        With(documents: edited, row: RunSetting.NightWaves, value: 166).Check(documents: edited).ShouldBeNull();
        (RunSetting setting, DefinitionFault fault) = With(documents: edited, row: RunSetting.NightWaves, value: 167)
                .Check(documents: edited).ShouldNotBeNull();
        (setting, fault.File, fault.Value, fault.Reason, fault.Other, fault.Maximum).ShouldBe(
                expected: (RunSetting.NightWaves, "zombie-progression.json", "167%", DefinitionReason.Scaled, "1002",
                        1000m));
    }

    /// <summary>Of two wrong rows the upper one is named.</summary>
    [Fact]
    public void Check_TwoWrongRows_GivesTheUpperOne()
    {
        RunDocuments shipped = Shipped();
        (RunSettings.From(documents: shipped) with { NightWavePercent = 5, NightSeconds = 1 }).Check(
                documents: shipped).ShouldNotBeNull().setting.ShouldBe(expected: RunSetting.NightLength);
        (RunSettings.From(documents: shipped) with { RetaliationPercent = 5, NightWavePercent = 5 }).Check(
                documents: shipped).ShouldNotBeNull().setting.ShouldBe(expected: RunSetting.NightWaves);
    }

    /// <summary>
    /// A value inside its range can still disagree with another field. The row of the host is named, and the reason
    /// names the field that the host can look up.
    /// </summary>
    [Fact]
    public void Check_DayBelowTheEveningLead_NamesTheDayRow()
    {
        RunDocuments edited = Edited(edits: (TimePath, "eveningLeadSeconds", "90"));
        (RunSetting setting, DefinitionFault fault) = With(documents: edited, row: RunSetting.DayLength, value: 60)
                .Check(documents: edited).ShouldNotBeNull();
        setting.ShouldBe(expected: RunSetting.DayLength);
        fault.ShouldBe(expected: new DefinitionFault(file: "time.json", field: "DayLength", value: "1",
                reason: DefinitionReason.Relation)
        {
            Other = "eveningLeadSeconds",
        });
    }

    /// <summary>
    /// The sum of all waves belongs to the higher percentage, and to the night waves when both are equal.
    /// </summary>
    [Fact]
    public void Check_SumOfAllWaves_NamesTheHigherPercentage()
    {
        RunDocuments edited = Edited(edits:
        [
            (StagesPath, "stages.4.regularPerPortal", "500"), (StagesPath, "stages.4.retaliationPerPortal", "500"),
            (PortalsPath, "profiles.0.defenders", "100"), (PortalsPath, "profiles.1.defenders", "100"),
            (PortalsPath, "profiles.2.defenders", "100"),
        ]);
        foreach ((decimal night, decimal after, RunSetting row) in new[]
        {
            (190m, 200m, RunSetting.RetaliationWaves), (200m, 190m, RunSetting.NightWaves),
            (200m, 200m, RunSetting.NightWaves),
        })
        {
            (RunSetting setting, DefinitionFault fault) = (RunSettings.From(documents: edited) with
            {
                NightWavePercent = night,
                RetaliationPercent = after,
            }).Check(documents: edited).ShouldNotBeNull(customMessage: row.ToString());
            (setting, fault.Reason, fault.Value, fault.File).ShouldBe(expected: (row, DefinitionReason.Relation,
                    "200%", "zombie-progression.json"));
            fault.Other.ShouldBe(expected: "portals-assaults.json: defense.cooldownSeconds");
        }
    }

    internal const string TimePath = "content/config/time.json";


    /// <summary>Gets the files of the game.</summary>
    internal static RunDocuments Shipped()
    {
        return RunDocuments.Read(read: SurvivorsLoadTests.Resource);
    }

    /// <summary>Gets the files of the game with other values, each written as JSON.</summary>
    internal static RunDocuments Edited(params (string path, string field, string raw)[] edits)
    {
        return RunDocuments.Read(read: (path, limit) => Encoding.UTF8.GetBytes(s: edits.Where(predicate: edit =>
                StringComparer.Ordinal.Equals(x: edit.path, y: path)).Aggregate(seed: Encoding.UTF8.GetString(
                        bytes: SurvivorsLoadTests.Resource(path: path, limit: limit)), func: (json, edit) =>
                                ConfigurationMutation.With(json: json, path: edit.field, raw: edit.raw))));
    }

    private const string StagesPath = "content/config/zombie-progression.json";
    private const string PortalsPath = "content/config/portals-assaults.json";

    /// <summary>Gives the files with a field in the first one that no reader knows. Its text stands as it is.</summary>
    private static RunDocuments Noted(string note)
    {
        return RunDocuments.Read(read: (path, limit) =>
        {
            byte[] shipped = SurvivorsLoadTests.Resource(path: path, limit: limit);
            string text = Encoding.UTF8.GetString(bytes: shipped);
            return path is TimePath ? Encoding.UTF8.GetBytes(s: text.Insert(startIndex: text.IndexOf(value: '{') + 1,
                    value: "\"note\": \"" + note + "\",")) : shipped;
        });
    }

    /// <summary>Gives the values of the files with another one in a row, in the unit of the run.</summary>
    private static RunSettings With(RunDocuments documents, RunSetting row, decimal value)
    {
        var own = RunSettings.From(documents: documents);
        return row switch
        {
            RunSetting.StartNight => own with { StartNight = value },
            RunSetting.DayLength => own with { DaySeconds = value },
            RunSetting.NightLength => own with { NightSeconds = value },
            RunSetting.StageDays => own with { StageDays = value },
            RunSetting.NightWaves => own with { NightWavePercent = value },
            _ => own with { RetaliationPercent = value },
        };
    }

    private static DefinitionFault Fault(RunDocuments documents, RunSetting row, decimal value)
    {
        return With(documents: documents, row: row, value: value).Check(documents: documents).ShouldNotBeNull().fault;
    }

    private static RunSettings All(int night, int day, int dark, int days, int percent)
    {
        return new RunSettings
        {
            StartNight = night,
            DaySeconds = day,
            NightSeconds = dark,
            StageDays = days,
            NightWavePercent = percent,
            RetaliationPercent = percent,
        };
    }

    private static int[] Column(RunDocuments documents, string field)
    {
        return [.. Enumerable.Range(start: 0, count: 5).Select(selector: stage => int.Parse(s: At(
                documents: documents, path: "stages." + stage + "." + field, file: StagesPath) ?? "",
                provider: CultureInfo.InvariantCulture))];
    }

    private static string Text(RunDocuments documents, string path)
    {
        return Encoding.UTF8.GetString(bytes: documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes)
                ?? []);
    }

    /// <summary>Gets the value of one field as JSON.</summary>
    private static string? At(RunDocuments documents, string path, string file = TimePath)
    {
        return ConfigurationMutation.At(json: Text(documents: documents, path: file), path: path)?.ToJsonString();
    }
}
