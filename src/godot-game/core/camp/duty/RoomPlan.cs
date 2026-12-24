using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// What <see cref="PackRoom"/> says about goods that a survivor must take: they fit, or a walk to the stash makes room,
/// or a walk would help but the way is closed now. When none of the three holds, nothing helps.
/// </summary>
internal sealed record RoomPlan
{
    /// <summary>Creates a plan.</summary>
    internal RoomPlan(bool fits = false, ImmutableArray<long>? held = null, CampPolicyOutcome? walk = null,
            bool closed = false)
    {
        Fits = fits;
        Held = held ?? [];
        Walk = walk;
        Closed = closed;
    }

    /// <summary>Gets whether the goods fit now, after <see cref="Held"/> went into the pack.</summary>
    internal bool Fits { get; }

    /// <summary>
    /// Gets the things in the hands that first go into the pack of the survivor, so that the goods fit. Empty when
    /// nothing has to move.
    /// </summary>
    internal ImmutableArray<long> Held { get; }

    /// <summary>Gets the walk after which the goods fit, or null.</summary>
    internal CampPolicyOutcome? Walk { get; }

    /// <summary>Gets whether a walk would help, but the way to the stash is not permitted now.</summary>
    internal bool Closed { get; }
}
