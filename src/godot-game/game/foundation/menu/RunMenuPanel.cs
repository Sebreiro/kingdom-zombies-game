using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Draws the in-run menu: a dimmed world, a wood-framed card and one group of controls per page. Containers size
/// everything to its text, so longer translations grow the card and never overlap. It decides nothing; every use
/// goes to <see cref="RunMenuModel"/> through the callbacks. The focus callback also says whether the mouse pointer
/// caused it. The wood frames keep hard pixels; plain text is filtered, or it turns ragged in a larger window.
/// </summary>
internal sealed class RunMenuPanel : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _overlay.QueueFree();
    }

    internal RunMenuPanel(Control root, MainThreadGateway gateway, Action<RunMenuEntry, bool> focus,
            Action<RunMenuEntry> use, Action<SoundBus, int> turn, ControlNames names,
            Action<ControlsPageSpot, bool> focusField, Action<ControlsPageSpot> useField, FoundationCampCopy copy)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _focus = focus;
        _use = use;
        _turn = turn;
        Words = new RunMenuCopy(copy: copy, controls: names.Copy);
        _overlay = new Control
        {
            Name = "RunMenu",
            Theme = ResourceLoader.Load<Theme>(path: "res://assets/ui/InspectionTheme.tres")
                    ?? throw new InvalidDataException(message: "RUN_MENU_THEME_MISSING"),
            ZIndex = LayerZ,
            MouseFilter = Control.MouseFilterEnum.Stop,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Visible = false,
        };
        StyleFonts.Allow(gateway: gateway, theme: _overlay.Theme);
        root.AddChild(node: _overlay);
        _overlay.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _card = new PanelContainer { Name = "Card", CustomMinimumSize = new Vector2(x: CardWidth, y: 0) };
        VBoxContainer column = Column();
        _title = Line(parent: column, name: "Title", variation: "Heading");
        _note = Line(parent: column, name: "Note", variation: "Body");
        Gap(parent: column);
        _mainPane = new RunMenuMainPane(parent: column, gateway: gateway, focus: focus, use: use, words: Words);
        _groups[RunMenuPage.Main] = _mainPane.Group;
        foreach (RunMenuPage page in new[] { RunMenuPage.Sound, RunMenuPage.Picture, RunMenuPage.Leave })
        {
            _groups[page] = Group(parent: column, page: page);
        }

        _controlsPane = new RunMenuControlsPane(parent: column, gateway: gateway, names: names, words: Words,
                focus: focusField, use: useField);
        _groups[RunMenuPage.Controls] = _controlsPane.Group;
        _exitPane = new RunMenuExitPane(parent: column, gateway: gateway, focus: focus, use: use, words: Words);
        _groups[RunMenuPage.ExitFailed] = _exitPane.Group;
        _keys = Line(parent: column, name: "Keys", variation: "Body");
        _keys.Modulate = new Color(r: 1, g: 1, b: 1, a: 0.75f);
    }

    /// <summary>Gets whether the engine focus is on a control of this menu.</summary>
    internal bool Owns(Control? control)
    {
        _gateway.RequireThread();
        return control is not null && _overlay.IsAncestorOf(node: control);
    }

    /// <summary>Gets the place of the focused control in the window as x, y, width and height.</summary>
    internal int[] Area(RunMenuModel model)
    {
        _gateway.RequireThread();
        Rect2 rect = Target(model: model).GetGlobalRect();
        return [(int)rect.Position.X, (int)rect.Position.Y, (int)rect.Size.X, (int)rect.Size.Y];
    }

    internal void Hide()
    {
        _gateway.RequireThread();
        _overlay.Visible = false;
    }

    /// <summary>
    /// Shows the page and gives the engine focus to the model's entry when another control has it. The menu stays the
    /// last child of the scene root, because the engine finds the control under the mouse by that order.
    /// </summary>
    internal void Show(RunMenuModel model, RunMenuRole role, SoundSettings sound, RunMenuFacts facts,
            long now)
    {
        _gateway.RequireThread();
        if (model.Page is not { } page)
        {
            Hide();
            return;
        }

        _overlay.Visible = true;
        Node parent = _overlay.GetParent();
        int last = parent.GetChildCount() - 1;
        while (last > _overlay.GetIndex() && (string)parent.GetChild(idx: last).Name is "Notices" or "DefeatScreen")
        {
            last--;
        }

        if (last > _overlay.GetIndex())
        {
            parent.MoveChild(childNode: _overlay, toIndex: last);
        }

        _title.Text = Words.Title(page: page, role: role);
        WriteNote(model: model, page: page, role: role, sound: sound, facts: facts);
        _keys.Text = Words.Keys(page: page);
        _keys.Visible = _keys.Text.Length > 0;
        foreach ((RunMenuPage group, Control rows) in _groups)
        {
            rows.Visible = group == Shared(page: page);
        }

        double tallest = MenuCardPane.Put(overlay: _overlay, gateway: _gateway);
        if (page is RunMenuPage.Controls)
        {
            _controlsPane.Show(page: model.Controls, card: _card, tallest: tallest);
        }
        else if (page is RunMenuPage.Main or RunMenuPage.Settings)
        {
            _mainPane.Show(model: model, role: role, facts: facts, frame: (_card, tallest), now: now);
        }
        else if (page is RunMenuPage.Saving or RunMenuPage.ExitFailed)
        {
            _exitPane.Show(model: model, role: role, facts: facts);
        }
        else
        {
            foreach (RunMenuEntry entry in model.Entries)
            {
                Write(page: Shared(page: page), entry: entry, text: Words.Entry(entry: entry, page: page, role: role,
                        on: model.Picture.Current.Of(entry: entry) ?? sound.Current.Muted), sound: sound.Current,
                        focused: entry == model.Focused);
            }
        }

        Control target = Target(model: model);
        if (!target.HasFocus())
        {
            target.GrabFocus();
        }
    }

    private const int LayerZ = 57;
    private const int CardWidth = 520;
    private const int ButtonHeight = 48;
    private const int RowHeight = 40;
    private const int PercentWidth = 72;
    private const string LineSpacing = "line_spacing";

    /// <summary>Between the name of the run and the address of its host.</summary>
    private const int HostSpacing = 4;
    private const int TextSpacing = 5;
    private readonly MainThreadGateway _gateway;
    private readonly Action<RunMenuEntry, bool> _focus;
    private readonly Action<RunMenuEntry> _use;
    private readonly Action<SoundBus, int> _turn;
    private readonly Control _overlay;
    private readonly PanelContainer _card;
    private readonly RunMenuMainPane _mainPane;
    private readonly RunMenuControlsPane _controlsPane;
    private readonly RunMenuExitPane _exitPane;
    private readonly Label _title;
    private readonly Label _note;
    private readonly Label _keys;
    private readonly Dictionary<RunMenuPage, Control> _groups = [];
    private readonly Dictionary<(RunMenuPage page, RunMenuEntry entry), Control> _controls = [];
    private readonly Dictionary<RunMenuEntry, (Panel focus, Label name, Label percent)> _rows = [];

    /// <summary>Gets the texts of the pages.</summary>
    private RunMenuCopy Words { get; }

    /// <summary>
    /// Both confirmations use the same two controls, and the settings page shows some buttons of the main page. The
    /// two pages of the exit save are one group.
    /// </summary>
    private static RunMenuPage Shared(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Quit => RunMenuPage.Leave,
            RunMenuPage.Settings => RunMenuPage.Main,
            RunMenuPage.Saving => RunMenuPage.ExitFailed,
            _ => page,
        };
    }

    /// <summary>Gets the control that has the focus of the model.</summary>
    private Control Target(RunMenuModel model)
    {
        return model.Page switch
        {
            RunMenuPage.Controls => _controlsPane.Target(spot: model.Controls.Spot),
            RunMenuPage.Saving or RunMenuPage.ExitFailed => _exitPane.Target(model: model),
            RunMenuPage.Main or RunMenuPage.Settings when _mainPane.Owns(entry: model.Focused) =>
                _mainPane.Target(entry: model.Focused),
            { } page => _controls[(Shared(page: page), model.Focused)],
            null => _overlay,
        };
    }

    /// <summary>
    /// Writes the lines under the title. A failed save replaces the usual text, a host reads the name of the run and
    /// its address. What failed and an action without a button stand in the warning colour.
    /// </summary>
    private void WriteNote(RunMenuModel model, RunMenuPage page, RunMenuRole role, SoundSettings sound,
            RunMenuFacts facts)
    {
        _gateway.RequireThread();
        ControlsPageModel controls = model.Controls;
        ImmutableArray<ControlAction> unset = controls.Settings.Current.Unset;
        _note.Text = page switch
        {
            RunMenuPage.Controls => Words.Controls.Note(listening: controls.Listening ? controls.Spot.Action : null,
                    saveFailed: controls.Settings.SaveFailed, unset: unset),
            RunMenuPage.Sound when sound.SaveFailed => facts.Copy.Text(id: "menu.sound.save-failed"),
            RunMenuPage.Picture when model.Picture.SaveFailed => facts.Copy.Text(id: "menu.picture.save-failed"),
            RunMenuPage.Main when role is RunMenuRole.Host => RunMenuCopy.HostNote(facts: facts),
            _ => Words.Note(page: page, role: role, facts: facts),
        };
        int spacing = page is RunMenuPage.Main ? HostSpacing : TextSpacing;
        if (_note.GetThemeConstant(name: LineSpacing) != spacing)
        {
            _note.AddThemeConstantOverride(name: LineSpacing, constant: spacing);
        }

        bool failed = page is RunMenuPage.ExitFailed;
        StartLook.Warn(line: _title, wrong: failed, gateway: _gateway);
        StartLook.Warn(line: _note, wrong: failed || page switch
        {
            RunMenuPage.Controls => !controls.Listening && (controls.Settings.SaveFailed || !unset.IsEmpty),
            RunMenuPage.Sound => sound.SaveFailed,
            RunMenuPage.Picture => model.Picture.SaveFailed,
            _ => false,
        }, gateway: _gateway);
    }

    private VBoxContainer Column()
    {
        _gateway.RequireThread();
        var dim = new ColorRect
        {
            Name = "Dim",
            Color = new Color(r: 0.02f, g: 0.035f, b: 0.045f, a: 0.62f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _overlay.AddChild(node: dim);
        dim.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        var center = new CenterContainer { Name = "Center", MouseFilter = Control.MouseFilterEnum.Ignore };
        _overlay.AddChild(node: center);
        center.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        if (_overlay.Theme.GetStylebox(name: "panel", themeType: "PanelContainer").Duplicate() is StyleBox wood)
        {
            wood.SetContentMarginAll(offset: 8);
            _card.AddThemeStyleboxOverride(name: "panel", stylebox: wood);
        }

        center.AddChild(node: _card);
        var backing = new PanelContainer { Name = "Backing" };
        backing.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxFlat
        {
            BgColor = new Color(r: 0.094f, g: 0.145f, b: 0.169f, a: 0.97f),
            ContentMarginLeft = 32,
            ContentMarginRight = 32,
            ContentMarginTop = 24,
            ContentMarginBottom = 20,
        });
        _card.AddChild(node: backing);
        var column = new VBoxContainer { Name = "Column" };
        column.AddThemeConstantOverride(name: "separation", constant: 14);
        backing.AddChild(node: column);
        return column;
    }

    private Label Line(Control parent, string name, string variation)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            ThemeTypeVariation = variation,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
        parent.AddChild(node: label);
        return label;
    }

    /// <summary>Adds room for the focus frame between the note and the first control.</summary>
    private void Gap(Control parent)
    {
        _gateway.RequireThread();
        parent.AddChild(node: new Control { Name = "Gap", CustomMinimumSize = new Vector2(x: 0, y: 2) });
    }

    private VBoxContainer Group(Control parent, RunMenuPage page)
    {
        _gateway.RequireThread();
        var group = new VBoxContainer { Name = page + "Page", Visible = false };
        group.AddThemeConstantOverride(name: "separation", constant: page is RunMenuPage.Sound ? 6 : 12);
        parent.AddChild(node: group);
        foreach (RunMenuEntry entry in RunMenuModel.EntriesOf(page: page))
        {
            if (RunMenuModel.BusOf(entry: entry) is { } bus)
            {
                AddSlider(parent: group, page: page, entry: entry, bus: bus);
            }
            else
            {
                AddButton(parent: group, page: page, entry: entry);
            }
        }

        return group;
    }

    private void AddButton(Control parent, RunMenuPage page, RunMenuEntry entry)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = entry.ToString(),
            CustomMinimumSize = new Vector2(x: 0, y: ButtonHeight),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        button.Pressed += () => _use(obj: entry);
        parent.AddChild(node: button);
        Follow(control: button, page: page, entry: entry);
    }

    /// <summary>
    /// Adds one volume row. A slider has no focus style of its own, so the row shows the focus frame of the buttons.
    /// </summary>
    private void AddSlider(Control parent, RunMenuPage page, RunMenuEntry entry, SoundBus bus)
    {
        _gateway.RequireThread();
        var frame = new MarginContainer { Name = entry + "Row" };
        var ring = new Panel { Name = "Focus", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        ring.AddThemeStyleboxOverride(name: "panel", stylebox: _overlay.Theme.GetStylebox(name: "focus",
                themeType: "Button"));
        var padding = new MarginContainer { Name = "Padding", MouseFilter = Control.MouseFilterEnum.Pass };
        foreach (string side in new[] { "margin_left", "margin_right" })
        {
            padding.AddThemeConstantOverride(name: side, constant: 16);
        }

        var row = new HBoxContainer { Name = "Row", MouseFilter = Control.MouseFilterEnum.Pass };
        row.AddThemeConstantOverride(name: "separation", constant: 16);
        Label name = Cell(name: "Name", alignment: HorizontalAlignment.Left);
        Label percent = Cell(name: "Percent", alignment: HorizontalAlignment.Right);
        percent.CustomMinimumSize = new Vector2(x: PercentWidth, y: 0);
        var slider = new HSlider
        {
            Name = entry.ToString(),
            MinValue = SoundVolumes.Minimum,
            MaxValue = SoundVolumes.Maximum,
            Step = SoundVolumes.Step,
            FocusMode = Control.FocusModeEnum.All,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(x: 200, y: RowHeight),
        };
        slider.AddThemeStyleboxOverride(name: "slider", stylebox: Bar(color: new Color(r: 0.05f, g: 0.08f,
                b: 0.095f), border: 1));
        slider.AddThemeStyleboxOverride(name: "grabber_area", stylebox: Bar(color: new Color(r: 0.45f, g: 0.56f,
                b: 0.48f), border: 0));
        slider.AddThemeStyleboxOverride(name: "grabber_area_highlight", stylebox: Bar(color: new Color(r: 0.941f,
                g: 0.769f, b: 0.416f), border: 0));
        slider.ValueChanged += value => _turn(arg1: bus, arg2: (int)Math.Round(a: value));
        parent.AddChild(node: frame);
        frame.AddChild(node: ring);
        frame.AddChild(node: padding);
        padding.AddChild(node: row);
        row.AddChild(node: name);
        row.AddChild(node: slider);
        row.AddChild(node: percent);
        _rows[entry] = (ring, name, percent);
        frame.MouseEntered += () => _focus(arg1: entry, arg2: true);
        Follow(control: slider, page: page, entry: entry);
    }

    /// <summary>Builds one part of a slider's bar: the empty track with its outline or the filled part.</summary>
    private StyleBoxFlat Bar(Color color, int border)
    {
        _gateway.RequireThread();
        var bar = new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = new Color(r: 0.957f, g: 0.949f, b: 0.91f, a: 0.7f),
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        };
        bar.SetBorderWidthAll(width: border);
        return bar;
    }

    private Label Cell(string name, HorizontalAlignment alignment)
    {
        _gateway.RequireThread();
        return new Label
        {
            Name = name,
            ThemeTypeVariation = "ControlLabel",
            HorizontalAlignment = alignment,
            VerticalAlignment = VerticalAlignment.Center,
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
    }

    /// <summary>Keeps the control of an entry for its page. Two pages can have the same entry.</summary>
    private void Follow(Control control, RunMenuPage page, RunMenuEntry entry)
    {
        _gateway.RequireThread();
        _controls.Add(key: (page, entry), value: control);
        control.MouseEntered += () => _focus(arg1: entry, arg2: true);
        control.FocusEntered += () => _focus(arg1: entry, arg2: false);
    }

    private void Write(RunMenuPage page, RunMenuEntry entry, string text, SoundVolumes sound, bool focused)
    {
        _gateway.RequireThread();
        if (_controls[(page, entry)] is Button button)
        {
            button.Text = text;
            return;
        }

        (Panel ring, Label name, Label percent) = _rows[entry];
        if (RunMenuModel.BusOf(entry: entry) is not { } bus || _controls[(page, entry)] is not HSlider slider)
        {
            return;
        }

        name.Text = text;
        name.CustomMinimumSize = new Vector2(x: NameWidth(), y: 0);
        int value = sound.Percent(bus: bus);
        slider.SetValueNoSignal(value: value);
        slider.AccessibilityName = text;
        percent.Text = RunMenuCopy.Percent(percent: value);
        slider.Modulate = new Color(r: 1, g: 1, b: 1, a: sound.Muted ? 0.45f : 1);
        percent.Modulate = slider.Modulate;
        ring.Visible = focused;
    }

    /// <summary>Gets the width of the widest slider name, so every slider starts at the same place.</summary>
    private float NameWidth()
    {
        _gateway.RequireThread();
        return _rows.Values.Max(selector: row => row.name.GetThemeFont(name: "font").GetStringSize(text: row.name.Text,
                fontSize: row.name.GetThemeFontSize(name: "font_size")).X);
    }
}
