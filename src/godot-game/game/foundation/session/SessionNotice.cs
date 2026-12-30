using KingdomZombies.Foundation.Notices;

namespace KingdomZombies.Foundation.Session;

/// <summary>One thing that happened to another player of the session.</summary>
internal sealed record SessionNotice
{
    /// <summary>Gets the number of the notice. It starts at 1 and rises by one in a session.</summary>
    internal required long Number { get; init; }

    /// <summary>Gets whether the player joined, left or lost its connection.</summary>
    internal required NoticeKind Kind { get; init; }

    /// <summary>Gets the label of the player, as the roster has it.</summary>
    internal required string Name { get; init; }
}
