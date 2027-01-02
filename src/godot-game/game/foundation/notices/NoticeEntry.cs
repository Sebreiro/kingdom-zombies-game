namespace KingdomZombies.Foundation.Notices;

/// <summary>Holds one open notice of the ledger.</summary>
internal sealed class NoticeEntry
{
    internal required NoticeKind Kind { get; init; }
    internal required string Text { get; init; }

    /// <summary>
    /// Gets the short text of a failed save. For a notice about a player it is the name, the only part that may be cut.
    /// </summary>
    internal string? Brief { get; init; }

    /// <summary>Gets when the notice begins.</summary>
    internal required long From { get; init; }

    /// <summary>Gets or sets what takes the place of this notice as soon as it begins.</summary>
    internal NoticeEntry? Next { get; set; }

    /// <summary>Gets or sets whether the notice stands on the screen.</summary>
    internal bool Shown { get; set; }

    /// <summary>Gets or sets how long the notice stood on the screen.</summary>
    internal long Seen { get; set; }
}
