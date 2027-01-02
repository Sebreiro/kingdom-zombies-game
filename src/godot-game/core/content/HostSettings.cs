using System;

namespace KingdomZombies.Core.Content;

/// <summary>Holds the range of each setting that the host chooses before a new run.</summary>
public sealed record HostSettings
{
    /// <summary>Gets the range of the night of the first scheduled wave.</summary>
    public required HostRange StartNight { get; init; }

    /// <summary>Gets the range of the length of the day in minutes.</summary>
    public required HostRange DayMinutes { get; init; }

    /// <summary>Gets the range of the length of the night in minutes.</summary>
    public required HostRange NightMinutes { get; init; }

    /// <summary>Gets the range of the days of one zombie stage.</summary>
    public required HostRange StageDays { get; init; }

    /// <summary>Gets the range of the size of the night waves in percent.</summary>
    public required HostRange NightWaves { get; init; }

    /// <summary>Gets the range of the size of the retaliation waves in percent.</summary>
    public required HostRange RetaliationWaves { get; init; }

    /// <summary>Gets the range of one setting in the unit of the screen: nights, minutes, days or percent.</summary>
    public HostRange Of(RunSetting setting)
    {
        return setting switch
        {
            RunSetting.StartNight => StartNight,
            RunSetting.DayLength => DayMinutes,
            RunSetting.NightLength => NightMinutes,
            RunSetting.StageDays => StageDays,
            RunSetting.NightWaves => NightWaves,
            RunSetting.RetaliationWaves => RetaliationWaves,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(setting)),
        };
    }
}
