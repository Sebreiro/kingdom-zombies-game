using System.Collections.Immutable;
using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>Holds what the save folder has: the run with the newest save first.</summary>
internal sealed record RunListing
{
    /// <summary>Gets the runs that could be read.</summary>
    internal required ImmutableArray<RunEntry> Runs { get; init; }

    /// <summary>Gets why runs may be missing, or none.</summary>
    internal required SaveReason Reason { get; init; }
}
