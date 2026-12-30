using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The layers of one rig that depend on the actor: what it wears and holds, the work tool, the nocked arrow, the pack
/// that hangs in front, the expression, and the things that fall out of dying hands. A slot shows one item at a time.
/// </summary>
internal sealed class RigLayers
{
    /// <summary>The slot of the cloak.</summary>
    internal const string Cloak = "cloak";

    /// <summary>The colour that darkens a worn layer whose item is broken.</summary>
    internal static readonly Color BrokenTint = new(r: 0.55f, g: 0.5f, b: 0.5f);

    internal RigLayers(Node2D rig, MainThreadGateway gateway,
            IReadOnlyDictionary<string, ImmutableArray<(double x, double y)>> outlines)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _outlines = outlines;
        Cloth = new RigCloak(rig: rig, gateway: gateway);
        foreach (Node child in rig.GetNode<Node2D>(path: "Art").GetChildren())
        {
            if (child is Polygon2D layer && layer.HasMeta(name: "slot"))
            {
                string slot = layer.GetMeta(name: "slot").AsString();
                string item = layer.GetMeta(name: "item").AsString();
                if (!_slots.TryGetValue(key: slot, value: out Dictionary<string, List<Polygon2D>>? items))
                {
                    items = new Dictionary<string, List<Polygon2D>>(comparer: StringComparer.Ordinal);
                    _slots.Add(key: slot, value: items);
                }

                if (!items.TryGetValue(key: item, value: out List<Polygon2D>? group))
                {
                    group = [];
                    items.Add(key: item, value: group);
                }

                group.Add(item: layer);
            }
            else if (child is Polygon2D skin)
            {
                _skin.Add(item: skin);
            }
        }

