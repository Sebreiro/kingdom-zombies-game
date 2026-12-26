using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotArrowData
{
    public required long Id { get; init; }
    public required string SourceId { get; init; }
    public required DamageSourceKind SourceKind { get; init; }
    public required ProjectileType Type { get; init; }
    public required bool Hostile { get; init; }
    public required decimal Damage { get; init; }
    public required decimal LaunchedAt { get; init; }
    public required decimal ExpiresAt { get; init; }
    public required SnapshotVectorData Position { get; init; }
    public required SnapshotVectorData Velocity { get; init; }
    public decimal Gravity { get; init; }
    public required SnapshotAimData Aim { get; init; }
}
