using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Fight;

/// <summary>
/// The control column of the fight page: the situation, the speed, and the play, step and reset buttons. It reports
/// every change to the page.
/// </summary>
internal sealed class FightPanel
{
    internal const string Play = "Play";
    internal const string Step = "Step";
    internal const string Reset = "Reset";
    internal const string Situation = "Situation";
    internal const string Speed = "Speed";

    /// <summary>The upper edge of the column; the status line of the page has the room above it.</summary>
    internal const int Top = 34;

    /// <summary>The left edge of the column.</summary>
    internal const int Left = 390;

    /// <summary>The right edge of the column and of the page.</summary>
    internal const int Right = Left + Width;

    /// <summary>How wide the frame is that the hub draws around a page. The picture and its text stay inside.</summary>
    internal const int Frame = 8;

    /// <summary>The lower edge of the page.</summary>
    internal const int Bottom = 290;

    internal FightPanel(MainThreadGateway gateway, Action<string> pressed)
    {
        _gateway = gateway;
        _chosen = _ => pressed(obj: Situation);
        foreach (string id in new[] { Play, Step, Reset })
        {
            _actions.Add(key: id, value: () => pressed(obj: id));
        }
    }

    /// <summary>Gets the chosen situation.</summary>
    internal FightSituation Chosen
    {
        get
        {
            _gateway.RequireThread();
            return FightSituation.All[_selectors[Situation].Selected];
        }
    }

    /// <summary>Gets how fast the situation plays; 1 is the speed of the game.</summary>
    internal double Rate
    {
        get
        {
            _gateway.RequireThread();
            return _speeds[_selectors[Speed].Selected].Rate;
        }
    }

    internal void Build(Node2D root)
    {
        _gateway.RequireThread();
        var controls = new ScrollContainer
        {
            Name = "Controls",
            Position = new Vector2(x: Left, y: Top),
            Size = new Vector2(x: Width, y: Bottom - Top),
            FollowFocus = true,
        };
        root.AddChild(node: controls);
        var rows = new VBoxContainer { Name = "Slots", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        controls.AddChild(node: rows);
        AddSelector(parent: rows, id: Situation, values: FightSituation.All.Select(selector: row => row.Label));
        _selectors[Situation].ItemSelected += _chosen;
        foreach ((string id, string text) in new[] { (Play, "Play"), (Step, "Step 0.05 s"), (Reset, "Reset") })
        {
            var button = new Button { Name = id, Text = text, CustomMinimumSize = new Vector2(x: 220, y: 48) };
            button.Pressed += _actions[id];
            rows.AddChild(node: button);
            _buttons.Add(key: id, value: button);
        }

        AddSelector(parent: rows, id: Speed, values: _speeds.Select(selector: row => row.Label));
    }

    internal void Playing(bool playing)
    {
        _gateway.RequireThread();
        _buttons[Play].Text = playing ? "Pause" : "Play";
        _buttons[Step].Disabled = playing;
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        if (_selectors.TryGetValue(key: Situation, value: out OptionButton? situation))
        {
            situation.ItemSelected -= _chosen;
        }

        foreach ((string id, Button button) in _buttons)
        {
            button.Pressed -= _actions[id];
        }

        _selectors.Clear();
        _buttons.Clear();
    }

    private const int Width = 260;
    private static readonly (string Label, double Rate)[] _speeds = [("Normal", 1), ("Half", 0.5), ("Quarter", 0.25)];

    private readonly MainThreadGateway _gateway;
    private readonly OptionButton.ItemSelectedEventHandler _chosen;
    private readonly Dictionary<string, Action> _actions = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, OptionButton> _selectors = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _buttons = new(comparer: StringComparer.Ordinal);

    private void AddSelector(Node parent, string id, IEnumerable<string> values)
    {
        var row = new VBoxContainer { Name = id };
        parent.AddChild(node: row);
        row.AddChild(node: new Label { Name = "Label", Text = id });
        var control = new OptionButton { Name = "Select", CustomMinimumSize = new Vector2(x: 220, y: 48) };
        row.AddChild(node: control);
        foreach (string value in values)
        {
            control.AddItem(label: value);
        }

        _selectors.Add(key: id, value: control);
    }
}
