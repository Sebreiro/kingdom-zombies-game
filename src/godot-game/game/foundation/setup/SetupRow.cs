using System;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation.Setup;

/// <summary>What one row of the run settings screen shows.</summary>
internal sealed record SetupRow
{
    /// <summary>Gets the value that the row holds.</summary>
    internal required RunSetting Setting { get; init; }

    /// <summary>Gets the content of the field, as the player typed it.</summary>
    internal required string Text { get; init; }

    /// <summary>Gets the line with the smallest and the largest value, or an empty one.</summary>
    internal string Range { get; init; } = "";

    /// <summary>Gets the line about the value of the file, or an empty one while the row has it.</summary>
    internal string Changed { get; init; } = "";

    /// <summary>Gets whether the value is refused.</summary>
    internal bool Wrong { get; init; }

    /// <summary>Gets whether one step down is possible.</summary>
    internal bool Lower { get; init; }

    /// <summary>Gets whether one step up is possible.</summary>
    internal bool Raise { get; init; }

    /// <summary>Gets whether the field takes a value.</summary>
    internal bool Enabled { get; init; }

    /// <summary>Gets the part of a text key that belongs to a row.</summary>
    internal static string Id(RunSetting setting)
    {
        return setting switch
        {
            RunSetting.StartNight => "start-night",
            RunSetting.DayLength => "day-length",
            RunSetting.NightLength => "night-length",
            RunSetting.StageDays => "stage-days",
            RunSetting.NightWaves => "night-waves",
            RunSetting.RetaliationWaves => "retaliation-waves",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(setting)),
        };
    }
}