        _left = new RigDrops(rig: rig, gateway: gateway, side: "Back", outlines: outlines);
        _right = new RigDrops(rig: rig, gateway: gateway, side: "Front", outlines: outlines);
    }

    /// <summary>Gets the hanging part of a cloak.</summary>
    internal RigCloak Cloth { get; }

    /// <summary>Gets whether nothing falls any more out of the hands of the dead.</summary>
    internal bool Stopped => _left.Stopped && _right.Stopped;

    /// <summary>Gets where the things of the left and of the right hand lie.</summary>
    internal (RigPlace? left, RigPlace? right) Places => (_left.Place, _right.Place);

    /// <summary>Gets the pack that hangs on the back, or null without one.</summary>
    internal string? Pack => Held(slot: BackSlot) is null ? null : _worn[BackSlot];

    /// <summary>Gets a number that changes with everything that the rig shows or holds.</summary>
    internal int Version { get; private set; }

    /// <summary>Gets the item in a hand, or an empty text.</summary>
    internal string Item(bool right)
    {
        return _worn.GetValueOrDefault(key: right ? "right" : "left", defaultValue: "");
    }

    /// <summary>Gets the picture of what a hand holds, or null.</summary>
    internal Polygon2D? Weapon(bool right)
    {
        _gateway.RequireThread();
        return Held(slot: right ? "right" : "left") is [{ } piece, ..] ? piece : null;
    }

    /// <summary>Gets the picture that shows a hand on top: the glove, or the bare arm.</summary>
    internal Polygon2D? Hand(bool right)
    {
        _gateway.RequireThread();
        string arm = right ? "_ArmFront" : "_ArmBack";
        return (Held(slot: "gloves") ?? _skin).Find(match: piece => piece.Name.ToString().EndsWith(value: arm,
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// Gets the pictures of the skin, the face and the clothes that show now, without what the hands hold.
    /// </summary>
    internal IEnumerable<Polygon2D> Clothes()
    {
        _gateway.RequireThread();
        return _skin.Concat(second: _shown.Where(predicate: row => row.Key is not ("left" or "right" or "tool"
                or "left-arrow" or "right-arrow" or "crown")).SelectMany(selector: row => _slots[row.Key][row.Value]));
    }

    /// <summary>Puts on what the actor wears; a broken piece is darker. What the hands hold can be put away.</summary>
    internal void Wear(ImmutableArray<EquipmentProjectionLayer> layers, bool crowned)
    {
        _gateway.RequireThread();
        Version++;
        _worn.Clear();
        foreach (EquipmentProjectionLayer layer in layers)
        {
            _worn[layer.Slot] = layer.Item;
            if (_slots.TryGetValue(key: layer.Slot, value: out Dictionary<string, List<Polygon2D>>? items)
                    && items.TryGetValue(key: layer.Item, value: out List<Polygon2D>? group))
            {
                foreach (Polygon2D piece in group)
                {
                    piece.SelfModulate = layer.Broken ? BrokenTint : Colors.White;
                }
            }
        }

        foreach (string slot in _slots.Keys)
        {
            if (slot is not ("tool" or "left-arrow" or "right-arrow" or Expression or PackFront or "crown"))
            {
                Put(slot: slot, item: _worn.GetValueOrDefault(key: slot));
            }
        }

        Put(slot: "crown", item: crowned ? "crown" : null);
        Cloth.Wear(layers: layers);
    }

    /// <summary>Shows what the hands and the face do in this frame.</summary>
    internal void Show(RigFrame frame)
    {
        _gateway.RequireThread();
        string? pack = _worn.GetValueOrDefault(key: BackSlot);
        Put(slot: BackSlot, item: frame.PackFront ? null : pack);
        Put(slot: PackFront, item: frame.PackFront ? pack : null);
        Put(slot: "left", item: frame.HideLeft ? null : _worn.GetValueOrDefault(key: "left"));
        Put(slot: "right", item: frame.HideRight ? frame.Food : _worn.GetValueOrDefault(key: "right"));
        Put(slot: "tool", item: frame.Tool);
        Put(slot: "left-arrow", item: frame.LeftArrow ? Arrow : null);
        Put(slot: "right-arrow", item: frame.RightArrow ? Arrow : null);
        Put(slot: Expression, item: frame.Expression);
    }

    /// <summary>Lets go what the hands of a dead body hold, and moves what already falls on by some seconds.</summary>
    internal void Drop(RigFall fall, double seconds)
    {
        _gateway.RequireThread();
        Drop(drops: _left, slot: "left", fall: fall, seconds: seconds);
        Drop(drops: _right, slot: "right", fall: fall, seconds: seconds);
    }

    /// <summary>Gets the corners of the pack on the back, in the space of the rig; none without a pack.</summary>
    internal ImmutableArray<(double x, double y)> PackCorners()
    {
        _gateway.RequireThread();
        return Held(slot: BackSlot) is [{ } layer, ..]
                ? _outlines.GetValueOrDefault(key: layer.Name.ToString(), defaultValue: []) : [];
    }

    private const string Arrow = "IT-02";
    private const string Expression = "expression";
    private const string BackSlot = "backpack";
    private const string PackFront = "backpack-front";

    private readonly MainThreadGateway _gateway;
    private readonly IReadOnlyDictionary<string, ImmutableArray<(double x, double y)>> _outlines;
    private readonly RigDrops _left;
    private readonly RigDrops _right;
    private readonly Dictionary<string, Dictionary<string, List<Polygon2D>>> _slots =
            new(comparer: StringComparer.Ordinal);

    /// <summary>The pictures of the bare body, which always show.</summary>
    private readonly List<Polygon2D> _skin = [];
    private readonly Dictionary<string, string> _worn = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, string> _shown = new(comparer: StringComparer.Ordinal);

    private void Drop(RigDrops drops, string slot, RigFall fall, double seconds)
    {
        _gateway.RequireThread();
        drops.Advance(seconds: seconds);
        List<Polygon2D>? held = Held(slot: slot);
        drops.Follow(item: held is null ? null : _worn[slot], layers: held, fall: fall);
    }

    private List<Polygon2D>? Held(string slot)
    {
        return _worn.TryGetValue(key: slot, value: out string? item)
                && _slots.TryGetValue(key: slot, value: out Dictionary<string, List<Polygon2D>>? items)
                ? items.GetValueOrDefault(key: item) : null;
    }

    /// <summary>Shows one item of a slot, or none; a slot that already shows it costs nothing.</summary>
    private void Put(string slot, string? item)
    {
        string? shown = _shown.GetValueOrDefault(key: slot);
        if (StringComparer.Ordinal.Equals(x: shown, y: item)
                || !_slots.TryGetValue(key: slot, value: out Dictionary<string, List<Polygon2D>>? items))
        {
            return;
        }

        Version++;
        Reveal(group: shown is null ? null : items.GetValueOrDefault(key: shown), visible: false);
        Reveal(group: item is null ? null : items.GetValueOrDefault(key: item), visible: true);
        if (item is null || !items.ContainsKey(key: item))
        {
            _ = _shown.Remove(key: slot);
        }
        else
        {
            _shown[slot] = item;
        }
    }

    private static void Reveal(List<Polygon2D>? group, bool visible)
    {
        foreach (Polygon2D layer in group ?? [])
        {
            layer.Visible = visible;
        }
    }
}
