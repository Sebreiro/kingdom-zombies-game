namespace KingdomZombies.Core.Campaign.Discovery;

/// <summary>The next living portal of a side and whether a survivor has seen its place.</summary>
internal sealed record KnownPortal
{
    public required string Id { get; init; }

    /// <summary>Gets the world x in subunits.</summary>
    public required long X { get; init; }

    public required bool Explored { get; init; }
}
