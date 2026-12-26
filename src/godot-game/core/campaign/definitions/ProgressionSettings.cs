using System;
using System.Collections.Immutable;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>The DT-14 stage table with the DT-02 wave schedule. A day gives its stage by division.</summary>
internal sealed record ProgressionSettings
{
    internal ProgressionSettings(int originDay, int intervalDays, int firstScheduledNight, int wavesPerSource,
            decimal regularRelease, ImmutableArray<StageSettings> stages)
    {
        OriginDay = originDay;
        IntervalDays = intervalDays;
        FirstScheduledNight = firstScheduledNight;
        WavesPerSource = wavesPerSource;
        RegularRelease = regularRelease;
        Stages = stages;
    }

    internal int OriginDay { get; }
    internal int IntervalDays { get; }
    internal int FirstScheduledNight { get; }
    internal int WavesPerSource { get; }
    internal decimal RegularRelease { get; }
    internal ImmutableArray<StageSettings> Stages { get; }

    /// <summary>The stage row of a day; every day after the table belongs to its last row.</summary>
    internal int StageIndex(int day)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: day, other: OriginDay);
        return Math.Min(val1: (day - OriginDay) / IntervalDays, val2: Stages.Length - 1);
    }
}
