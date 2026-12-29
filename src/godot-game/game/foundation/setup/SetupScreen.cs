using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Shows the settings of a run over the whole window before it starts. The model decides everything. This class draws
/// it, gives it each key and each click, and keeps the focus of the engine where the model has it.
/// </summary>
internal sealed class SetupScreen
{
    /// <summary><paramref name="back"/> leaves the screen.</summary>
    internal SetupScreen(RunTools tools, Action back)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        _copy = tools.Scene.Copy;
        _back = back;
        _screen = Cover(tools: tools);
        _title = AddText(name: "Title", size: 32, place: new Rect2(x: 80, y: 24, width: 1120, height: 48));
        Label label = AddText(name: "NameLabel", size: 16, place: new Rect2(x: 80, y: 80, width: 736, height: 24));
        label.Text = _copy.Text(id: "run-settings.name");
        _name = AddName();
        _hosted = AddText(name: "Hosted", size: 16, place: new Rect2(x: 832, y: 104, width: 368, height: 48));
        _hosted.Text = _copy.Text(id: "run-settings.hosted");
        AddRows();
        AddButton(target: SetupFocus.Start, text: "run-settings.start", left: 80, width: 240);
        AddButton(target: SetupFocus.Reset, text: "run-settings.reset", left: 336, width: 240);
        AddButton(target: SetupFocus.Back, text: "run-settings.back", left: 1056, width: 144);
        StartLook.Fill(button: _buttons[SetupFocus.Start], gateway: tools.Gateway);
    }

    /// <summary>Gets or sets what the screen shows. Without a model it is hidden.</summary>
    internal SetupModel? Model { get; set; }

    /// <summary>
    /// Uses a key while the screen shows. What a field needs for its text goes on to the field, and the mouse goes on
    /// to the controls.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _tools.Gateway.RequireThread();
        if (Model is not { } model || input is not InputEventKey key)
        {
            return false;
        }

        RunMenuKey? command = FoundationRunMenu.Command(key: key);
        bool field = model.Focus is not (SetupFocus.Start or SetupFocus.Reset or SetupFocus.Back);
        if (field && (key.Keycode is Key.Space || command is null or RunMenuKey.Clear or RunMenuKey.Lower
                or RunMenuKey.Raise))
        {
            return false;
        }

        if (!key.Echo)
        {
            _tools.Input.Set(key: (int)key.PhysicalKeycode, pressed: key.Pressed);
        }

        if (key.Pressed && command is { } used && (key.Echo ? used is not (RunMenuKey.Accept or RunMenuKey.Escape)
                : _tools.Input.FreshPress) && model.Press(key: used))
        {
            _back();
        }

        return true;
    }

    /// <summary>Draws the present state once per frame, or hides the screen.</summary>
    internal void Show()
    {
        _tools.Gateway.RequireThread();
        _screen.Visible = Model is not null;
        if (Model is not { } model)
        {
            return;
        }

        _title.Text = _copy.Text(id: model.Hosted ? "run-settings.title.new-hosted" : "run-settings.title.new-solo");
        _hosted.Visible = model.Hosted;
        _name.Editable = !model.Starting;
        if (!StringComparer.Ordinal.Equals(x: _name.Text, y: model.Form.Name))
        {
            _name.Text = model.Form.Name;
        }

        foreach (SetupRow row in model.Rows)
        {
            _rows[row.Setting].Show(row: row, enabled: !model.Starting);
        }

        _buttons[SetupFocus.Start].Disabled = !model.CanStart;
        _buttons[SetupFocus.Start].Text = _copy.Text(id: model.Starting ? "run-settings.starting"
                : "run-settings.start");
        _buttons[SetupFocus.Reset].Disabled = true;
        _buttons[SetupFocus.Back].Disabled = model.Starting;
        TakeFocus(model: model);
    }

    private const int HalfWidth = 640;
    private const int LongestText = 1000;
    private static readonly ImmutableArray<(RunSetting setting, string id, string? unit, string? group)> _texts =
    [
        (RunSetting.StartNight, "start-night", null, "start"),
        (RunSetting.DayLength, "day-length", "minutes", "day"),
        (RunSetting.NightLength, "night-length", "minutes", null),
        (RunSetting.StageDays, "stage-days", "days", "zombies"),
        (RunSetting.NightWaves, "night-waves", "percent", null),
        (RunSetting.RetaliationWaves, "retaliation-waves", "percent", null),
    ];
    private readonly RunTools _tools;
    private readonly FoundationCampCopy _copy;
    private readonly Action _back;
    private readonly Control _screen;
    private readonly Label _title;
    private readonly Label _hosted;
    private readonly LineEdit _name;
    private readonly Dictionary<RunSetting, SetupRowPane> _rows = [];
    private readonly Dictionary<SetupFocus, Button> _buttons = [];

    private static Control Cover(RunTools tools)
    {
        tools.Gateway.RequireThread();
        var screen = new Control { Name = "Setup", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        tools.Root.AddChild(node: screen);
        screen.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return screen;
    }

    private static RunSetting Setting(SetupFocus target)
    {
        return Enum.Parse<RunSetting>(value: target.ToString());
    }

    /// <summary>Gives the focus of the engine to the control that the model names.</summary>
    private void TakeFocus(SetupModel model)
    {
        _tools.Gateway.RequireThread();
        Control target = _buttons.TryGetValue(key: model.Focus, value: out Button? button) ? button
                : model.Focus is SetupFocus.Name ? _name : _rows[Setting(target: model.Focus)].Field;
        if (!target.HasFocus())
        {
            target.GrabFocus();
        }

        if (target is LineEdit { Editable: true } field && !field.IsEditing())
        {
            field.Edit();
        }
    }


    /// <summary>Adds the headings and the rows in an area that scrolls when a text needs more room.</summary>
    private void AddRows()
    {
        _tools.Gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "Rows",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FocusMode = Control.FocusModeEnum.None,
        };
        Place(control: scroll, place: new Rect2(x: 80, y: 168, width: 736, height: 464));
        var rows = new VBoxContainer { Name = "List", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride(name: "separation", constant: 0);
        scroll.AddChild(node: rows);
        foreach ((RunSetting setting, string id, string? unit, string? group) in _texts)
        {
            if (group is not null)
            {
                Label heading = StartLook.Text(name: group, size: 24, gateway: _tools.Gateway);
                heading.Text = _copy.Text(id: "run-settings.group." + group);
                rows.AddChild(node: heading);
            }

            SetupFocus target = Enum.Parse<SetupFocus>(value: setting.ToString());
            _rows[setting] = new SetupRowPane(parent: rows, name: setting.ToString(),
                    label: _copy.Text(id: "run-settings." + id), unit: unit is null ? ""
                            : _copy.Text(id: "run-settings.unit." + unit), copy: _copy, gateway: _tools.Gateway,
                    type: text => Model?.Form.Type(row: setting, text: text), look: () => Model?.Look(target: target));
        }
    }

    /// <summary>Puts a control at its place in a view of 1280 x 720. A wider window keeps it in the middle.</summary>
    private void Place(Control control, Rect2 place)
    {
        _tools.Gateway.RequireThread();
        control.AnchorLeft = 0.5f;
        control.AnchorRight = 0.5f;
        control.OffsetLeft = place.Position.X - HalfWidth;
        control.OffsetRight = place.End.X - HalfWidth;
        control.OffsetTop = place.Position.Y;
        control.OffsetBottom = place.End.Y;
        _screen.AddChild(node: control);
    }

    private LineEdit AddName()
    {
        _tools.Gateway.RequireThread();
        var name = new LineEdit { Name = "Name", MaxLength = LongestText, KeepEditingOnTextSubmit = true };
        name.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        name.TextChanged += text => Model?.Form.Rename(text: text);
        name.FocusEntered += () => Model?.Look(target: SetupFocus.Name);
        Place(control: name, place: new Rect2(x: 80, y: 104, width: 736, height: 48));
        return name;
    }

    private Label AddText(string name, int size, Rect2 place)
    {
        _tools.Gateway.RequireThread();
        Label label = StartLook.Text(name: name, size: size, gateway: _tools.Gateway);
        Place(control: label, place: place);
        return label;
    }

    private void AddButton(SetupFocus target, string text, int left, int width)
    {
        _tools.Gateway.RequireThread();
        var button = new Button { Name = target.ToString(), Text = _copy.Text(id: text) };
        button.AddThemeFontSizeOverride(name: "font_size", fontSize: 24);
        button.Pressed += () =>
        {
            if (Model?.Click(target: target) == true)
            {
                _back();
            }
        };
        button.FocusEntered += () => Model?.Look(target: target);
        Place(control: button, place: new Rect2(x: left, y: 648, width: width, height: 48));
        _buttons[target] = button;
    }
}
