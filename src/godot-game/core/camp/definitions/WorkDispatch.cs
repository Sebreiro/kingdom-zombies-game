using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The priority orders and worker limit of paid camp work.</summary>
internal sealed record WorkDispatch
{
    internal WorkDispatch(ImmutableArray<string> overridePriority, ImmutableArray<string> unassignedPriority,
            int maximumWorkers, string workerRole)
    {
        OverridePriority = overridePriority;
        UnassignedPriority = unassignedPriority;
        MaximumWorkers = maximumWorkers;
        WorkerRole = workerRole;
    }

    internal ImmutableArray<string> OverridePriority { get; }
    internal ImmutableArray<string> UnassignedPriority { get; }
    internal int MaximumWorkers { get; }
    internal string WorkerRole { get; }
}
