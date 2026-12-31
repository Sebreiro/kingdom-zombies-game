using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Definitions;

namespace KingdomZombies.Core.Content;

/// <summary>Holds the six values that the host chooses for a run. A save keeps them beside the files.</summary>
public sealed record RunSettings
{
    /// <summary>Gets the night of the first scheduled wave.</summary>
    public required decimal StartNight { get; init; }

    /// <summary>Gets the length of the daylight in seconds.</summary>
    public required decimal DaySeconds { get; init; }

    /// <summary>Gets the length of the night in seconds.</summary>
    public required decimal NightSeconds { get; init; }

    /// <summary>Gets the days of one zombie stage.</summary>
    public required decimal StageDays { get; init; }

    /// <summary>Gets the size of the night waves in percent of the table.</summary>
    public required decimal NightWavePercent { get; init; }

    /// <summary>Gets the size of the retaliation waves in percent of the table.</summary>
    public required decimal RetaliationPercent { get; init; }

    /// <summary>Gets the settings of a run that follows its files and changes no wave.</summary>
    public static RunSettings From(RunDocuments documents)
    {
        ArgumentNullException.ThrowIfNull(argument: documents);
        ProgressionSettings progression = documents.Definitions.Campaign.Progression;
        TimeSettings time = documents.Definitions.Camp.Time;
        return new RunSettings
        {
            StartNight = progression.FirstScheduledNight,
            DaySeconds = time.DaylightMilliseconds / 1000,
            NightSeconds = time.NightMilliseconds / 1000,
            StageDays = progression.IntervalDays,
            NightWavePercent = 100,
            RetaliationPercent = 100,
        };
    }

    /// <summary>
    /// Gets the first value that a run cannot have, in the order of the screen, or null. Only a value that differs from
    /// <see cref="From"/> is judged. The ranges are those of the session file, and what a range does not know is judged
    /// by the readers of the files.
    /// </summary>
    public (RunSetting setting, DefinitionFault fault)? Check(RunDocuments documents)
    {
        ArgumentNullException.ThrowIfNull(argument: documents);
        return Judge(documents: documents).wrong;
    }

    /// <summary>
    /// Gets the files of a run with these values. Only a value that differs from <see cref="From"/> is written, and the
    /// edited set passes every check of a new run. Without a difference it is the same object. A wrong value is refused
    /// with the fault of <see cref="Check"/>.
    /// </summary>
    public RunDocuments Apply(RunDocuments documents)
    {
        ArgumentNullException.ThrowIfNull(argument: documents);
        (RunDocuments edited, (RunSetting setting, DefinitionFault fault)? wrong) = Judge(documents: documents);
        return wrong is { } row ? throw row.fault.ToException() : edited;
    }

    /// <summary>Gets the zombies per portal of each stage when a wave has this size in percent of the table.</summary>
    public static ImmutableArray<int> Counts(RunDocuments documents, RunSetting wave, decimal percent)
    {
        ArgumentNullException.ThrowIfNull(argument: documents);
        return [.. documents.Definitions.Campaign.Progression.Stages.Select(selector: stage => Scale(
                count: wave is RunSetting.NightWaves ? stage.Regular : stage.Retaliation, percent: percent))];
    }

    private const string TimePath = "content/config/time.json";
    private const string StagesPath = "content/config/zombie-progression.json";
    private const int SecondsPerMinute = 60;

    /// <summary>The fields that each value changes.</summary>
    private static readonly ImmutableArray<(RunSetting setting, string[] fields)> _fields =
    [
        (RunSetting.StartNight, ["firstScheduledNight", "openingWaveFreeDays"]),
        (RunSetting.DayLength, ["daylightSeconds"]), (RunSetting.NightLength, ["nightSeconds"]),
        (RunSetting.StageDays, ["escalationIntervalDays", "intervalDays", "days"]),
        (RunSetting.NightWaves, ["regularPerPortal"]), (RunSetting.RetaliationWaves, ["retaliationPerPortal"]),
    ];

    private static bool IsWave(RunSetting setting)
    {
        return setting is RunSetting.NightWaves or RunSetting.RetaliationWaves;
    }

    /// <summary>Rounds a half up. A count of at least one stays at least one.</summary>
    private static int Scale(int count, decimal percent)
    {
        return decimal.ToInt32(d: Math.Max(val1: 1, val2: decimal.Floor(d: ((count * percent) + 50) / 100)));
    }

