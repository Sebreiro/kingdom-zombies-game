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
    /// <paramref name="type"/> gets each change of the field, and <paramref name="look"/> is called when the field
    /// gets the focus.
    /// </summary>
    internal SetupRowPane(VBoxContainer parent, string name, string label, string unit, FoundationCampCopy copy,
            MainThreadGateway gateway, Action<string> type, Action look)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _row = Row(parent: parent, name: name, gateway: gateway);
        AddText(name: "Label", text: label, size: 20, width: 224);
        Lower = AddStep(name: "Minus", copy: copy, label: label);
        Field = new LineEdit
        {
            Name = "Field",
            Alignment = HorizontalAlignment.Right,
            MaxLength = 8,
            SelectAllOnFocus = true,
            KeepEditingOnTextSubmit = true,
            ContextMenuEnabled = false,
        };
        Field.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        Field.TextChanged += text => type(obj: text);
        Field.FocusEntered += look;
        Place(control: Field, width: 104, height: Button);
        Raise = AddStep(name: "Plus", copy: copy, label: label);
        AddText(name: "Unit", text: unit, size: 16, width: 48);
    }

    /// <summary>Gets the field of the value.</summary>
    internal LineEdit Field { get; }

    /// <summary>Gets the button for one step down.</summary>
    internal Button Lower { get; }

    /// <summary>Gets the button for one step up.</summary>
    internal Button Raise { get; }

    /// <summary>Writes the row. A text that the player types stays under the caret.</summary>
    internal void Show(SetupRow row, bool enabled)
    {
        _gateway.RequireThread();
        Field.Editable = enabled;
        Lower.Disabled = true;
        Raise.Disabled = true;
        if (!StringComparer.Ordinal.Equals(x: Field.Text, y: row.Text))
        {
            int caret = Field.CaretColumn;
            Field.Text = row.Text;
            Field.CaretColumn = Math.Min(val1: caret, val2: row.Text.Length);
        }
    }

    private const int Height = 56;
    private const int Button = 48;
    private readonly MainThreadGateway _gateway;
    private readonly HBoxContainer _row;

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

    private void AddText(string name, string text, int size, int width)
    {
        _gateway.RequireThread();
        Label label = StartLook.Text(name: name, size: size, gateway: _gateway);
        label.Text = text;
        Place(control: label, width: width, height: 0);
    }

    /// <summary>Adds a button with only a sign on it. A screen reader says what it does.</summary>
    private Button AddStep(string name, FoundationCampCopy copy, string label)
    {
        _gateway.RequireThread();
        string id = name is "Plus" ? "run-settings.increase" : "run-settings.decrease";
        var button = new Button
        {
            Name = name,
            Text = copy.Text(id: id),
            FocusMode = Control.FocusModeEnum.None,
            AccessibilityName = copy.Format(id: id + "-name", arguments:
                    [CampCopyArgument.Label(name: "name", value: label)]),
        };
        Place(control: button, width: Button, height: Button);
        return button;
    }
}
