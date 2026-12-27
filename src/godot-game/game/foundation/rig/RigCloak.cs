using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Cloth;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The hanging part of a cloak. The rig has it as two skinned layers, the near side and the lining of the far side.
/// While somebody wears it, the layers leave the skeleton and follow one <see cref="ClothSheet"/>, whose upper edge
/// the shoulders hold. The cloth hangs, trails behind a runner, waves in the wind, tears when its wearer is hurt, and
/// falls with the body of a dead one. It is measured in units from the feet, forward and down. Main thread only.
/// </summary>
internal sealed class RigCloak
{
    internal RigCloak(Node2D rig, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _skeleton = rig.GetNode<Node2D>(path: "Skeleton");
        _chest = rig.GetNode<Bone2D>(path: "Skeleton/Hips/Spine/Chest");
        _rest = _chest.GetSkeletonRest().AffineInverse();
        foreach (Node child in rig.GetNode<Node2D>(path: "Art").GetChildren())
        {
            if (child is Polygon2D layer && layer.HasMeta(name: "cloth"))
            {
                _layers.Add(item: (layer, layer.Polygon[0]));
                _cut = Cut(layer: layer, columns: layer.GetMeta(name: "cloth").AsInt32());
            }
            else if (child is Polygon2D pack && pack.GetMeta(name: "slot", @default: "").AsString() is "backpack")
            {
                string item = pack.GetMeta(name: "item").AsString();
                _packs[item] = Math.Min(val1: _packs.GetValueOrDefault(key: item),
                        val2: pack.Polygon.Min(selector: point => point.X) / RigPixels);
            }
        }
    }

    /// <summary>Gets the cloth that somebody wears; none without a cloak.</summary>
    internal ClothSheet? Sheet => _sheet;

    /// <summary>
    /// Follows what the character wears. A cloak that is put on is whole; one that is worn already keeps its holes.
    /// Over a backpack it is wider, so it hangs down behind the pack.
    /// </summary>
    internal void Wear(ImmutableArray<EquipmentProjectionLayer> layers)
    {
        _gateway.RequireThread();
        if (_cut is null || !layers.Any(predicate: layer => layer.Slot is RigLayers.Cloak))
        {
            _sheet = null;
            return;
        }

        float back = layers.Where(predicate: layer => layer.Slot is "backpack").Sum(selector: layer =>
                _packs.GetValueOrDefault(key: layer.Item));
        float room = Math.Max(val1: 0, val2: _cut.Points[0].X - back);
        if (_sheet is not null && Math.Abs(value: room - _room) < 0.001f)
        {
            return;
        }

        var sheet = new ClothSheet(shape: Widened(cut: _cut, room: room), settings: _settings);
        if (_sheet is { } before)
        {
            sheet.Replace(other: before);
        }
        else
        {
            _at = null;
        }

        (_sheet, _room, _drawn, _still) = (sheet, room, -1, 0);
        foreach ((Polygon2D layer, _) in _layers)
        {
            layer.Skeleton = new NodePath(path: "");
        }
    }

    /// <summary>
    /// Goes on with the cloth that lay on a body when a figure last showed it. A body that lies in another way since
    /// then keeps only its holes, and the cloth is laid on it anew.
    /// </summary>
    internal void Resume(ClothSheet? cloth, bool moved)
    {
        _gateway.RequireThread();
        if (_sheet is not { } sheet || cloth is null)
        {
            return;
        }

        if (moved)
        {
            sheet.Replace(other: cloth);
            return;
        }

        (_sheet, _drawn, _still) = (cloth, -1, double.PositiveInfinity);
        Draw(sheet: cloth);
    }

