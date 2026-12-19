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
/// held layers the equipment names and applies a rig frame to the tree, which it advances by the game clock.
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
        Request(node: "Loco", input: frame.Loco, current: ref _loco);
        Request(node: "Act", input: frame.Act, current: ref _act);
        Request(node: "Full", input: frame.Full, current: ref _full);
        Parameter(name: "IdleSeek/seek_request", value: frame.IdleSeek);
        Parameter(name: "GaitSeek/seek_request", value: frame.GaitSeek);
        Parameter(name: "JumpSeek/seek_request", value: frame.JumpSeek);
        Parameter(name: "ActSeek/seek_request", value: frame.ActSeek);
        Parameter(name: "FullSeek/seek_request", value: frame.FullSeek);
        Parameter(name: "Gait/blend_position", value: frame.GaitBlend);
        Parameter(name: "BowFront/blend_amount", value: frame.BowDraw);
        Parameter(name: "BowBack/blend_amount", value: frame.BowDraw);
        Parameter(name: "UpperMix/blend_amount", value: frame.UpperMix);
        Parameter(name: "FullMix/blend_amount", value: frame.FullMix);
        Parameter(name: "Flinch/add_amount", value: frame.Flinch);
        _tree.Advance(delta: frame.Delta);
        Props(slot: "tool", item: frame.Tool);
        Props(slot: "left-arrow", item: frame.LeftArrow ? "IT-02" : null);
        Props(slot: "right-arrow", item: frame.RightArrow ? "IT-02" : null);
    }

    private const float WorldScale = 0.125f;

    private static readonly Color _brokenTint = new(r: 0.55f, g: 0.5f, b: 0.5f);

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _rig;
    private readonly AnimationTree _tree;
    private readonly Dictionary<(string Slot, string Item), List<Polygon2D>> _layers = [];
    private string? _loco;
    private string? _act;
    private string? _full;

    private void Request(string node, string? input, ref string? current)
    {
        if (input is null || StringComparer.Ordinal.Equals(x: input, y: current))
        {
            return;
        }

        _tree.Set(property: "parameters/" + node + "/transition_request", value: input);
        current = input;
    }

    private void Parameter(string name, double value)
    {
        _tree.Set(property: "parameters/" + name, value: (float)value);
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
