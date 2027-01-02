using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Draws the controls page inside the card of the menu: a row with two fields for each action, Reset and Back. The rows
/// lie in a scroll area that takes the height the window leaves and follows the focus. It decides nothing.
/// </summary>
internal sealed class RunMenuControlsPane
{
    internal RunMenuControlsPane(Control parent, MainThreadGateway gateway, ControlNames names, RunMenuCopy words,
            Action<ControlsPageSpot, bool> focus, Action<ControlsPageSpot> use)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _names = names;
        _focus = focus;
        _use = use;
        Group = new VBoxContainer
        {
            Name = "ControlsPage",
            CustomMinimumSize = new Vector2(x: PageWidth, y: 0),
            Visible = false,
        };
        Group.AddThemeConstantOverride(name: "separation", constant: 12);
        parent.AddChild(node: Group);
        _scroll = Scroll(parent: Group);
        _rows = Rows(parent: _scroll);
        foreach (ControlAction action in ControlBindings.Actions)
        {
            AddRow(action: action);
        }

        foreach (RunMenuEntry entry in new[] { RunMenuEntry.Reset, RunMenuEntry.Back })
        {
            AddButton(parent: Group, spot: new ControlsPageSpot(entry: entry), size: new Vector2(x: 0, y: ButtonHeight))
                    .Text = words.Entry(entry: entry, page: RunMenuPage.Controls, role: RunMenuRole.Solo,
                            on: false);
        }

        Group.VisibilityChanged += () => _shown = null;
    }

    internal VBoxContainer Group { get; }

    /// <summary>Gets the control at a place of the page.</summary>
    internal Control Target(ControlsPageSpot spot)
    {
        _gateway.RequireThread();
        return _controls[spot];
    }

    /// <summary>
    /// Writes the buttons in use and fits the rows into the window. <paramref name="card"/> is the frame that holds the
    /// whole page, so what it needs beside the rows is known, and <paramref name="tallest"/> is how high it may be.
    /// </summary>
    internal void Show(ControlsPageModel page, Control card, double tallest)
    {
        _gateway.RequireThread();
        foreach ((ControlsPageSpot spot, Button button) in _controls)
        {
            if (spot.Action is not { } action)
            {
                continue;
            }

            int? code = page.Settings.Current.Of(action: action).At(field: spot.Field);
            string? name = code is { } bound ? _names.Name(code: bound) : null;
            button.Text = page.Listening && spot == page.Spot ? Waiting : name ?? ControlCopy.Empty;
            button.AccessibilityName = _names.Copy.Field(action: action, field: spot.Field, button: name);
        }

        float beside = card.GetCombinedMinimumSize().Y - _scroll.CustomMinimumSize.Y;
        float room = (float)tallest - beside;
        _scroll.CustomMinimumSize = new Vector2(x: 0, y: Mathf.Floor(s: Math.Max(val1: RowHeight * LeastRows,
                val2: Math.Min(val1: room, val2: _rows.GetCombinedMinimumSize().Y))));
        Follow(spot: page.Spot);
    }

    private const int PageWidth = 680;
    private const int FieldWidth = 170;
    private const int FieldHeight = 40;
    private const int ButtonHeight = 48;
    /// <summary>The room around a field for its focus frame, which the scroll area would cut otherwise.</summary>
    private const int FrameRoom = 5;
    private const int RowHeight = FieldHeight + 2 * FrameRoom;
    private const int LeastRows = 3;
    private const string Waiting = "…";
    private readonly MainThreadGateway _gateway;
    private readonly ControlNames _names;
    private readonly Action<ControlsPageSpot, bool> _focus;
    private readonly Action<ControlsPageSpot> _use;
    private readonly ScrollContainer _scroll;
    private readonly VBoxContainer _rows;
    private readonly Dictionary<ControlsPageSpot, Button> _controls = [];
    private (ControlsPageSpot spot, float height, float rows)? _shown;

    private ScrollContainer Scroll(Control parent)
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleScroll.Slim(scroll: scroll, gateway: _gateway);
        parent.AddChild(node: scroll);
        return scroll;
    }

    private VBoxContainer Rows(Control parent)
    {
        _gateway.RequireThread();
        var rows = new VBoxContainer { Name = "Rows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride(name: "separation", constant: 0);
        parent.AddChild(node: rows);
        return rows;
    }

    private void AddRow(ControlAction action)
    {
        _gateway.RequireThread();
        var frame = new MarginContainer { Name = action + "Row", MouseFilter = Control.MouseFilterEnum.Pass };
        foreach (string side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
        {
            frame.AddThemeConstantOverride(name: side, constant: FrameRoom);
        }

        var row = new HBoxContainer { Name = "Row", MouseFilter = Control.MouseFilterEnum.Pass };
        row.AddThemeConstantOverride(name: "separation", constant: 12);
        row.AddChild(node: new Label
        {
            Name = "Name",
            Text = _names.Copy.Action(action: action),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            ThemeTypeVariation = "ControlLabel",
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.Fill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        });
        _rows.AddChild(node: frame);
        frame.AddChild(node: row);
        foreach (ControlField field in Enum.GetValues<ControlField>())
        {
            Button button = AddButton(parent: row, spot: new ControlsPageSpot(action: action, field: field),
                    size: new Vector2(x: FieldWidth, y: FieldHeight));
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
    }

    private Button AddButton(Control parent, ControlsPageSpot spot, Vector2 size)
    {
        _gateway.RequireThread();
        var button = new Button { Name = spot.Name, CustomMinimumSize = size };
        button.Pressed += () => _use(obj: spot);
        button.MouseEntered += () => _focus(arg1: spot, arg2: true);
        button.FocusEntered += () => _focus(arg1: spot, arg2: false);
        parent.AddChild(node: button);
        _controls[spot] = button;
        return button;
    }

    /// <summary>
    /// Scrolls to the row of the focus when the focus, the height of the scroll area or the height of the rows has
    /// changed. In between the mouse wheel can move the rows freely.
    /// </summary>
    private void Follow(ControlsPageSpot spot)
    {
        _gateway.RequireThread();
        (ControlsPageSpot spot, float height, float rows) shown = (spot, _scroll.Size.Y, _rows.Size.Y);
        if (_shown == shown)
        {
            return;
        }

        _shown = shown;
        if (spot.Action is { } action)
        {
            _scroll.EnsureControlVisible(control: _rows.GetChild<Control>(idx: (int)action));
        }
    }
}
