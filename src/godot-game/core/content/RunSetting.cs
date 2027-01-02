namespace KingdomZombies.Core.Content;

/// <summary>Names the six values that the host chooses for a new run, in the order of the screen.</summary>
public enum RunSetting
{
    /// <summary>The night of the first scheduled wave.</summary>
    StartNight,

    /// <summary>The length of the daylight.</summary>
    DayLength,

    /// <summary>The length of the night.</summary>
    NightLength,

    /// <summary>The days of one zombie stage.</summary>
    StageDays,

    /// <summary>The size of the waves of the night.</summary>
    NightWaves,

    /// <summary>The size of the waves after the fall of a portal.</summary>
    RetaliationWaves,
}
