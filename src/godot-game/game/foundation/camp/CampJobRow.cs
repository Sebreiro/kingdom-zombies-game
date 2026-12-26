namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds one row of the job list for one readback: its two text lines, its numbers, and the state, the hint and the
/// pick of its minus and its plus button. <see cref="CampJobBoard"/> makes it. The rows of the unemployed and of the
/// players have no buttons.
/// </summary>
internal sealed record CampJobRow
{
    /// <summary>Gets the job ID, or the ID of the row of the players.</summary>
    internal required string Id { get; init; }

    /// <summary>Gets the first line: the name with the number of people, and the limit when it is known.</summary>
    internal required string Title { get; init; }

    /// <summary>
    /// Gets the second line: the price line, a reason about the job itself in its place, or the pending answer.
    /// </summary>
    internal required string Note { get; init; }

    /// <summary>Gets the text ID of what <see cref="Note"/> shows.</summary>
    internal required string NoteId { get; init; }

    /// <summary>Gets the price line in every state, or null while no price is known.</summary>
    internal required string? Terms { get; init; }

    /// <summary>
    /// Gets the number of people. A job with a limit counts every holder, also one that a player controls.
    /// </summary>
    internal required int Count { get; init; }

    /// <summary>Gets the most holders the buildings of the job allow, or null when no limit is known.</summary>
    internal required int? Limit { get; init; }

    internal required bool Selected { get; init; }

    /// <summary>Gets whether the row has a minus and a plus button.</summary>
    internal required bool Buttons { get; init; }

    internal required bool PlusEnabled { get; init; }
    internal required bool MinusEnabled { get; init; }

    /// <summary>Gets what plus does, or why it is off.</summary>
    internal required string? PlusHint { get; init; }

    /// <summary>Gets what minus does, or why it is off.</summary>
    internal required string? MinusHint { get; init; }

    /// <summary>Gets the ID of the survivor that a press on plus gives the job, or null when nobody can.</summary>
    internal required string? Plus { get; init; }

    /// <summary>Gets the ID of the survivor that a press on minus makes unemployed, or null when nobody can.</summary>
    internal required string? Minus { get; init; }

    internal required int PlusPrice { get; init; }
    internal required int MinusPrice { get; init; }
}
