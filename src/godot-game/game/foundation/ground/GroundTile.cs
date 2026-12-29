namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// The size of the ground pictures in sheet pixels: the width of a tile and of a joint, and how many rows of both stand
/// above the ground line and lie below it.
/// </summary>
internal sealed record GroundTile
{
    internal required int Width { get; init; }
    internal required int Above { get; init; }
    internal required int Below { get; init; }
    internal required int Joint { get; init; }

    internal int Height => Above + Below;
}