    /// <summary>
    /// Moves the cloth on after the skeleton took its pose. The place is the one of the feet in pixels of the world
    /// layer, and the time is that of the world in milliseconds. The ground is so many pixels of the rig below the
    /// feet. On a body that lies still, the cloth settles for a moment and then lies still too.
    /// </summary>
    internal void Show(RigFrame frame, Vector2 at, long elapsed, double ground = 0, bool lies = false)
    {
        _gateway.RequireThread();
        if (_sheet is not { } sheet)
        {
            return;
        }

        if (lies && _still > StillSeconds)
        {
            _at = at;
            return;
        }

        _still = lies ? _still + frame.Delta : 0;
        _floor = (float)ground / RigPixels;
        Vector2 way = ((at - _at) ?? Vector2.Zero) / FoundationSpectator.PixelsPerUnit;
        System.Numerics.Matrix3x2 pose = Pose();
        ImmutableArray<System.Numerics.Vector2> held = [.. sheet.Shape.Pins.Select(selector: pin =>
                System.Numerics.Vector2.Transform(position: sheet.Shape.Points[pin], matrix: pose))];
        bool anew = _at is null || way.Length() > Leap;
        _at = at;
        if (anew)
        {
            Pin(sheet: sheet, to: held, share: 1);
            sheet.Hang(pose: frame.Dead ? pose : null);
            for (int step = 0; step < (lies ? LateSteps : 1); step++)
            {
                sheet.Step(step: Step(frame: frame, seconds: First, time: (elapsed / 1000.0) + (step * First),
                        rush: 0));
            }

            _still = lies ? double.PositiveInfinity : 0;
        }
        else
        {
            Move(sheet: sheet, frame: frame, held: held, way: new System.Numerics.Vector2(x: way.X * frame.Facing,
                    y: way.Y), time: elapsed / 1000.0);
        }

        Hurt(sheet: sheet, flinch: frame.Flinch);
        Draw(sheet: sheet);
    }

    private const float RigPixels = 128;

    /// <summary>A longer way in one frame is a new place, in units.</summary>
    private const float Leap = 3;

    /// <summary>The first step of a cloth that hangs anew, which lifts it to the ground, in seconds.</summary>
    private const float First = 1 / 120f;

    /// <summary>In so many first steps the cloak of a body settles that lay there before anybody saw it.</summary>
    private const int LateSteps = 180;

    /// <summary>How long the cloak of a body that lies still goes on to settle.</summary>
    private const double StillSeconds = 3;

    /// <summary>How far every part of the cloth swings before the place where the shoulders hold it.</summary>
    private const float Front = 0.06f;

    /// <summary>How far the upper edge falls toward the back over a backpack, for each unit it is wider.</summary>
    private const float Slope = 0.35f;
    private const float HoleRadius = 0.055f;

    /// <summary>Blows tear no more holes when this part of the cloak is gone.</summary>
    private const float MostTorn = 0.2f;

    private static readonly ClothSettings _settings = new()
    {
        Drag = 3.4f,
        Flutter = 0.55f,
        Rounds = 6,
        Crush = 0.6f,
        Break = float.PositiveInfinity,
        WeakBreak = 2.4f,
    };

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _skeleton;
    private readonly Bone2D _chest;
    private readonly Transform2D _rest;

    /// <summary>
    /// The layers with the first point of each at rest: the lining is the same cloth a little behind.
    /// </summary>
    private readonly List<(Polygon2D Layer, Vector2 First)> _layers = [];

    /// <summary>How far each backpack reaches to the back, in units.</summary>
    private readonly Dictionary<string, float> _packs = new(comparer: StringComparer.Ordinal);
    private readonly ClothShape? _cut;
    private ClothSheet? _sheet;
    private float _room;
    private bool _flinching;
    private int _flinches;
    private int _drawn = -1;
    private float _floor;
    private double _still;
    private Vector2? _at;

    private void Move(ClothSheet sheet, RigFrame frame, ImmutableArray<System.Numerics.Vector2> held,
            System.Numerics.Vector2 way, double time)
    {
        (int count, float each) = ClothStep.Divide(seconds: frame.Delta);
        for (int index = 0; index < count; index++)
        {
            sheet.Carry(by: way / count);
            Pin(sheet: sheet, to: held, share: 1f / (count - index));
            sheet.Step(step: Step(frame: frame, seconds: each, time: time, rush: way.Length() / (each * count)));
        }

        if (count == 0)
        {
            sheet.Carry(by: way);
            Pin(sheet: sheet, to: held, share: 1);
        }
    }

    /// <summary>Gets one step of the air round the wearer. Only the cloak of somebody who falls swings to the front.
    /// </summary>
    private ClothStep Step(RigFrame frame, float seconds, double time, float rush)
    {
        return new ClothStep
        {
            Seconds = seconds,
            Time = time,
            Origin = new System.Numerics.Vector2(x: _at?.X ?? 0, y: _at?.Y ?? 0) / FoundationSpectator.PixelsPerUnit,
            Facing = frame.Facing,
            Rush = rush,
            Floor = _floor,
            Front = frame.Dead ? float.PositiveInfinity : Front,
        };
    }

