using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.People;

internal sealed record CampActivity
{
    internal CampActivity(string survivorId, CampActivityKind kind, string? targetId, int stage,
            CampInterruption? reason, ImmutableArray<long> cargo, decimal? decidedAt)
    {
        SurvivorId = survivorId;
        Kind = kind;
        TargetId = targetId;
        Stage = stage;
        Reason = reason;
        Cargo = cargo;
        DecidedAt = decidedAt;
    }

    internal string SurvivorId { get; }
    internal CampActivityKind Kind { get; }
    internal string? TargetId { get; }
    internal int Stage { get; }
    internal CampInterruption? Reason { get; }
    internal ImmutableArray<long> Cargo { get; }
    internal decimal? DecidedAt { get; }
}
