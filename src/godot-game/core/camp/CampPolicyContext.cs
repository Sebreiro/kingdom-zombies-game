namespace KingdomZombies.Core.Camp;

/// <summary>The per-survivor decision context: the bundle updated by earlier survivors and the phase.</summary>
internal sealed record CampPolicyContext
{
    /// <summary>Creates a context.</summary>
    internal CampPolicyContext(RunCamp.Bundle candidate, RunCamp.Interval interval, bool night, long? nightfallAt)
    {
        Candidate = candidate;
        Interval = interval;
        Night = night;
        NightfallAt = nightfallAt;
    }

    /// <summary>Gets the step's candidate bundle.</summary>
    internal RunCamp.Bundle Candidate { get; init; }

    /// <summary>Gets the step interval (Previous, Now].</summary>
    internal RunCamp.Interval Interval { get; }

    /// <summary>Gets whether the clock is in the night after the clock slot.</summary>
    internal bool Night { get; }

    /// <summary>Gets the Nightfall instant inside this step, or null.</summary>
    internal long? NightfallAt { get; }
}
