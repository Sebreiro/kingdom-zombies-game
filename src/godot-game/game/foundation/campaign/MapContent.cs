using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Holds what both maps show. Two contents with the same values are equal, so a view draws again only when something
/// changed.
/// </summary>
internal sealed record MapContent
{
    /// <summary>Compares the values of the lists and not the lists themselves.</summary>
    public bool Equals(MapContent? other)
    {
        return other is not null && State == other.State && Spans.SequenceEqual(second: other.Spans)
                && Markers.SequenceEqual(second: other.Markers);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(value1: State, value2: Spans.Length, value3: Markers.Length);
    }

    internal MapState State { get; init; }

    /// <summary>Gets the explored spans in subunits.</summary>
    internal ImmutableArray<(double from, double to)> Spans { get; init; } = [];

    /// <summary>Gets the markers in the order in which they lie over each other, the players last by number.</summary>
    internal ImmutableArray<MapMarker> Markers { get; init; } = [];
}
