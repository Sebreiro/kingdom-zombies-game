using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Rig;

/// <summary>
/// The control column of the rig page: one selector each for the body, the clip and the facing, one selector per
/// equipment slot of the rig, and the play, step and reset buttons. It reports every change to the page.
/// </summary>
internal sealed class RigPanel
{
    internal const string Empty = "Empty";
    internal const string Play = "Play";
    internal const string Step = "Step";
    internal const string Reset = "Reset";

    /// <summary>The upper edge of the column; the status line of the page has the room above it.</summary>
    internal const int Top = 26;

    /// <summary>The right edge of the column and of the page.</summary>
    internal const int Right = Left + Width;

    internal RigPanel(MainThreadGateway gateway, Action changed, Action<string> pressed)
    {
        _gateway = gateway;
        _changed = _ => changed();
        foreach (string id in new[] { Play, Step, Reset })
        {
            _actions.Add(key: id, value: () => pressed(obj: id));
        }
    }

    internal void Build(Node2D root, RigFigure figure)
    {
        _gateway.RequireThread();
        var controls = new ScrollContainer
        {
            Name = "Controls",
            Position = new Vector2(x: Left, y: Top),
            Size = new Vector2(x: Width, y: 290 - Top),
            FollowFocus = true,
        };
        root.AddChild(node: controls);
        var slots = new VBoxContainer { Name = "Slots", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        controls.AddChild(node: slots);
        AddSelector(parent: slots, id: "Body", label: "Body", values: RigScenes.Bodies);
        AddSelector(parent: slots, id: "Animation", label: "Animation clip", values: figure.Clips());
        AddSelector(parent: slots, id: "Facing", label: "Facing", values: ["Right", "Left"]);
        foreach ((string id, string text) in new[] { (Play, "Play preview"), (Step, "Step frame"),
            (Reset, "Reset preview") })
        {
            var button = new Button { Name = id, Text = text, CustomMinimumSize = new Vector2(x: 220, y: 48) };
            button.Pressed += _actions[id];
            slots.AddChild(node: button);
            _buttons.Add(key: id, value: button);
        }

        (string Slot, string Item)[] layers = figure.Slots();
        foreach (string slot in layers.Select(selector: layer => layer.Slot).Distinct(
                comparer: StringComparer.Ordinal).OrderBy(keySelector: Rank))
        {
            _slots.Add(item: slot);
            AddSelector(parent: slots, id: slot, label: "Slot " + slot, values: [Empty, .. layers.Where(
                    predicate: layer => StringComparer.Ordinal.Equals(x: layer.Slot, y: slot))
                    .Select(selector: layer => layer.Item)]);
        }
    }

    internal string Selected(string id)
    {
        _gateway.RequireThread();
        OptionButton control = _selectors[id];
        return control.GetItemText(idx: control.Selected);
    }

    internal void Choose(string id, string value)
    {
        _gateway.RequireThread();
        if (!_selectors.TryGetValue(key: id, value: out OptionButton? control))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION_CONTROL " + id);
        }

        for (int index = 0; index < control.ItemCount; index++)
        {
            if (StringComparer.Ordinal.Equals(x: control.GetItemText(idx: index), y: value))
            {
                control.Select(idx: index);
                return;
            }
        }

        throw new InvalidDataException(message: "CHARACTER_OBLIGATION_SELECTOR " + id + " " + value);
    }

    internal void Clear()
    {
        _gateway.RequireThread();
        foreach (string slot in _slots)
        {
            _selectors[slot].Select(idx: 0);
        }

        _selectors["Facing"].Select(idx: 0);
    }

    /// <summary>
    /// Returns the chosen layers. A nocked arrow is left out while its hand does not hold the bow, because an arrow
    /// can only sit on a bow string.
    /// </summary>
    internal HashSet<(string Slot, string Item)> Worn()
    {
        _gateway.RequireThread();
        return [.. _slots.Select(selector: slot => (slot, Selected(id: slot))).Where(predicate: layer =>
                layer.Item2 is not Empty && !Stringless(slot: layer.slot))];
    }

    /// <summary>
    /// Locks the nocked arrow selector of each hand that does not hold the bow. The selector keeps its choice, so
    /// the arrow shows again when the bow returns to that hand.
    /// </summary>
    internal void LockArrows()
    {
        _gateway.RequireThread();
        foreach (string slot in _slots.Where(predicate: slot => slot.EndsWith(value: ArrowSuffix,
                comparisonType: StringComparison.Ordinal)))
        {
            _selectors[slot].Disabled = Stringless(slot: slot);
        }
    }

    internal void Playing(bool playing)
    {
        _gateway.RequireThread();
        _buttons[Play].Text = playing ? "Pause preview" : "Play preview";
        _buttons[Step].Disabled = playing;
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        foreach (OptionButton control in _selectors.Values)
        {
            control.ItemSelected -= _changed;
        }

        foreach ((string id, Button button) in _buttons)
        {
            button.Pressed -= _actions[id];
        }

        _selectors.Clear();
        _buttons.Clear();
    }

    private const int Left = 390;
    private const int Width = 260;
    private const string Bow = "IT-07";
    private const string ArrowSuffix = "-arrow";

    private static readonly string[] _order = ["headwear", "face", "torso", "legs", "armor", "gloves", "boots",
        "backpack", "backpack-front", "belt", "cloak", "left", "right", "left-arrow", "right-arrow", "tool", "crown",
        "expression"];

    private readonly MainThreadGateway _gateway;
    private readonly OptionButton.ItemSelectedEventHandler _changed;
    private readonly Dictionary<string, Action> _actions = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, OptionButton> _selectors = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _buttons = new(comparer: StringComparer.Ordinal);
    private readonly List<string> _slots = [];

    private static int Rank(string slot)
    {
        int index = Array.IndexOf(array: _order, value: slot);
        return index < 0 ? _order.Length : index;
    }

    /// <summary>Gets whether the slot is a nocked arrow whose hand does not hold the bow.</summary>
    private bool Stringless(string slot)
    {
        if (!slot.EndsWith(value: ArrowSuffix, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        string hand = slot[..^ArrowSuffix.Length];
        return !_selectors.ContainsKey(key: hand) || Selected(id: hand) is not Bow;
    }

    private void AddSelector(Node parent, string id, string label, IEnumerable<string> values)
    {
        var row = new VBoxContainer { Name = id };
        parent.AddChild(node: row);
        row.AddChild(node: new Label { Name = "Label", Text = label });
        var control = new OptionButton { Name = "Select", CustomMinimumSize = new Vector2(x: 220, y: 48) };
        row.AddChild(node: control);
        foreach (string value in values)
        {
            control.AddItem(label: value);
        }

        control.ItemSelected += _changed;
        _selectors.Add(key: id, value: control);
    }
}
