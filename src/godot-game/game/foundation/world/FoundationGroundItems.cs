using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Draws the items that lie on the ground, behind the characters. What somebody drops falls from the height of a hand
/// and comes to rest after a moment; from then on nothing moves it any more. An item falls the same way on every
/// computer, and one that lay there before is drawn where its fall would have ended.
/// </summary>
internal sealed class FoundationGroundItems : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _shown.Clear();
        _layer.GetParent()?.RemoveChild(node: _layer);
        _layer.QueueFree();
        _art.Dispose();
    }

    internal FoundationGroundItems(Node2D world, MainThreadGateway gateway, RigLibrary rigs)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _art = new FoundationGroundItemArt(gateway: gateway, rigs: rigs);
        _layer = new Node2D { Name = "GroundItems", ZIndex = CampWorldLayer.StuckArrows };
        world.AddChild(node: _layer);
    }

    /// <summary>Gets how many items are drawn and how many of them still fall.</summary>
    internal (int drawn, int falling) Report => (_shown.Count, _shown.Values.Count(predicate: item =>
            !item.Fall.Stopped));

    /// <summary>
    /// Shows what lies near the camera, which is a place in the world in subunits. The revision tells whether the world
    /// is a new one.
    /// </summary>
    internal void Project(EquipmentProjectionFrame frame, JsonElement? world, long revision, double camera)
    {
        _gateway.RequireThread();
        if (world is { } current && revision != _revision)
        {
            _revision = revision;
            _now = current.GetProperty(propertyName: "Elapsed").GetInt64();
            _items.Follow(world: current, elapsed: _now);
            _complete = false;
        }

        if (!_complete || Math.Abs(value: camera - _camera) > LongestView)
        {
            _camera = camera;
            _complete = Renew(frame: frame);
        }

        double seconds = Math.Clamp(value: (frame.Elapsed - _elapsed) / 1000.0, min: 0, max: LongestStep);
        _elapsed = frame.Elapsed;
        bool moved = _corner != (frame.Origin, frame.Ground);
        _corner = (frame.Origin, frame.Ground);
        foreach (Shown item in _shown.Values.Where(predicate: item => moved || !item.Fall.Stopped))
        {
            item.Fall.Advance(seconds: seconds);
            Place(item: item, frame: frame);
        }
    }

    /// <summary>
    /// The list of what is near is made anew when the view has moved by this many subunits. It reaches farther than
    /// the view.
    /// </summary>
    private const double LongestView = 2000;

    /// <summary>A longer frame than this lets an item fall only for this time, in seconds.</summary>
    private const double LongestStep = 0.25;

    /// <summary>An item that was dropped longer ago than this in milliseconds is drawn at rest.</summary>
    private const long SeenMilliseconds = 500;

    /// <summary>The scale of the rigs, and with it of everything they hold and drop.</summary>
    private const float RigWorldScale = 0.125f;

    /// <summary>How high above the ground a hand lets go, in pixels of the rig.</summary>
    private const double Hand = 100;

    /// <summary>
    /// How far apart the items of a pile start, and with which speeds and turns, in pixels of the rig.
    /// </summary>
    private const double Apart = 40;
    private const double Aside = 260;
    private const double Up = 90;
    private const double Spin = 10;

    /// <summary>How far a lying thing sinks into the line of the ground, in pixels of the rig.</summary>
    private const double Sink = 2;

    private readonly MainThreadGateway _gateway;
    private readonly FoundationGroundItemArt _art;
    private readonly Node2D _layer;
    private readonly LyingItems _items = new();
    private readonly Dictionary<string, Shown> _shown = new(comparer: StringComparer.Ordinal);
    private long _revision = long.MinValue;
    private long _elapsed;
    private long _now;
    private double _camera;

    /// <summary>The place in the world where the picture begins; lying items move only together with it.</summary>
    private (long origin, long ground) _corner;
    private bool _complete = true;

    /// <summary>
    /// Takes away what is gone or far away and adds what is new, for a short time of this frame. Gets whether nothing
    /// is left to add.
    /// </summary>
    private bool Renew(EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        LyingItem[] near = [.. _items.Current.Where(predicate: item => CrowdBudget.Near(x: item.At.x,
                camera: _camera))];
        var keys = near.Select(selector: item => item.Key).ToHashSet(comparer: StringComparer.Ordinal);
        foreach (string key in _shown.Keys.Where(predicate: key => !keys.Contains(item: key)).ToArray())
        {
            _layer.RemoveChild(node: _shown[key].Node);
            _shown[key].Node.QueueFree();
            _ = _shown.Remove(key: key);
        }

        ulong start = Time.GetTicksUsec();
        int made = 0;
        foreach (LyingItem item in near.Where(predicate: item => !_shown.ContainsKey(key: item.Key)))
        {
            if (!CrowdBudget.Builds(built: made, microseconds: Time.GetTicksUsec() - start))
            {
                return false;
            }

            Add(item: item, frame: frame);
            made++;
        }

        return true;
    }

    private void Add(LyingItem item, EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        var node = new Node2D { Scale = new Vector2(x: RigWorldScale, y: RigWorldScale) };
        FallingThing fall = Fall(item: item, picture: _art.Of(definition: item.Definition), node: node);
        if (item.DroppedAt is not { } dropped || _now - dropped > SeenMilliseconds)
        {
            fall.Settle();
        }

        var shown = new Shown { Node = node, Fall = fall, At = item.At };
        Place(item: shown, frame: frame);
        _layer.AddChild(node: node);
        _shown.Add(key: item.Key, value: shown);
    }

    /// <summary>
    /// Draws the item on its node and lets it go out of a hand. A kind without a picture falls unseen.
    /// </summary>
    private FallingThing Fall(LyingItem item, GroundItemPicture? picture, Node2D node)
    {
        _gateway.RequireThread();
        foreach ((Vector2[] corners, Vector2[] onSheet, Godot.Collections.Array faces) in picture?.Pieces ?? [])
        {
            node.AddChild(node: new Polygon2D
            {
                Texture = picture?.Sheet,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                Polygon = corners,
                UV = onSheet,
                Polygons = faces,
            });
        }

        double offset = RigBodies.Hash(text: item.Key) % 1000 / 1000.0;
        double[] chances = [.. Enumerable.Range(start: 0, count: 4).Select(selector: moment =>
                RigChance.Of(moment: moment, offset: offset, kind: 17) - 0.5)];
        return new FallingThing(outline: picture?.Outline ?? [(-4, -4), (4, -4), (4, 4), (-4, 4)],
                x: chances[0] * Apart, y: -Hand, angle: chances[1] * Math.PI,
                speed: (chances[2] * Aside, -Up), spin: chances[3] * Spin, ground: Sink);
    }

    private void Place(Shown item, EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        Vector2 pile = FoundationAppearanceCrowd.Point(frame: frame, position: item.At, gateway: _gateway);
        item.Node.Position = pile + (new Vector2(x: (float)item.Fall.Place.x, y: (float)item.Fall.Place.y)
                * RigWorldScale);
        item.Node.Rotation = (float)item.Fall.Angle;
    }

    /// <summary>An item that has its picture, with the place of its pile in the world in subunits.</summary>
    private sealed record Shown
    {
        internal required Node2D Node { get; init; }
        internal required FallingThing Fall { get; init; }
        internal required (double x, double y) At { get; init; }
    }
}
