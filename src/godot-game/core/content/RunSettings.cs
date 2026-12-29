using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
    /// Gets the files of a run with these values. Only a value that differs from <see cref="From"/> is written, and the
    /// edited set passes every check of a new run. Without a difference it is the same object.
    /// </summary>
    public RunDocuments Apply(RunDocuments documents)
    {
        ArgumentNullException.ThrowIfNull(argument: documents);
        RunSettings own = From(documents: documents);
        if (this == own)
        {
            return documents;
        }

        var edited = new Dictionary<string, byte[]>(comparer: StringComparer.Ordinal);
        if (StartNight != own.StartNight)
        {
            JsonObject time = Open(documents: documents, path: TimePath);
            time["firstScheduledNight"] = decimal.ToInt32(d: StartNight);
            time["openingWaveFreeDays"] = decimal.ToInt32(d: StartNight) - 1;
            edited[key: TimePath] = Encoding.UTF8.GetBytes(s: time.ToJsonString());
        }

        return RunDocuments.Read(read: (path, limit) => edited.GetValueOrDefault(key: path)
                ?? documents.Bytes(path: path, limit: limit));
    }

    private const string TimePath = "content/config/time.json";

    private static JsonObject Open(RunDocuments documents, string path)
    {
        return JsonNode.Parse(utf8Json: documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes))
                as JsonObject ?? throw new InvalidDataException(message: "RUN_SETTING_FILE " + path);
    }
}
