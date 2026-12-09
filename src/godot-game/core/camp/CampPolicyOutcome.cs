using KingdomZombies.Core.Camp.People;

namespace KingdomZombies.Core.Camp;

/// <summary>A duty hook's decision: the bundle, the new activity, an optional target and its reach.</summary>
internal sealed record CampPolicyOutcome
{
    /// <summary>Creates an outcome.</summary>
    internal CampPolicyOutcome(RunCamp.Bundle candidate, CampActivity activity, long? targetX, long reachSubunits)
    {
        Candidate = candidate;
        Activity = activity;
        TargetX = targetX;
        ReachSubunits = reachSubunits;
    }

    /// <summary>Gets the bundle the duty prepared.</summary>
    internal RunCamp.Bundle Candidate { get; }

    /// <summary>Gets the survivor's new activity record.</summary>
    internal CampActivity Activity { get; }

    /// <summary>Gets the world x to walk toward, or null to stand.</summary>
    internal long? TargetX { get; }

    /// <summary>Gets the distance within which the survivor stops walking.</summary>
    internal long ReachSubunits { get; }
}
