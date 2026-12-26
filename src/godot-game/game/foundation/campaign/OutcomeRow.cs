namespace KingdomZombies.Foundation.Campaign;

/// <summary>The victory and the defeat of the run. A time is null for what did not happen.</summary>
internal sealed record OutcomeRow
{
    /// <summary>Gets the run time of the victory in milliseconds.</summary>
    internal long? VictoryAt { get; init; }

    internal int? VictoryDay { get; init; }

    /// <summary>Gets whether the host closed the victory card.</summary>
    internal bool Dismissed { get; init; }

    /// <summary>Gets the run time of the defeat in milliseconds.</summary>
    internal long? DefeatAt { get; init; }

    internal int? DefeatDay { get; init; }

    /// <summary>Gets whether the main building fell.</summary>
    internal bool MainDestroyed { get; init; }

    /// <summary>Gets whether nobody was left.</summary>
    internal bool NoSurvivors { get; init; }
}
