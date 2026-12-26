using KingdomZombies.Core.Camp.Duty;

namespace KingdomZombies.Core.Camp;

/// <summary>The per-survivor decision context: the bundle updated by earlier survivors and the phase.</summary>
internal sealed record CampPolicyContext
{
    /// <summary>
    /// Creates a context. The people of one decide pass share one haul board; without a board the context makes its
    /// own.
    /// </summary>
    internal CampPolicyContext(CampBundle candidate, CampInterval interval, bool night, long? nightfallAt,
            HaulBoard? board = null)
    {
        Candidate = candidate;
        Interval = interval;
        Night = night;
        NightfallAt = nightfallAt;
        Board = board ?? new HaulBoard();
    }

    /// <summary>Gets the step's candidate bundle.</summary>
    internal CampBundle Candidate { get; init; }

    /// <summary>Gets the step interval (Previous, Now].</summary>
    internal CampInterval Interval { get; }

    /// <summary>Gets whether the clock is in the night after the clock slot.</summary>
    internal bool Night { get; }

    /// <summary>Gets the Nightfall instant inside this step, or null.</summary>
    internal long? NightfallAt { get; }

    /// <summary>Gets the haul choices shared by the people of one decide pass.</summary>
    internal HaulBoard Board { get; }
}
