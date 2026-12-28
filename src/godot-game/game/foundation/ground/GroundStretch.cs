namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// A part of the map with one kind of ground, from its left edge to its right edge in whole world units.
/// </summary>
internal sealed record GroundStretch
{
    internal required int From { get; init; }
    internal required int To { get; init; }
    internal required GroundKind Kind { get; init; }
}
