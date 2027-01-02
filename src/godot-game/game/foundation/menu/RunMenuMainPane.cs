using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Draws the main page and the settings page inside the card of the menu: one button for each entry that they can have,
/// and under Save game what happened to the save. A button shows only while the model lists its entry. They all lie in
/// one scroll area, which moves only when the card would be too high and follows the focus. It decides nothing.
/// </summary>
internal sealed class RunMenuMainPane
{
    internal RunMenuMainPane(Control parent, MainThreadGateway gateway, Action<RunMenuEntry, bool> focus,
            Action<RunMenuEntry> use, RunMenuCopy words)
    {
        gateway.RequireThread();
        _words = words;
        _gateway = gateway;
        _focus = focus;
        _use = use;
        Group = Margins(name: "MainPage", size: -FrameRoom);
        Group.Visible = false;
        parent.AddChild(node: Group);
        _scroll = Scroll(parent: Group);
        MarginContainer room = Margins(name: "Room", size: FrameRoom);
        room.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _scroll.AddChild(node: room);
        _rows = Rows(parent: room);
        _state = State();
        foreach (RunMenuEntry entry in RunMenuModel.EntriesOf(page: RunMenuPage.Main).Union(
                second: RunMenuModel.EntriesOf(page: RunMenuPage.Settings)))
        {
            AddButton(entry: entry);
        }

        Group.VisibilityChanged += () => _shown = null;
    }

    internal MarginContainer Group { get; }

    /// <summary>Gets whether the page has a control for this entry.</summary>
    internal bool Owns(RunMenuEntry entry)
    {
        return _controls.ContainsKey(key: entry);
    }

    /// <summary>Gets the control of an entry.</summary>
    internal Control Target(RunMenuEntry entry)
    {
        _gateway.RequireThread();
        return _controls[entry];
    }

    /// <summary>
    /// Writes the entries of the shown page and the state of the save, and keeps the card below its limit.
    /// <paramref name="frame"/> is the card that holds the whole page, so what it needs beside the rows is known, and
    /// how high it may be.
    /// </summary>
    internal void Show(RunMenuModel model, RunMenuRole role, RunMenuFacts facts,
            (Control card, double tallest) frame, long now)
    {
        _gateway.RequireThread();
        if (model.Page is not { } page)
        {
            return;
        }

        foreach ((RunMenuEntry entry, Button button) in _controls)
        {
            button.Visible = model.Entries.Contains(item: entry);
            button.Text = _words.Entry(entry: entry, page: page, role: role, on: false);
        }

        _state.Visible = model.Entries.Contains(item: RunMenuEntry.Save);
        (string text, bool error) = RunMenuCopy.SaveLine(facts: facts, seen: model.Seen, busy: model.Busy(now: now));
        _state.Text = text;
        _state.CustomMinimumSize = new Vector2(x: 0, y: _state.GetLineHeight());
        if (!error)
        {
            _state.RemoveThemeColorOverride(name: FontColor);
        }
        else if (!_state.HasThemeColorOverride(name: FontColor))
        {
            _state.AddThemeColorOverride(name: FontColor, color: StylePalette.WarningTint);
        }

        float beside = frame.card.GetCombinedMinimumSize().Y - _scroll.CustomMinimumSize.Y + 2 * FrameRoom;
        double height = RunMenuModel.ScrollHeight(rows: Mathf.Ceil(s: _rows.GetCombinedMinimumSize().Y),
                beside: beside, tallest: frame.tallest);
        _scroll.CustomMinimumSize = new Vector2(x: 0, y: Mathf.Floor(s: (float)height) + 2 * FrameRoom);
        Follow(entry: model.Focused);
    }

    private const string FontColor = "font_color";
    private const int ButtonHeight = 48;

    /// <summary>The room around a button for its focus frame, which the scroll area would cut otherwise.</summary>
    private const int FrameRoom = 5;
    private readonly RunMenuCopy _words;
    private readonly MainThreadGateway _gateway;
    private readonly Action<RunMenuEntry, bool> _focus;
    private readonly Action<RunMenuEntry> _use;
    private readonly ScrollContainer _scroll;
    private readonly VBoxContainer _rows;
    private readonly Label _state;
    private readonly Dictionary<RunMenuEntry, Button> _controls = [];
    private (RunMenuEntry entry, float height, float rows)? _shown;

    private static MarginContainer Margins(string name, int size)
    {
        var margins = new MarginContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Pass };
        foreach (string side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
        {
            margins.AddThemeConstantOverride(name: side, constant: size);
        }

        return margins;
    }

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
        var rows = new VBoxContainer { Name = "Rows" };
        rows.AddThemeConstantOverride(name: "separation", constant: 12);
        parent.AddChild(node: rows);
        return rows;
    }

    /// <summary>Makes the line that tells what happened to the save.</summary>
    private Label State()
    {
        _gateway.RequireThread();
        return new Label
        {
            Name = "SaveState",
            ThemeTypeVariation = "Body",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
    }

    private void AddButton(RunMenuEntry entry)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = entry.ToString(),
            CustomMinimumSize = new Vector2(x: 0, y: ButtonHeight),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        button.Pressed += () => _use(obj: entry);
        button.MouseEntered += () => _focus(arg1: entry, arg2: true);
        button.FocusEntered += () => _focus(arg1: entry, arg2: false);
        _rows.AddChild(node: button);
        _controls[entry] = button;
        if (entry is RunMenuEntry.Save)
        {
            _rows.AddChild(node: _state);
        }
    }

    /// <summary>
    /// Brings the button with the focus into view when the focus or the height of the scroll area has changed. In
    /// between the mouse wheel can move the rows freely.
    /// </summary>
    private void Follow(RunMenuEntry entry)
    {
        _gateway.RequireThread();
        Control rows = _scroll.GetChild<Control>(idx: 0);
        (RunMenuEntry entry, float height, float rows) shown = (entry, _scroll.Size.Y, rows.Size.Y);
        if (_shown != shown)
        {
            _shown = shown;
            float top = _controls[entry].GlobalPosition.Y - rows.GlobalPosition.Y;
            _scroll.ScrollVertical = (int)RunMenuRoom.Scroll(now: _scroll.ScrollVertical, top: top - FrameRoom,
                    bottom: top + _controls[entry].Size.Y + FrameRoom, visible: _scroll.Size.Y);
        }
    }
}
