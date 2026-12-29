using System;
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
}