    /// <summary>Tears a hole when a new pain starts, in the lower part and at another place each time.</summary>
    private void Hurt(ClothSheet sheet, double flinch)
    {
        bool starts = flinch > 0 && !_flinching;
        _flinching = flinch > 0;
        if (!starts || sheet.Torn > sheet.Shape.Cells.Length * MostTorn)
        {
            return;
        }

        _flinches++;
        int columns = sheet.Shape.Columns - 1;
        int rows = sheet.Shape.Rows - 1;
        int row = (rows / 3) + (_flinches * 5 % (rows - (rows / 3)));
        (int first, _, int third, _) = sheet.Shape.Corners(cell: (row * columns) + (_flinches * 3 % columns));
        _ = sheet.Pierce(at: (sheet.Points[first] + sheet.Points[third]) / 2, radius: HoleRadius,
                velocity: new System.Numerics.Vector2(x: -3, y: -1));
    }

    private void Draw(ClothSheet sheet)
    {
        _gateway.RequireThread();
        var points = new Vector2[sheet.Points.Length];
        var shades = new Color[points.Length];
        (int columns, int rows) = (sheet.Shape.Columns, sheet.Shape.Rows);
        for (int point = 0; point < points.Length; point++)
        {
            points[point] = new Vector2(x: sheet.Points[point].X, y: sheet.Points[point].Y) * RigPixels;
            int cell = (Math.Min(val1: point / columns, val2: rows - 2) * (columns - 1))
                    + Math.Min(val1: point % columns, val2: columns - 2);
            float light = ClothShade.Of(sheet: sheet, cell: cell);
            shades[point] = new Color(r: light, g: light, b: light, a: sheet.Presence(point: point));
        }

        foreach ((Polygon2D layer, Vector2 first) in _layers)
        {
            Vector2 behind = first - _layers[^1].First;
            layer.Polygon = [.. points.Select(selector: point => point + behind)];
            layer.VertexColors = [.. shades.Select(selector: shade => shade * layer.Color)];
            if (_drawn != sheet.Version)
            {
                layer.Polygons = Triangles(sheet: sheet);
            }
        }

        _drawn = sheet.Version;
    }

    /// <summary>
    /// Gets two triangles for every cell that is there. A triangle can turn over without a gap, a square cannot.
    /// </summary>
    private static Godot.Collections.Array Triangles(ClothSheet sheet)
    {
        var triangles = new Godot.Collections.Array();
        for (int cell = 0; cell < sheet.Shape.Cells.Length; cell++)
        {
            if (sheet.Shows(cell: cell))
            {
                (int first, int second, int third, int fourth) = sheet.Shape.Corners(cell: cell);
                triangles.Add(item: new[] { first, second, third });
                triangles.Add(item: new[] { first, third, fourth });
            }
        }

        return triangles;
    }

    /// <summary>Gets how the chest, which holds the upper edge, has turned and moved from its place at rest.</summary>
    private System.Numerics.Matrix3x2 Pose()
    {
        _gateway.RequireThread();
        Transform2D pose = _chest.GetRelativeTransformToParent(parent: _skeleton) * _rest;
        return new System.Numerics.Matrix3x2(m11: pose.X.X, m12: pose.X.Y, m21: pose.Y.X, m22: pose.Y.Y,
                m31: pose.Origin.X / RigPixels, m32: pose.Origin.Y / RigPixels);
    }

    /// <summary>Moves the held points a share of the way to their new places.</summary>
    private static void Pin(ClothSheet sheet, ImmutableArray<System.Numerics.Vector2> to, float share)
    {
        for (int index = 0; index < to.Length; index++)
        {
            int point = sheet.Shape.Pins[index];
            sheet.Pin(point: point, at: System.Numerics.Vector2.Lerp(value1: sheet.Points[point], value2: to[index],
                    amount: share));
        }
    }

    /// <summary>Gets the cloth with room for a pack: the more a point is at the back, the farther it moves.</summary>
    private static ClothShape Widened(ClothShape cut, float room)
    {
        return cut with
        {
            Points = [.. cut.Points.Select(selector: (point, index) => point + (new System.Numerics.Vector2(x: -room,
                    y: room * Slope) * (1 - (index % cut.Columns / (cut.Columns - 1f)))))],
        };
    }

    private static ClothShape Cut(Polygon2D layer, int columns)
    {
        Vector2[] points = layer.Polygon;
        return new ClothShape
        {
            Columns = columns,
            Rows = points.Length / columns,
            Points = [.. points.Select(selector: point => new System.Numerics.Vector2(x: point.X, y: point.Y)
                    / RigPixels)],
            Cells = [.. Enumerable.Repeat(element: true, count: (columns - 1) * ((points.Length / columns) - 1))],
            Pins = [.. Enumerable.Range(start: 0, count: columns)],
        };
    }
}
