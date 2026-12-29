namespace KingdomZombies.Foundation.Notices;

/// <summary>Holds one notice as it stands on the screen now.</summary>
internal sealed record NoticeRow
{
    internal required NoticeKind Kind { get; init; }

    /// <summary>Gets the text in the form that fits.</summary>
    internal required string Text { get; init; }

    /// <summary>Gets whether the notice has the button that closes it.</summary>
    internal bool Dismiss { get; init; }

    /// <summary>Gets whether the bar has the warning colour.</summary>
    internal bool Warning { get; init; }

    /// <summary>Gets the distance to the left end of the area. It is 0 in a stack.</summary>
    internal int Left { get; init; }

    internal required int Width { get; init; }
}
