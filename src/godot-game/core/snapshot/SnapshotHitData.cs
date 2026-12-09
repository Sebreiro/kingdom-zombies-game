using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotHitData
{
    public required string SourceId { get; init; }
    public required RunDamage.SourceKind SourceKind { get; init; }
    public required string TargetId { get; init; }
    public required decimal Raw { get; init; }
    public required decimal Damage { get; init; }
    public required decimal HealthBefore { get; init; }
    public required decimal HealthAfter { get; init; }
    public required decimal At { get; init; }
}
