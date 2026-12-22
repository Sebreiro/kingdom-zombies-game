using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// One rig instance in the world: the skeleton, its skinned layers and its animation tree. It shows the worn and
/// held layers the equipment names and applies a rig frame to the tree, which it advances by the game clock. A rig
/// outside the view keeps its last pose and is not animated, so only the characters on screen cost time; every clip
/// is positioned by the game clock, so the rig shows the right pose in the frame it comes back into view.
/// </summary>
internal sealed class RigActor : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _rig.GetParent()?.RemoveChild(node: _rig);
        _rig.QueueFree();
    }

    internal RigActor(Node2D root, MainThreadGateway gateway, RigLibrary library, string body)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _rig = library.Instantiate(body: body);
        _rig.Scale = new Vector2(x: WorldScale, y: WorldScale);
        root.AddChild(node: _rig);
        _tree = _rig.GetNode<AnimationTree>(path: "Tree");
        foreach (Node child in _rig.GetNode<Node2D>(path: "Art").GetChildren())
        {
            if (child is Polygon2D layer && layer.HasMeta(name: "slot"))
            {
                (string, string) key = (layer.GetMeta(name: "slot").AsString(), layer.GetMeta(name: "item").AsString());
                if (!_layers.TryGetValue(key: key, value: out List<Polygon2D>? group))
                {
                    group = [];
                    _layers.Add(key: key, value: group);
                }

                group.Add(item: layer);
            }
        }

        _tree.Active = true;
        _tree.Advance(delta: 0);
    }

    internal double Stride(string gait)
    {
        _gateway.RequireThread();
        return _rig.GetMeta(name: "stride_" + gait).AsDouble() / RigNames.RigPixelsPerUnit;
    }

    internal void Wear(ImmutableArray<EquipmentProjectionLayer> layers, bool crowned)
    {
        _gateway.RequireThread();
        var worn = layers.ToDictionary(keySelector: layer => (layer.Slot, layer.Item),
                elementSelector: layer => layer.Broken);
        if (crowned)
        {
            worn.Add(key: ("crown", "crown"), value: false);
        }

        foreach (((string slot, string item) key, List<Polygon2D> group) in _layers)
        {
            if (key.slot is "tool" or "left-arrow" or "right-arrow")
            {
                continue;
            }

            bool visible = worn.TryGetValue(key: key, value: out bool broken);
            foreach (Polygon2D layer in group)
            {
                layer.Visible = visible;
                layer.SelfModulate = broken ? _brokenTint : Colors.White;
            }
        }
    }

    internal void Show(RigFrame frame)
    {
        _gateway.RequireThread();
        _rig.Scale = new Vector2(x: frame.Facing * WorldScale, y: WorldScale);
        float screen = _rig.GetGlobalTransformWithCanvas().Origin.X;
        if (screen < -ViewMargin || screen > _rig.GetViewportRect().Size.X + ViewMargin)
        {
            return;
        }

        Request(node: _locoRequest, input: frame.Loco, current: ref _loco);
        Request(node: _actRequest, input: Renamed(clip: frame.Act), current: ref _act);
        Request(node: _fullRequest, input: frame.Full, current: ref _full);
        double[] values = [frame.IdleSeek, frame.GaitSeek, frame.JumpSeek, frame.ActSeek, frame.FullSeek,
            frame.GaitBlend, frame.BowDraw, frame.BowDraw, frame.UpperMix, frame.FullMix, frame.Flinch];
        for (int index = 0; index < values.Length; index++)
        {
            _tree.Set(property: _parameters[index], value: (float)values[index]);
        }

        _tree.Advance(delta: frame.Delta);
        Props(slot: "tool", item: frame.Tool);
        Props(slot: "left-arrow", item: frame.LeftArrow ? "IT-02" : null);
        Props(slot: "right-arrow", item: frame.RightArrow ? "IT-02" : null);
    }

    private const float WorldScale = 0.125f;
    private const float ViewMargin = 240;

    private static readonly StringName _locoRequest = "parameters/Loco/transition_request";
    private static readonly StringName _actRequest = "parameters/Act/transition_request";
    private static readonly StringName _fullRequest = "parameters/Full/transition_request";
    private static readonly StringName[] _parameters = ["parameters/IdleSeek/seek_request",
        "parameters/GaitSeek/seek_request", "parameters/JumpSeek/seek_request", "parameters/ActSeek/seek_request",
        "parameters/FullSeek/seek_request", "parameters/Gait/blend_position", "parameters/BowFront/blend_amount",
        "parameters/BowBack/blend_amount", "parameters/UpperMix/blend_amount", "parameters/FullMix/blend_amount",
        "parameters/Flinch/add_amount"];

    private static readonly Color _brokenTint = new(r: 0.55f, g: 0.5f, b: 0.5f);

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _rig;
    private readonly AnimationTree _tree;
    private readonly Dictionary<(string Slot, string Item), List<Polygon2D>> _layers = [];
    private string? _loco;
    private string? _act;
    private string? _full;

    // Temporary: the strike clips have new names and RigStrike does not know them yet.
    private static string? Renamed(string? clip)
    {
        return clip?.Split(separator: '_') switch
        {
            ["strike", string front, "none"] => "strike_right_" + front + "_a",
            ["strike", "none", string back] => "strike_left_" + back + "_a",
            ["strike", string front, string back] => "strike_both_" + front + "_" + back,
            _ => clip,
        };
    }

    private void Request(StringName node, string? input, ref string? current)
    {
        if (input is null || StringComparer.Ordinal.Equals(x: input, y: current))
        {
            return;
        }

        _tree.Set(property: node, value: input);
        current = input;
    }

    private void Props(string slot, string? item)
    {
        foreach (((string slot, string item) key, List<Polygon2D> group) in _layers.Where(predicate: entry =>
                StringComparer.Ordinal.Equals(x: entry.Key.Slot, y: slot)))
        {
            bool visible = StringComparer.Ordinal.Equals(x: key.item, y: item);
            foreach (Polygon2D layer in group)
            {
                layer.Visible = visible;
            }
        }
    }
}
