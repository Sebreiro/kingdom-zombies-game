using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>
/// The single paid order of a structure or clearing, with its terms captured at acceptance. Work quantities are
/// worker-seconds. For Repair, WorkTotal is null, the target is full health (the Defense maximum at each tick)
/// and WorkDone counts the worker-seconds actually worked; Contributors are the workers counted in the latest tick.
/// </summary>
internal sealed record SiteOrder
{
    internal SiteOrder(SiteOrderKind kind, int targetTier, int paid, decimal? workTotal, decimal workDone,
            ImmutableArray<string> contributors, long acceptedAt)
    {
        Kind = kind;
        TargetTier = targetTier;
        Paid = paid;
        WorkTotal = workTotal;
        WorkDone = workDone;
        Contributors = contributors;
        AcceptedAt = acceptedAt;
    }

    internal SiteOrderKind Kind { get; }
    internal int TargetTier { get; }
    internal int Paid { get; }
    internal decimal? WorkTotal { get; }
    internal decimal WorkDone { get; }
    internal ImmutableArray<string> Contributors { get; }
    internal long AcceptedAt { get; }
}
