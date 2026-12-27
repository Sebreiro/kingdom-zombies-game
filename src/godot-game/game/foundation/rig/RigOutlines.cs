using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Reads the shapes of drawn things from their pictures, so that what falls touches the ground with what the player
/// sees and not with the empty border of its picture.
/// </summary>
internal static class RigOutlines
{
    /// <summary>The most corners of a shape. Each one is a spot that can touch the ground.</summary>
    internal const int Corners = 10;

    /// <summary>
    /// Gets the outline of each layer that a hand holds or that hangs on the back, in the space of the rig. A layer
    /// without an area, such as a bow string, has none.
    /// </summary>
    internal static Dictionary<string, ImmutableArray<(double x, double y)>> Read(Node2D rig, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var outlines = new Dictionary<string, ImmutableArray<(double x, double y)>>(comparer: StringComparer.Ordinal);
        RigPicture? picture = null;
        foreach (Polygon2D layer in rig.GetNode<Node2D>(path: "Art").GetChildren().OfType<Polygon2D>())
        {
            string slot = layer.HasMeta(name: "slot") ? layer.GetMeta(name: "slot").AsString() : "";
            if (slot is not ("left" or "right" or "backpack"))
            {
                continue;
            }

            picture ??= RigPicture.Of(texture: layer.Texture, gateway: gateway);
            ImmutableArray<(double x, double y)> outline = Outlined(polygon: layer.Polygon, uv: layer.UV,
                    picture: picture);
            if (outline.Length > 2)
            {
                outlines.Add(key: layer.Name.ToString(), value: outline);
            }
        }

        return outlines;
    }

    /// <summary>Gets the outline of the picture inside a polygon; the picture is laid flat on it.</summary>
    private static ImmutableArray<(double x, double y)> Outlined(Vector2[] polygon, Vector2[] uv, RigPicture picture)
    {
        int third = Array.FindIndex(array: uv, startIndex: 2, match: point => Math.Abs(value: Cross(
                first: uv[1] - uv[0], second: point - uv[0])) > 1);
        if (third < 0)
        {
            return [];
        }

        (Vector2 right, Vector2 down) = (uv[1] - uv[0], uv[third] - uv[0]);
        (Vector2 toRight, Vector2 toDown) = (polygon[1] - polygon[0], polygon[third] - polygon[0]);
        double area = Cross(first: right, second: down);
        var region = new Rect2(position: uv[0], size: Vector2.Zero);
        region = uv.Aggregate(seed: region, func: (rect, point) => rect.Expand(to: point));
        return Outline.Coarse(corners: Outline.Around(points: picture.Edges(region: region).Select(selector: point =>
        {
            var from = new Vector2(x: (float)point.x - uv[0].X, y: (float)point.y - uv[0].Y);
            double one = Cross(first: from, second: down) / area;
            double two = Cross(first: right, second: from) / area;
            return (polygon[0].X + (one * toRight.X) + (two * toDown.X),
                    polygon[0].Y + (one * toRight.Y) + (two * toDown.Y));
        })), most: Corners);
    }

    private static double Cross(Vector2 first, Vector2 second)
    {
        return ((double)first.X * second.Y) - ((double)first.Y * second.X);
    }
}
