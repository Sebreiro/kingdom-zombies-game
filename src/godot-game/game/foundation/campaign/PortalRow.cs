namespace KingdomZombies.Foundation.Campaign;

/// <summary>One portal that somebody of the camp has seen. An unexplored portal has no row.</summary>
internal sealed record PortalRow
{
    /// <summary>Gets the ID, for example <c>left.portal.1</c>; its first word is the side.</summary>
    internal string Id { get; init; } = "";

    internal double X { get; init; }

    /// <summary>Gets the health, which is 0 when the portal is destroyed.</summary>
    internal double Health { get; init; }

    /// <summary>Gets the health of an undamaged portal.</summary>
    internal double Maximum { get; init; }

    /// <summary>Gets the run time of the destruction in milliseconds, or null while the portal stands.</summary>
    internal long? DestroyedAt { get; init; }
}
