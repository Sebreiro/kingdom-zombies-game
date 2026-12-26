using System.Collections.Immutable;
using Godot;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>One clip of a portal: the time, the picture and the place of each step, in authored pixels.</summary>
internal sealed record PortalClip
{
    internal ImmutableArray<double> Times { get; init; } = [];
    internal ImmutableArray<AtlasTexture> Pictures { get; init; } = [];

    /// <summary>Gets the upper left corner of each picture from the foot of the portal.</summary>
    internal ImmutableArray<Vector2> Places { get; init; } = [];
}
