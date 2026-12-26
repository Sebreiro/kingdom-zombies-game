using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// What falls out of the hand of a dead body. The thing leaves the skeleton for good and falls on its own, so it comes
/// to lie on the ground beside the body and nothing stands upright out of a corpse. When the hand gets another item,
/// that one falls out of it too.
/// </summary>
internal sealed class RigDrops
{
    /// <summary>The side is Front for the right hand and Back for the left one.</summary>
    internal RigDrops(Node2D rig, MainThreadGateway gateway, string side,
            IReadOnlyDictionary<string, ImmutableArray<(double x, double y)>> outlines)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _outlines = outlines;
        _left = side is "Back";
        _skeleton = rig.GetNode<Skeleton2D>(path: "Skeleton");
        _hand = _skeleton.GetNode<Bone2D>(path: "Hips/Spine/Chest/Arm" + side + "Upper/Arm" + side + "Lower/Hand"
                + side);
    }

    /// <summary>Gets whether nothing falls any more.</summary>
    internal bool Stopped => _thing?.Stopped ?? true;

    /// <summary>Gets the thing that has fallen and where it lies.</summary>
    internal RigPlace? Place { get; private set; }

    /// <summary>
    /// Shows what the hand of the body holds: a new item starts to fall, or lies there at once. A null item means that
    /// the hand is empty.
    /// </summary>
    internal void Follow(string? item, List<Polygon2D>? layers, RigFall fall)
    {
        _gateway.RequireThread();
        if (StringComparer.Ordinal.Equals(x: item, y: _item))
        {
            return;
        }

        (_item, _layers, _thing, Place) = (item, layers ?? [], null, null);
        if (item is null || _layers.Count == 0)
        {
            return;
        }

        RigPlace? known = _left ? fall.Rest?.Left : fall.Rest?.Right;
        if (known is not null && StringComparer.Ordinal.Equals(x: known.Item, y: item))
        {
            Put(place: known);
            return;
        }

        _thing = Begin(fall: fall);
        if (fall.Late)
        {
            _thing.Settle();
        }

        Put(place: Lying(thing: _thing));
    }

    internal void Advance(double seconds)
    {
        _gateway.RequireThread();
        if (_thing is { Stopped: false } thing)
        {
            thing.Advance(seconds: seconds);
            Put(place: Lying(thing: thing));
        }
    }

    /// <summary>How far a lying thing sinks into the line of the ground, in pixels of the rig.</summary>
    private const double Sink = 2;

    /// <summary>How much of the speed of the hand the thing keeps, and what the opening hand adds to it.</summary>
    private const double Kept = 0.6;
    private const double Aside = 220;
    private const double Up = 60;
    private const double Spin = 12;

    private readonly MainThreadGateway _gateway;
    private readonly IReadOnlyDictionary<string, ImmutableArray<(double x, double y)>> _outlines;
    private readonly bool _left;
    private readonly Skeleton2D _skeleton;
    private readonly Bone2D _hand;
    private List<Polygon2D> _layers = [];
    private FallingThing? _thing;
    private string? _item;

    /// <summary>
    /// Lets the thing go where the hand has it now, with the speed of the hand and a turn of its own.
    /// </summary>
    private FallingThing Begin(RigFall fall)
    {
        Transform2D from = _skeleton.GlobalTransform.AffineInverse() * _hand.GlobalTransform
                * _hand.GetSkeletonRest().AffineInverse();
        (double x, double y)[] outline = [.. _layers.SelectMany(selector: layer => _outlines.GetValueOrDefault(
                key: layer.Name.ToString(), defaultValue: []))];
        if (outline.Length < 3)
        {
            outline = [.. _layers.SelectMany(selector: layer => layer.Polygon).Select(selector: point =>
                    ((double)point.X, (double)point.Y))];
        }

        Vector2 hand = _skeleton.GlobalTransform.AffineInverse() * _hand.GlobalPosition;
        (double x, double y) speed = fall.Push.At(x: hand.X, y: hand.Y - fall.Ground);
        int kind = _left ? 11 : 13;
        double aside = RigChance.Of(moment: 1, offset: fall.Offset, kind: kind) - 0.5;
        double spin = RigChance.Of(moment: 2, offset: fall.Offset, kind: kind) - 0.5;
        return new FallingThing(outline: Outline.Around(points: outline), x: from.Origin.X, y: from.Origin.Y,
                angle: from.Rotation, speed: ((speed.x * Kept) + (aside * Aside), (speed.y * Kept) - Up),
                spin: spin * Spin, ground: fall.Ground + Sink);
    }

    private RigPlace Lying(FallingThing thing)
    {
        return new RigPlace { Item = _item ?? "", X = thing.Place.x, Y = thing.Place.y, Angle = thing.Angle };
    }

    private void Put(RigPlace place)
    {
        Place = place;
        var at = new Transform2D(rotation: (float)place.Angle, origin: new Vector2(x: (float)place.X,
                y: (float)place.Y));
        foreach (Polygon2D layer in _layers)
        {
            if (!layer.Skeleton.IsEmpty)
            {
                layer.Skeleton = new NodePath(path: "");
            }

            layer.Transform = at;
        }
    }
}