    /// <summary>Writes the first and the last day of a stage. The last stage stays open.</summary>
    private static JsonArray Days(int stage, int days, bool last)
    {
        return [1 + (stage * days), last ? "onward" : (stage + 1) * days];
    }

    private static JsonObject Open(RunDocuments documents, string path)
    {
        return JsonNode.Parse(utf8Json: documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes))
                as JsonObject ?? throw new InvalidDataException(message: "RUN_SETTING_FILE " + path);
    }

    /// <summary>Tells whether a value of the screen changes the field at the path of a fault.</summary>
    private static bool Changes(RunSetting setting, string? path)
    {
        return path?.Split(separator: ['.', ' ']).Intersect(second: _fields.First(predicate: row =>
                row.setting == setting).fields, comparer: StringComparer.Ordinal).Any() == true;
    }

    /// <summary>
    /// Judges a value by its range alone. Both ends of the range are allowed, also when they are no multiple of the
    /// step. A typed percentage may be any whole number.
    /// </summary>
    private static FaultCause? Miss(RunSetting setting, decimal value, HostRange range)
    {
        bool minutes = setting is RunSetting.DayLength or RunSetting.NightLength;
        if (value < range.Minimum || value > range.Maximum || (!minutes && value != decimal.Floor(d: value)))
        {
            return minutes ? FaultCause.Between(minimum: range.Minimum, maximum: range.Maximum)
                    : FaultCause.Whole(minimum: range.Minimum, maximum: range.Maximum);
        }

        return minutes && value % range.Step != 0 && value != range.Minimum && value != range.Maximum
                ? FaultCause.Multiple(step: range.Step) : null;
    }

    /// <summary>Gets a value in the unit of the screen: nights, minutes, days or percent.</summary>
    private decimal Of(RunSetting setting)
    {
        return setting switch
        {
            RunSetting.StartNight => StartNight,
            RunSetting.DayLength => DaySeconds / SecondsPerMinute,
            RunSetting.NightLength => NightSeconds / SecondsPerMinute,
            RunSetting.StageDays => StageDays,
            RunSetting.NightWaves => NightWavePercent,
            RunSetting.RetaliationWaves => RetaliationPercent,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(setting)),
        };
    }

    /// <summary>
    /// Gets the edited files, or the unchanged ones with the first wrong value. The new bytes of both files go through
    /// one read, because the files check each other.
    /// </summary>
    private (RunDocuments documents, (RunSetting setting, DefinitionFault fault)? wrong) Judge(
            RunDocuments documents)
    {
        RunSettings own = From(documents: documents);
        ImmutableArray<RunSetting> changed = [.. _fields.Select(selector: row => row.setting).Where(
                predicate: row => Of(setting: row) != own.Of(setting: row))];
        if (changed.IsEmpty)
        {
            return (documents, null);
        }

        foreach (RunSetting row in changed)
        {
            if (Miss(setting: row, value: Of(setting: row), range: documents.Session.Host.Of(setting: row))
                    is { } cause)
            {
                return (documents, (row, Fault(setting: row, cause: cause)));
            }
        }

        foreach (RunSetting row in changed.Where(predicate: IsWave))
        {
            int most = Counts(documents: documents, wave: row, percent: Of(setting: row)).Max();
            if (most > ProgressionReader.MaximumWaveCount)
            {
                return (documents, (row, Fault(setting: row, cause: new FaultCause
                {
                    Reason = DefinitionReason.Scaled,
                }) with
                {
                    Maximum = ProgressionReader.MaximumWaveCount,
                    Other = most.ToString(provider: CultureInfo.InvariantCulture),
                }));
            }
        }

        try
        {
            Dictionary<string, byte[]> edited = Edit(documents: documents, changed: changed);
            return (RunDocuments.Read(read: (path, limit) => edited.GetValueOrDefault(key: path)
                    ?? documents.Bytes(path: path, limit: limit)), null);
        }
        catch (InvalidDataException error) when (DefinitionFault.Of(error: error) is not null)
        {
            return (documents, DefinitionFault.Of(error: error) is { } fault ? Blame(fault: fault, changed: changed)
                    : null);
        }
        catch (InvalidOperationException)
        {
            return (documents, (changed[0], Fault(setting: changed[0],
                    cause: new FaultCause { Reason = DefinitionReason.Format })));
        }
    }

    /// <summary>Makes the new bytes of the two files. A field that nobody here knows stays.</summary>
    private Dictionary<string, byte[]> Edit(RunDocuments documents, ImmutableArray<RunSetting> changed)
    {
        JsonObject time = Open(documents: documents, path: TimePath);
        JsonObject progression = Open(documents: documents, path: StagesPath);
        foreach (RunSetting row in changed)
        {
            switch (row)
            {
                case RunSetting.StartNight:
                    time["firstScheduledNight"] = decimal.ToInt32(d: StartNight);
                    time["openingWaveFreeDays"] = decimal.ToInt32(d: StartNight) - 1;
                    break;
                case RunSetting.DayLength:
                    time["daylightSeconds"] = DaySeconds;
                    break;
                case RunSetting.NightLength:
                    time["nightSeconds"] = NightSeconds;
                    break;
                case RunSetting.StageDays:
                    time["escalationIntervalDays"] = decimal.ToInt32(d: StageDays);
                    progression["intervalDays"] = decimal.ToInt32(d: StageDays);
                    break;
            }
        }

        JsonArray stages = progression["stages"] as JsonArray ?? [];
        ImmutableArray<int> regular = Counts(documents: documents, wave: RunSetting.NightWaves,
                percent: NightWavePercent);
        ImmutableArray<int> retaliation = Counts(documents: documents, wave: RunSetting.RetaliationWaves,
                percent: RetaliationPercent);
        foreach ((int index, JsonNode? node) in stages.Index())
        {
            if (node is JsonObject stage)
            {
                stage["days"] = Days(stage: index, days: decimal.ToInt32(d: StageDays),
                        last: index == stages.Count - 1);
                stage["regularPerPortal"] = regular[index];
                stage["retaliationPerPortal"] = retaliation[index];
            }
        }

        var edited = new Dictionary<string, byte[]>(comparer: StringComparer.Ordinal);
        if (changed.Any(predicate: row => !IsWave(setting: row)))
        {
            edited[key: TimePath] = Written(file: time);
        }

        if (changed.Any(predicate: row => row is RunSetting.StageDays || IsWave(setting: row)))
        {
            edited[key: StagesPath] = Written(file: progression);
        }

        return edited;
    }

    /// <summary>
    /// Writes a file with the letters of the common scripts as they are. Written as numbers they would need more room,
    /// and a file near its limit would get too large. Only rare characters are still written as numbers: emoji, the
    /// wide space, the line separators and characters for private use. A text with half a character throws an
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    private static byte[] Written(JsonObject file)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(bufferWriter: buffer, options: new JsonWriterOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }))
        {
            file.WriteTo(writer: writer);
        }

        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>Makes the fault of a row, with the value as the host typed it.</summary>
    private DefinitionFault Fault(RunSetting setting, FaultCause cause)
    {
        string value = Of(setting: setting).ToString(format: "0.####", provider: CultureInfo.InvariantCulture);
        return new DefinitionFault(file: Path.GetFileName(path: IsWave(setting: setting) ? StagesPath : TimePath),
                field: setting.ToString(), value: IsWave(setting: setting) ? value + "%" : value,
                reason: cause.Reason)
        {
            Minimum = cause.Minimum,
            Maximum = cause.Maximum,
            Step = cause.Step,
            Other = cause.Other,
        };
    }

    /// <summary>
    /// Gives a fault that a reader found to the row whose field it names. The sum of all waves belongs to the changed
    /// percentage with the higher value. When the reader named another field than that of the row, the host reads the
    /// name of that field.
    /// </summary>
    private (RunSetting setting, DefinitionFault fault) Blame(DefinitionFault fault,
            ImmutableArray<RunSetting> changed)
    {
        RunSetting? named = changed.Cast<RunSetting?>().FirstOrDefault(predicate: row => Changes(
                setting: row.GetValueOrDefault(), path: fault.Field));
        RunSetting setting = named ?? changed.Cast<RunSetting?>().FirstOrDefault(predicate: row => Changes(
                setting: row.GetValueOrDefault(), path: fault.Other)) ?? changed.OrderByDescending(
                        keySelector: row => IsWave(setting: row) ? Of(setting: row) : -1).First();
        DefinitionFault shown = Fault(setting: setting, cause: new FaultCause { Reason = fault.Reason });
        string place = StringComparer.Ordinal.Equals(x: shown.File, y: fault.File) ? "" : fault.File + ": ";
        return (setting, shown with
        {
            Minimum = fault.Minimum,
            Maximum = fault.Maximum,
            Step = fault.Step,
            Other = named is null && fault.Reason is DefinitionReason.Relation ? place + fault.Field : fault.Other,
        });
    }
}
