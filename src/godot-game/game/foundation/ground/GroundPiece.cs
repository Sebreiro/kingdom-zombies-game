using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// One picture of the ground: its place on the sheet in sheet pixels, and its upper left corner in the world in world
/// pixels. Every piece is drawn <see cref="GroundLayout.Scale"/> times as large as on the sheet.
/// </summary>
internal sealed record GroundPiece
{
    internal required Rect Source { get; init; }
    internal required int X { get; init; }
    internal required int Y { get; init; }
}
