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

    /// <summary>Gives the row of an open notice with the button and the colour of its kind.</summary>
    internal static NoticeRow Of(NoticeEntry entry, string text, int left, int width)
    {
        return new NoticeRow
        {
            Kind = entry.Kind,
            Text = text,
            Dismiss = entry.Kind is NoticeKind.SaveFailed,
            Warning = entry.Kind is NoticeKind.Lost or NoticeKind.HostSilent or NoticeKind.WorldStopped
                    or NoticeKind.SaveFailed,
            Left = left,
            Width = width,
        };
    }
}
