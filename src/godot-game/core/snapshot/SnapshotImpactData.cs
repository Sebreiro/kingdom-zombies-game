using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotImpactData
{
    public required long ArrowId { get; init; }
    public required string SourceId { get; init; }
    public required DamageSourceKind SourceKind { get; init; }
    public required ProjectileType Type { get; init; }
    public required string TargetId { get; init; }
    public required ProjectileKind Kind { get; init; }
    public required decimal At { get; init; }
    public required decimal Damage { get; init; }
    public required SnapshotHitData? Hit { get; init; }
}
