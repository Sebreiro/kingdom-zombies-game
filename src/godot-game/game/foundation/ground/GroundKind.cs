using System.Collections.Immutable;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Ground;

/// <summary>One kind of ground: its pictures and the name of the surface that a step on it sounds like.</summary>
internal sealed record GroundKind
{
    internal required string Id { get; init; }

    /// <summary>Gets the surface name of a step, like <c>grass</c>.</summary>
    internal required string Step { get; init; }

    /// <summary>Gets the places of the variants of the tile on the sheet, in sheet pixels.</summary>
    internal required ImmutableArray<Rect> Tiles { get; init; }
}
