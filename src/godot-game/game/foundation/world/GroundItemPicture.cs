using System.Collections.Immutable;
using Godot;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// How a kind of item looks on the ground, in pixels of the rig around the middle of what is drawn: its pieces, such as
/// the wood and the string of a bow, and the outline that touches the ground.
/// </summary>
internal sealed record GroundItemPicture
{
    internal required Texture2D Sheet { get; init; }
    internal required ImmutableArray<(Vector2[] Corners, Vector2[] OnSheet, Godot.Collections.Array Faces)> Pieces
    {
        get;
        init;
    }

    internal required ImmutableArray<(double x, double y)> Outline { get; init; }
}
