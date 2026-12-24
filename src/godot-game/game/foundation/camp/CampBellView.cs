namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds what the bell button of the main building and the line under it show.</summary>
internal sealed record CampBellView
{
    internal required string Text { get; init; }
    internal required bool Enabled { get; init; }
    internal required string State { get; init; }

    /// <summary>Gets whether the line only explains; a line that the player must read is not quiet.</summary>
    internal required bool Quiet { get; init; }

    /// <summary>Gets what a press sends, or null while the button is off.</summary>
    internal required CampWindowTerms? Terms { get; init; }
}
