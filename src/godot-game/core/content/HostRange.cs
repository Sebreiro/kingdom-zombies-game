namespace KingdomZombies.Core.Content;

/// <summary>Holds the values that the host can choose for one setting: from the minimum to the maximum.</summary>
public sealed record HostRange
{
    /// <summary>Gets the lowest value.</summary>
    public required decimal Minimum { get; init; }

    /// <summary>Gets the highest value.</summary>
    public required decimal Maximum { get; init; }

    /// <summary>Gets the distance between two values.</summary>
    public required decimal Step { get; init; }
}
