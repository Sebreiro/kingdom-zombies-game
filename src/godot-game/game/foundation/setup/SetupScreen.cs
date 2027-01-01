using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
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
    internal SetupScreen(RunTools tools, SetupVisit visit)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        _copy = tools.Scene.Copy;
        _visit = visit;
        _hold = new SetupHold(step: (row, up) => visit.Model?.Step(row: row, up: up) == true);
        _screen = Cover(tools: tools);
        _title = AddText(name: "Title", size: 32, place: new Rect2(x: 80, y: 24, width: 1120, height: 48));
        Label label = AddText(name: "NameLabel", size: 16, place: new Rect2(x: 80, y: 80, width: 736, height: 24));
        label.Text = _copy.Text(id: "run-settings.name");
        _name = AddName();
        _fixed = AddText(name: "NameText", size: 20, place: new Rect2(x: 80, y: 104, width: 736, height: 48));
        _fixed.VerticalAlignment = VerticalAlignment.Center;
        _hosted = AddText(name: "Hosted", size: 16, place: new Rect2(x: 832, y: 104, width: 368, height: 48));
        _hosted.Text = _copy.Text(id: "run-settings.hosted");
        AddRows();
        (_side, _error, _help) = AddSide();
        AddButton(target: SetupFocus.Start, text: "run-settings.start", left: 80, width: 240);
        AddButton(target: SetupFocus.Reset, text: "run-settings.reset", left: 336, width: 240);
        AddButton(target: SetupFocus.Back, text: "run-settings.back", left: 1056, width: 144);
        StartLook.Fill(button: _buttons[SetupFocus.Start], gateway: tools.Gateway);
        LongText.WriteLongest(button: _buttons[SetupFocus.Start], texts: [_copy.Text(id: "run-settings.start"),
            _copy.Text(id: "run-settings.starting")], gateway: tools.Gateway);
        float grown = LongText.Share(row: [_buttons[SetupFocus.Start], _buttons[SetupFocus.Reset],
            _buttons[SetupFocus.Back]], left: 80 - HalfWidth, right: 1200 - HalfWidth, upward: true,
                gateway: tools.Gateway);
        foreach (string above in new[] { "Rows", "Side" })
        {
            _screen.GetNode<Control>(path: above).OffsetBottom -= grown;
        }
    }

    /// <summary>
    /// Uses a key while the screen shows. What a field needs for its text goes on to the field, and the mouse goes on
    /// to the controls.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _tools.Gateway.RequireThread();
        if (_visit.Model is not { } model || input is not InputEventKey key)
        {
            return false;
        }

        RunMenuKey? command = FoundationRunMenu.Command(key: key);
        if (IsField(target: model.Focus) && (key.Keycode is Key.Space
                || command is null or RunMenuKey.Clear or RunMenuKey.Lower or RunMenuKey.Raise))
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
            _visit.Back();
        }

        return true;
    }

    /// <summary>Draws the present state once per frame, or hides the screen.</summary>
    internal void Show()
    {
        _tools.Gateway.RequireThread();
        _screen.Visible = _visit.Model is not null;
        if (_visit.Model is not { } model)
        {
            _hold.Release();
            return;
        }

        _hold.Tick(now: checked((long)Time.GetTicksMsec()));
        _title.Text = _copy.Text(id: model.Title);
        _hosted.Visible = model.Hosted;
        _side.OffsetTop = Math.Max(val1: SideTop, val2: model.Hosted ? _hosted.OffsetTop
                + _hosted.GetCombinedMinimumSize().Y + 8 : 0);
        ShowName(model: model);
        foreach (SetupRow row in model.Rows)
        {
            _rows[row.Setting].Show(row: row, locked: model.Locked);
        }

        SetupSide side = model.Side;
        _error.Show(side: side.Error ? side : null);
        _help.Show(side: side.Error ? null : side);
        _buttons[SetupFocus.Start].Disabled = !model.CanStart;
        _buttons[SetupFocus.Start].Text = _copy.Text(id: model.Starting ? "run-settings.starting"
                : "run-settings.start");
        _buttons[SetupFocus.Reset].Disabled = model.Starting || !model.Form.Touched;
        _buttons[SetupFocus.Reset].Visible = !model.Locked;
        _buttons[SetupFocus.Back].Disabled = model.Starting;
        TakeFocus(model: model);
    }

    private const int HalfWidth = 640;

    /// <summary>A narrower button has the smaller font.</summary>
    private const int WideButton = 200;

    /// <summary>Where the panel beside the values begins. A longer line for the LAN above it moves this down.</summary>
    private const int SideTop = 168;
    private const int LongestText = 1000;
    private static readonly ImmutableArray<(RunSetting setting, string? unit, string? group)> _texts =
    [
        (RunSetting.StartNight, null, "start"),
        (RunSetting.DayLength, "minutes", "day"),
        (RunSetting.NightLength, "minutes", null),
        (RunSetting.StageDays, "days", "zombies"),
        (RunSetting.NightWaves, "percent", null),
        (RunSetting.RetaliationWaves, "percent", null),
    ];
    private readonly RunTools _tools;
    private readonly FoundationCampCopy _copy;
    private readonly SetupVisit _visit;
    private readonly SetupHold _hold;
    private readonly Control _screen;
    private readonly Label _title;
    private readonly Label _hosted;
    private readonly LineEdit _name;

    /// <summary>The name in the locked form.</summary>
    private readonly Label _fixed;
    private readonly Panel _side;
    private readonly SetupSidePane _error;
    private readonly SetupSidePane _help;
    private bool _wrongName;
    private readonly Dictionary<RunSetting, SetupRowPane> _rows = [];
    private readonly Dictionary<SetupFocus, Button> _buttons = [];

    private static Control Cover(RunTools tools)
    {
        tools.Gateway.RequireThread();
        var screen = new Control { Name = "Setup", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        StartLook.Weigh(screen: screen, gateway: tools.Gateway);
        tools.Root.AddChild(node: screen);
        screen.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return screen;
    }

    private static RunSetting Setting(SetupFocus target)
    {
        return Enum.Parse<RunSetting>(value: target.ToString());
    }

    private static bool IsField(SetupFocus target)
    {
        return target is not (SetupFocus.Start or SetupFocus.Reset or SetupFocus.Back);
    }

    /// <summary>Writes the name. A text that the player types stays under the caret.</summary>
    private void ShowName(SetupModel model)
    {
        _tools.Gateway.RequireThread();
        bool wrong = model.Errors.Any(predicate: row => row.field is SetupFocus.Name);
        _name.Visible = !model.Locked;
        _fixed.Visible = model.Locked;
        _fixed.Text = model.Form.Name;
        _name.Editable = !model.Starting;
        if (wrong != _wrongName)
        {
            _wrongName = wrong;
            StartLook.Mark(field: _name, wrong: wrong, gateway: _tools.Gateway);
        }

        if (!StringComparer.Ordinal.Equals(x: _name.Text, y: model.Form.Name))
        {
            _name.Text = model.Form.Name;
        }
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

        if (target is LineEdit { Editable: true } field && field.IsEditing() != model.Editing)
        {
            if (model.Editing)
            {
                field.Edit();
            }
            else
            {
                field.Unedit();
            }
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
        foreach ((RunSetting setting, string? unit, string? group) in _texts)
        {
            if (group is not null)
            {
                Label heading = StartLook.Text(name: group, size: 24, gateway: _tools.Gateway);
                heading.Text = _copy.Text(id: "run-settings.group." + group);
                rows.AddChild(node: heading);
            }

            var row = new SetupRowPane(parent: rows, name: setting.ToString(),
                    texts: (_copy.Text(id: "run-settings." + SetupRow.Id(setting: setting)),
                            unit is null ? "" : _copy.Text(id: "run-settings.unit." + unit)),
                    copy: _copy, gateway: _tools.Gateway, hold: up => Hold(row: setting, up: up));
            Listen(field: row.Field, target: SetupModel.Field(row: setting),
                    type: text => _visit.Model?.Type(row: setting, text: text));
            _rows[setting] = row;
        }
    }

    /// <summary>Tells the model what the player types into a field and when it gets the focus or a click.</summary>
    private void Listen(LineEdit field, SetupFocus target, Action<string> type)
    {
        _tools.Gateway.RequireThread();
        field.TextChanged += text => type(obj: text);
        field.FocusEntered += () => _visit.Model?.Look(target: target);
        field.EditingToggled += on =>
        {
            if (on)
            {
                _visit.Model?.Look(target: target);
            }
        };
    }

    /// <summary>Starts or ends the repeated steps of a row.</summary>
    private void Hold(RunSetting row, bool? up)
    {
        if (up is { } way)
        {
            _hold.Press(row: row, up: way, now: checked((long)Time.GetTicksMsec()));
        }
        else
        {
            _hold.Release();
        }
    }

    /// <summary>Adds the panel beside the values. An error and the help have a scroll place of their own.</summary>
    private (Panel side, SetupSidePane error, SetupSidePane help) AddSide()
    {
        _tools.Gateway.RequireThread();
        var side = new Panel { Name = "Side", MouseFilter = Control.MouseFilterEnum.Pass };
        side.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxFlat { BgColor = StylePalette.StartRow });
        Place(control: side, place: new Rect2(x: 832, y: SideTop, width: 368, height: 464));
        return (side, new SetupSidePane(parent: side, name: "Error", copy: _copy, gateway: _tools.Gateway),
                new SetupSidePane(parent: side, name: "Help", copy: _copy, gateway: _tools.Gateway));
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
        Listen(field: name, target: SetupFocus.Name, type: text => _visit.Model?.Rename(text: text));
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
        button.AddThemeFontSizeOverride(name: "font_size", fontSize: width < WideButton ? 20 : 24);
        button.Pressed += () =>
        {
            if (_visit.Model?.Click(target: target) == true)
            {
                _visit.Back();
            }
        };
        button.FocusEntered += () => _visit.Model?.Look(target: target);
        Place(control: button, place: new Rect2(x: left, y: 648, width: width, height: 48));
        _buttons[target] = button;
    }
}
