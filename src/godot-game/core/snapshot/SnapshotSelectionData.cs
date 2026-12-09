using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotSelectionData
{
    public required RunWorld.Access Kind { get; init; }
    public required string Id { get; init; }
    public required long Token { get; init; }
    public required int PageIndex { get; init; }
}
