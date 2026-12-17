using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>A clearing's work extent, trees and tallest node top in map pixels.</summary>
internal sealed record CampMapClearing
{
    internal CampMapClearing(long extent, ImmutableArray<CampArtTree> trees, int top)
    {
        Extent = extent;
        Trees = trees;
        Top = top;
    }

    internal long Extent { get; }
    internal ImmutableArray<CampArtTree> Trees { get; }
    internal int Top { get; }
}
