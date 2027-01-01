using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Draws one use of the panel beside the values: a title, lines with a word before them, and sentences. Long texts
/// wrap, a word that has no room beside its line stands above it, and the panel scrolls.
/// </summary>
internal sealed class SetupSidePane
{
    internal SetupSidePane(Control parent, string name, FoundationCampCopy copy, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _copy = copy;
        (_scroll, _lines) = Room(parent: parent, name: name, gateway: gateway);
    }

    /// <summary>Writes the panel, or hides it without a content.</summary>
    internal void Show(SetupSide? side)
    {
        _gateway.RequireThread();
        _scroll.Visible = side is not null;
        if (side is null)
        {
            return;
        }

        string content = side.Title + "\n" + string.Join(separator: "\n", values: side.Lines);
        if (StringComparer.Ordinal.Equals(x: content, y: _written))
        {
            return;
        }

        _written = content;
        foreach (Node line in _lines.GetChildren())
        {
            _lines.RemoveChild(node: line);
            line.QueueFree();
        }

        Color title = side.Error ? StylePalette.WarningTint : StylePalette.StartText;
        Add(parent: _lines, text: _copy.Text(id: side.Title), size: 24, color: title);
        foreach ((string label, string value) in side.Pairs)
        {
            var row = new BoxContainer();
            _lines.AddChild(node: row);
            Label word = Add(parent: row, text: label, size: 16, color: StylePalette.StartQuiet);
            row.Vertical = LongText.Wider(label: word, room: WordWidth, gateway: _gateway);
            row.AddThemeConstantOverride(name: "separation", constant: row.Vertical ? 0 : 8);
            word.CustomMinimumSize = new Vector2(x: WordWidth, y: 0);
            word.SizeFlagsHorizontal = Control.SizeFlags.Fill;
            word.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            Add(parent: row, text: value, size: 16, color: StylePalette.StartText);
        }

        foreach (string sentence in side.Sentences)
        {
            Add(parent: _lines, text: sentence, size: 16, color: side.Tells ? StylePalette.WarningTint
                    : StylePalette.StartText);
        }
    }

    private const int Margin = 16;
    private const int WordWidth = 72;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly ScrollContainer _scroll;
    private readonly VBoxContainer _lines;

    /// <summary>What the panel shows. It is made again only when that changes, so it keeps its scroll place.</summary>
    private string? _written;

    private static (ScrollContainer scroll, VBoxContainer lines) Room(Control parent, string name,
            MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = name,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FocusMode = Control.FocusModeEnum.None,
            Visible = false,
        };
        parent.AddChild(node: scroll);
        scroll.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect,
                resizeMode: Control.LayoutPresetMode.Minsize, margin: Margin);
        var lines = new VBoxContainer { Name = "Lines", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        lines.AddThemeConstantOverride(name: "separation", constant: 8);
        scroll.AddChild(node: lines);
        return (scroll, lines);
    }

    private Label Add(BoxContainer parent, string text, int size, Color color)
    {
        _gateway.RequireThread();
        Label label = StartLook.Text(name: "Text", size: size, gateway: _gateway, color: color);
        label.Text = text;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        parent.AddChild(node: label, forceReadableName: true);
        return label;
    }
}
