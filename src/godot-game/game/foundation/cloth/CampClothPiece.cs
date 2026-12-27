using System.Collections.Immutable;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>One cloth that hangs in the camp: its cut, its colours and where it is held.</summary>
internal sealed record CampClothPiece
{
    internal required string Id { get; init; }
    internal required CampClothKind Kind { get; init; }

    /// <summary>Gets the place of its upper left corner: x in units of the world, y in units above the ground, negative
    /// upward.</summary>
    internal required Vector2 At { get; init; }

    internal required ClothShape Shape { get; init; }

    /// <summary>Gets the colour of every cell as 0xRRGGBB.</summary>
    internal required ImmutableArray<uint> Colours { get; init; }

    internal required ClothSettings Settings { get; init; }

    /// <summary>Gets how worn the cloth is, 0 for whole and 1 for rags.</summary>
    internal double Wear { get; init; }
}
