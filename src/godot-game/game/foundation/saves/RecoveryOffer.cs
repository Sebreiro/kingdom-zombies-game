namespace KingdomZombies.Foundation.Saves;

/// <summary>Holds what the main menu offers after a run that did not end normally.</summary>
internal sealed record RecoveryOffer
{
    /// <summary>Gets the name of the run.</summary>
    internal required string Run { get; init; }

    /// <summary>Gets the day of its newest save that can be loaded.</summary>
    internal required int Day { get; init; }

    /// <summary>Gets this save.</summary>
    internal required SaveEntry Entry { get; init; }

    /// <summary>Gets whether the run was hosted.</summary>
    internal required bool Hosted { get; init; }
}
