using System.Collections.Immutable;

namespace KingdomZombies.Core.Combat;

internal sealed class CombatOutcome
{
    internal CombatOutcome(CombatStatus status, ImmutableArray<DamageHit> hits = default, bool replayed = false,
            long? arrowId = null)
    {
        Status = status;
        Hits = hits.IsDefault ? [] : hits;
        Replayed = replayed;
        ArrowId = arrowId;
    }

    internal CombatStatus Status { get; }
    internal ImmutableArray<DamageHit> Hits { get; }
    internal bool Replayed { get; }
    internal long? ArrowId { get; }
}
