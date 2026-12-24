using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds everything one structure-order surface shows for one site.</summary>
internal sealed record CampOrderView
{
    internal required string Site { get; init; }
    internal required string Kind { get; init; }
    internal required string Title { get; init; }
    internal required string? TierLine { get; init; }
    internal required string? StateLine { get; init; }
    internal required string? HealthLine { get; init; }
    internal required double? HealthFraction { get; init; }
    internal required ImmutableArray<string> Benefits { get; init; }
    internal required CampOrderWork Work { get; init; }

    /// <summary>
    /// Gets whether the paid-work block is left out. A camp building shows it only while an order runs, so that its
    /// lines and the Repair button stand in the first screen.
    /// </summary>
    internal bool HideWork { get; init; }

    /// <summary>Gets the bench of a standing workshop, or null for every other site.</summary>
    internal CampBenchView? Bench { get; init; }
    internal required ImmutableArray<CampOrderBlock> Orders { get; init; }
    internal required string? Empty { get; init; }
    internal required string? Feedback { get; init; }
    internal required string? FeedbackId { get; init; }
}
