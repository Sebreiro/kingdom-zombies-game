using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Draws one row of the run settings screen and hands over what the player does there. A long name makes it higher.
/// </summary>
internal sealed class SetupRowPane
{
    /// <summary>
    /// <paramref name="hold"/> gets the press of a step button, up or down, or null at its end. A unit that has no room
    /// beside the value stands above the range.
    /// </summary>
    internal SetupRowPane(VBoxContainer parent, string name, (string label, string unit) texts,
            FoundationCampCopy copy, MainThreadGateway gateway, Action<bool?> hold)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _row = Row(parent: parent, name: name, gateway: gateway);
        AddText(name: "Label", size: 20, width: 224).Text = texts.label;
        _lower = AddStep(name: "Minus", copy: copy, label: texts.label, hold: hold);
        Field = AddField();
        _value = AddText(name: "Value", size: 20, width: Button + 8 + FieldWidth);
        _value.HorizontalAlignment = HorizontalAlignment.Right;
        _raise = AddStep(name: "Plus", copy: copy, label: texts.label, hold: hold);
        _gap = AddText(name: "Gap", size: 20, width: Button);
        Label unit = AddText(name: "Unit", size: 16, width: UnitWidth);
        unit.Text = texts.unit;
        var lines = new VBoxContainer { Name = "Lines" };
        lines.AddThemeConstantOverride(name: "separation", constant: 0);
        Place(control: lines, width: RangeWidth, height: 0);
        if (LongText.Wider(label: unit, room: UnitWidth, gateway: gateway))
        {
            unit.Reparent(newParent: lines, keepGlobalTransform: false);
            lines.CustomMinimumSize += new Vector2(x: UnitWidth + 8, y: 0);
        }

        _range = StartLook.Text(name: "Range", size: 16, gateway: gateway, color: StylePalette.StartQuiet);
        _changed = StartLook.Text(name: "Changed", size: 16, gateway: gateway, color: StylePalette.StartAccent);
        lines.AddChild(node: _range);
        lines.AddChild(node: _changed);
    }

    /// <summary>Gets the field of the value.</summary>
    internal LineEdit Field { get; }

    /// <summary>
    /// Writes the row. A text that the player types stays under the caret. Locked, the value is a plain text at the
    /// same place.
    /// </summary>
    internal void Show(SetupRow row, bool locked)
    {
        _gateway.RequireThread();
        Field.Visible = !locked;
        _lower.Visible = !locked;
        _raise.Visible = !locked;
        _value.Visible = locked;
        _gap.Visible = locked;
        _value.Text = row.Text;
        _range.Text = row.Range;
        _changed.Text = row.Changed;
        _changed.Visible = row.Changed.Length > 0;
        Field.Editable = row.Enabled;
        _lower.Disabled = !row.Lower;
        _raise.Disabled = !row.Raise;
        if (row.Wrong != _wrong)
        {
            _wrong = row.Wrong;
            StartLook.Mark(field: Field, wrong: _wrong, gateway: _gateway);
        }

        if (!StringComparer.Ordinal.Equals(x: Field.Text, y: row.Text))
        {
            int caret = Field.CaretColumn;
            Field.Text = row.Text;
            Field.CaretColumn = Math.Min(val1: caret, val2: row.Text.Length);
        }
    }

    private const int Height = 56;
    private const int Button = 48;
    private const int FieldWidth = 104;
    private const int UnitWidth = 48;
    private const int RangeWidth = 208;
    private readonly MainThreadGateway _gateway;
    private readonly HBoxContainer _row;
    private readonly Button _lower;
    private readonly Button _raise;
    private readonly Label _value;
    private readonly Label _gap;
    private readonly Label _range;
    private readonly Label _changed;
    private bool _wrong;

    private static HBoxContainer Row(VBoxContainer parent, string name, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var row = new HBoxContainer { Name = name, CustomMinimumSize = new Vector2(x: 0, y: Height) };
        row.AddThemeConstantOverride(name: "separation", constant: 8);
        parent.AddChild(node: row);
        return row;
    }

    private void Place(Control control, int width, int height)
    {
        _gateway.RequireThread();
        control.CustomMinimumSize = new Vector2(x: width, y: height);
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _row.AddChild(node: control);
    }

    private LineEdit AddField()
    {
        _gateway.RequireThread();
        var field = new LineEdit
        {
            Name = "Field",
            Alignment = HorizontalAlignment.Right,
            MaxLength = 8,
            SelectAllOnFocus = true,
            KeepEditingOnTextSubmit = true,
            ContextMenuEnabled = false,
        };
        field.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        Place(control: field, width: FieldWidth, height: Button);
        return field;
    }

    private Label AddText(string name, int size, int width)
    {
        _gateway.RequireThread();
        Label label = StartLook.Text(name: name, size: size, gateway: _gateway);
        Place(control: label, width: width, height: 0);
        return label;
    }

    /// <summary>Adds a button with only a sign on it. A screen reader says what it does.</summary>
    private Button AddStep(string name, FoundationCampCopy copy, string label, Action<bool?> hold)
    {
        _gateway.RequireThread();
        bool up = name is "Plus";
        string id = up ? "run-settings.increase" : "run-settings.decrease";
        var button = new Button
        {
            Name = name,
            Text = copy.Text(id: id),
            FocusMode = Control.FocusModeEnum.None,
            AccessibilityName = copy.Format(id: id + "-name", arguments:
                    [CampCopyArgument.Label(name: "name", value: label)]),
        };
        StartLook.Size(button: button, width: Button, gateway: _gateway);
        button.ButtonDown += () => hold(obj: up);
        button.ButtonUp += () => hold(obj: null);
        Place(control: button, width: Button, height: Button);
        LongText.Shorten(button: button, width: Button, gateway: _gateway);
        return button;
    }
}
