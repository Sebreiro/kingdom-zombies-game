namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds everything that the prompt of a rally shows in one frame, as finished text.</summary>
internal sealed record RallyView
{
    internal string Title { get; init; } = "";

    /// <summary>
    /// Gets the next known portal, or the target while a squad is out. Null while a squad comes back.
    /// </summary>
    internal string? Portal { get; init; }

    /// <summary>Gets how many warriors belong to this side and how many could go now.</summary>
    internal string Counts { get; init; } = "";

    /// <summary>Gets who would go, or how many are out while a squad is out. Null while a squad comes back.</summary>
    internal string? Squad { get; init; }

    /// <summary>
    /// Gets the offer of the last line. It begins with the shipped key only while the key does something; on the screen
    /// the button in use takes its place.
    /// </summary>
    internal string Action { get; init; } = "";

    /// <summary>Gets the one reason that blocks the offer, or null.</summary>
    internal string? Reason { get; init; }

    /// <summary>Gets the text ID of <see cref="Reason"/>, or null.</summary>
    internal string? ReasonId { get; init; }

    /// <summary>Gets the result of the last command while it shows, or null.</summary>
    internal string? Message { get; init; }

    /// <summary>Gets the text ID of <see cref="Message"/>, or null.</summary>
    internal string? MessageId { get; init; }

    /// <summary>Gets whether the message tells of a refusal.</summary>
    internal bool Refused { get; init; }

    /// <summary>Gets whether the interaction sends the command of the line now.</summary>
    internal bool CanPress { get; init; }
}
