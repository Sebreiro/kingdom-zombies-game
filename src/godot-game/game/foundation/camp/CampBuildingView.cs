using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds what <see cref="CampBuildingLines"/> says about the main building or one of the three camp buildings. The
/// tier line, the state line and the benefits go into the view of the site; the Works row and the two flags are kept
/// for the bench of the workshop, so the world is read once.
/// </summary>
internal sealed record CampBuildingView
{
    internal required string? TierLine { get; init; }
    internal required string? StateLine { get; init; }
    internal required ImmutableArray<string> Benefits { get; init; }

    /// <summary>Gets the Works row of the site, or null when its numbers are not known.</summary>
    internal required CampWorksRow? Works { get; init; }
    internal required bool Alarm { get; init; }
    internal required bool Night { get; init; }
}
