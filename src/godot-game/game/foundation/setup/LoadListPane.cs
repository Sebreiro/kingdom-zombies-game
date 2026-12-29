using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Draws one list of the Load screen. A row grows with its text, and the selected one is scrolled into view when it
/// changes. In between the mouse wheel moves the list freely. It decides nothing.
/// </summary>
internal sealed class LoadListPane
{
    /// <summary><paramref name="click"/> gets the number of a row that the mouse pressed.</summary>
    internal LoadListPane(string name, MainThreadGateway gateway, Action<int> click)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _click = click;
        Scroll = new ScrollContainer
        {
            Name = name,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FocusMode = Control.FocusModeEnum.None,
        };
        Scroll.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        _rows = Rows(parent: Scroll, gateway: gateway);
    }

    /// <summary>Gets the control with the place of the list.</summary>
    internal ScrollContainer Scroll { get; }

    /// <summary>Gets the control of the selected row, or null in an empty list.</summary>
    internal Control? Target => _selected < 0 ? null : _controls[_selected].box;

    /// <summary>Writes the rows. The selected one has the ring while the list has the focus.</summary>
    internal void Show(ImmutableArray<LoadRow> rows, bool focused)
    {
        _gateway.RequireThread();
        while (_controls.Count < rows.Length)
        {
            _controls.Add(item: Add(at: _controls.Count));
            _written.Add(item: null);
        }

        while (_controls.Count > rows.Length)
        {
            PanelContainer last = _controls[^1].box;
            _controls.RemoveAt(index: _controls.Count - 1);
            _written.RemoveAt(index: _controls.Count);
            _rows.RemoveChild(node: last);
            last.QueueFree();
        }

        _selected = -1;
        for (int at = 0; at < rows.Length; at++)
        {
            Write(at: at, row: rows[at], ring: focused && rows[at].Selected);
            _selected = rows[at].Selected ? at : _selected;
        }

        Follow();
    }

    private readonly MainThreadGateway _gateway;
    private readonly Action<int> _click;
    private readonly VBoxContainer _rows;
    private readonly List<(PanelContainer box, Label first, Label right, Label second)> _controls = [];

    /// <summary>What each row shows. A row is written again only when something of it has changed.</summary>
    private readonly List<(LoadRow row, bool ring, bool hovered)?> _written = [];

    /// <summary>The row under the mouse pointer, or -1.</summary>
    private int _hovered = -1;
    private int _selected = -1;
    private (int row, float top, float height, float room)? _followed;

    private static VBoxContainer Rows(ScrollContainer parent, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var rows = new VBoxContainer { Name = "Rows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride(name: "separation", constant: 8);
        parent.AddChild(node: rows);
        return rows;
    }

    private (PanelContainer box, Label first, Label right, Label second) Add(int at)
    {
        _gateway.RequireThread();
        var box = new PanelContainer
        {
            Name = at.ToString(provider: CultureInfo.InvariantCulture),
            FocusMode = Control.FocusModeEnum.All,
            MouseFilter = Control.MouseFilterEnum.Pass,
            CustomMinimumSize = new Vector2(x: 0, y: 64),
        };
        var lines = new VBoxContainer { Name = "Lines", MouseFilter = Control.MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride(name: "separation", constant: 4);
        var top = new HBoxContainer { Name = "Top", MouseFilter = Control.MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride(name: "separation", constant: 16);
        Label first = StartLook.Text(name: "First", size: 20, gateway: _gateway);
        first.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Label right = StartLook.Text(name: "Right", size: 16, gateway: _gateway, color: StylePalette.StartQuiet);
        right.AutowrapMode = TextServer.AutowrapMode.Off;
        Label second = StartLook.Text(name: "Second", size: 16, gateway: _gateway, color: StylePalette.StartQuiet);
        box.AddChild(node: lines);
        lines.AddChild(node: top);
        top.AddChild(node: first);
        top.AddChild(node: right);
        lines.AddChild(node: second);
        box.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                _click(obj: at);
            }
        };
        box.MouseEntered += () => _hovered = at;
        box.MouseExited += () => _hovered = _hovered == at ? -1 : _hovered;
        _rows.AddChild(node: box);
        return (box, first, right, second);
    }

    private void Write(int at, LoadRow row, bool ring)
    {
        _gateway.RequireThread();
        (PanelContainer box, Label first, Label right, Label second) = _controls[at];
        bool hovered = at == _hovered;
        if (_written[at] == (row, ring, hovered))
        {
            return;
        }

        _written[at] = (row, ring, hovered);
        first.Text = row.First;
        right.Text = row.Right;
        right.Visible = row.Right.Length > 0;
        second.Text = row.Second;
        box.AccessibilityName = row.First + ", " + row.Right + ", " + row.Second;
        Color quiet = hovered ? StylePalette.StartText : StylePalette.StartQuiet;
        right.AddThemeColorOverride(name: "font_color", color: quiet);
        second.AddThemeColorOverride(name: "font_color", color: row.Bad ? StylePalette.WarningTint : quiet);
        box.AddThemeStyleboxOverride(name: "panel", stylebox: StartLook.Row(selected: row.Selected, focused: ring,
                hovered: hovered));
    }

    /// <summary>Brings the selected row into view when it, its place or the size of the list has changed.</summary>
    private void Follow()
    {
        _gateway.RequireThread();
        if (Target is not { } target)
        {
            _followed = null;
            return;
        }

        (int row, float top, float height, float room) followed = (_selected, target.Position.Y, target.Size.Y,
                Scroll.Size.Y);
        if (_followed != followed)
        {
            _followed = followed;
            Scroll.EnsureControlVisible(control: target);
        }
    }
}
