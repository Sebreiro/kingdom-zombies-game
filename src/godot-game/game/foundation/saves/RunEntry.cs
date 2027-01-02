using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Saves;

/// <summary>Holds the saves of one run, the newest one first.</summary>
internal sealed record RunEntry
{
    /// <summary>Gets the ID of the run.</summary>
    internal required string RunId { get; init; }

    /// <summary>Gets the name in the newest save that shows one, or null.</summary>
    internal required string? Name { get; init; }

    /// <summary>Gets the saves. There is always at least one.</summary>
    internal required ImmutableArray<SaveEntry> Saves { get; init; }
}
