using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The things that slip out of the hands of a dying body. A thing leaves its hand, turns flat and comes to lie on the
/// ground below, so nothing stands upright out of a corpse. The layer is taken off the skeleton for good.
/// </summary>
internal sealed class RigDrops
{
    internal RigDrops(Node2D rig, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _skeleton = rig.GetNode<Skeleton2D>(path: "Skeleton");
    }

    /// <summary>Moves the thing of one hand on its way down, 0 in the hand to 1 on the ground.</summary>
    internal void Fall(List<Polygon2D>? held, bool left, double progress)
    {
        _gateway.RequireThread();
        if (held is null || held.Count == 0)
        {
            return;
        }

        if (!_falls.TryGetValue(key: held[0], value: out (Transform2D From, Transform2D To) way))
        {
            way = Way(held: held, bone: Hand(left: left));
            _falls.Add(key: held[0], value: way);
            foreach (Polygon2D layer in held)
            {
                layer.Skeleton = new NodePath(path: "");
            }
        }

        Transform2D at = way.From.InterpolateWith(transform: way.To, weight: (float)(progress * progress));
        foreach (Polygon2D layer in held)
        {
            layer.Transform = at;
        }
    }

    /// <summary>How far a lying thing sinks into the line of the ground, in rig pixels.</summary>
    private const float Sink = 3;

    private readonly MainThreadGateway _gateway;
    private readonly Skeleton2D _skeleton;
    private readonly Dictionary<Polygon2D, (Transform2D From, Transform2D To)> _falls = [];

    private Bone2D Hand(bool left)
    {
        string side = left ? "Back" : "Front";
        return _skeleton.GetNode<Bone2D>(path: "Hips/Spine/Chest/Arm" + side + "Upper/Arm" + side + "Lower/Hand"
                + side);
    }

    /// <summary>
    /// Gets the place in the hand now and the place on the ground. The longest line of the thing lies level there and
    /// points away from the body.
    /// </summary>
    private (Transform2D From, Transform2D To) Way(List<Polygon2D> held, Bone2D bone)
    {
        Transform2D from = _skeleton.GlobalTransform.AffineInverse() * bone.GlobalTransform
                * bone.GetSkeletonRest().AffineInverse();
        Vector2[] points = [.. held.SelectMany(selector: layer => layer.Polygon)];
        Vector2 middle = points.Aggregate(seed: Vector2.Zero, func: (sum, point) => sum + point) / points.Length;
        double across = 0;
        double along = 0;
        foreach (Vector2 point in points)
        {
            Vector2 away = point - middle;
            along += (away.X * away.X) - (away.Y * away.Y);
            across += 2 * away.X * away.Y;
        }

        var level = new Transform2D(rotation: (float)(-0.5 * Math.Atan2(y: across, x: along)), origin: Vector2.Zero);
        float lowest = points.Max(selector: point => (level * point).Y);
        Vector2 turned = level * middle;
        return (from, new Transform2D(rotation: level.Rotation,
                origin: new Vector2(x: (from * middle).X - turned.X, y: Sink - lowest)));
    }
}
