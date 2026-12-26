namespace KingdomZombies.Core.Campaign.Discovery;

/// <summary>One stretch of ground that survivors have seen, both ends included, in world subunits.</summary>
internal sealed record ExploredSpan
{
    public required long From { get; init; }
    public required long To { get; init; }
}
