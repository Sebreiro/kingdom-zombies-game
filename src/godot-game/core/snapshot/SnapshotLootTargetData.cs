namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotLootTargetData
{
    public required SnapshotAnchorData Anchor { get; init; }
    public required bool Generated { get; init; }
    public required decimal? EmptySince { get; init; }
}
