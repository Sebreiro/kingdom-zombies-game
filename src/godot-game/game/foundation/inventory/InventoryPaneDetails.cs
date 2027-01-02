using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the details of an item for the hover tooltip and for the keyboard focus: the slot name, the full item name
/// and one row per fact. It reads the facts and not a text, so the words of a language change neither the rows nor
/// their colours. <see cref="InventoryTexts"/> makes the tooltip text from the same facts.
/// </summary>
internal sealed class InventoryPaneDetails
{
    internal InventoryPaneDetails(MainThreadGateway gateway, Theme theme, InventoryTexts texts)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _texts = texts;
        _regular = theme.DefaultFont;
        _bold = theme.GetFont(name: "font", themeType: "Heading");
    }

    /// <summary>
    /// Builds the content without a box around it: the slot name if the button has one, the name of the item, and its
    /// facts. Its size and its minimum size are the space the rows need.
    /// </summary>
    internal Control Build(InventoryPaneItemButton button)
    {
        _gateway.RequireThread();
        var rows = new List<Row>();
        if (button.Slot.Length > 0)
        {
            rows.Add(item: new Row(name: button.Slot, value: "", font: _regular, color: StylePalette.TextQuiet));
        }

        rows.Add(item: new Row(name: button.Item, value: "", font: _bold, color: StylePalette.Text));
        rows.AddRange(collection: button.Facts.Select(selector: Fact));
        float width = Math.Clamp(value: rows.Max(selector: Needed), min: LeastWidth, max: MostWidth);
        var content = new Control { Name = "Details", MouseFilter = Control.MouseFilterEnum.Ignore };
        float top = 0;
        foreach (Row row in rows)
        {
            float left = row.Value.Length == 0 ? width : Measure(font: row.Font, text: row.Name);
            float height = Write(parent: content, text: row.Name, font: row.Font, color: row.Color,
                    at: new Rect2(x: 0, y: top, width: left, height: 0), alignment: HorizontalAlignment.Left);
            if (row.Value.Length > 0)
            {
                float start = left + ValueGap;
                height = Math.Max(val1: height, val2: Write(parent: content, text: row.Value, font: _regular,
                        color: row.ValueColor,
                        at: new Rect2(x: start, y: top, width: width - start, height: 0),
                        alignment: HorizontalAlignment.Right));
            }

            top += height + RowGap;
        }

        content.CustomMinimumSize = new Vector2(x: width, y: top - RowGap);
        content.Size = content.CustomMinimumSize;
        return content;
    }

    /// <summary>The width of the content. With the side margins of the box, details are 240 to 300 px wide.</summary>
    private const float LeastWidth = 216;
    private const float MostWidth = 276;
    private const float ValueGap = 16;
    private const float RowGap = 3;
    private const int TextSize = 16;

    private readonly MainThreadGateway _gateway;
    private readonly InventoryTexts _texts;
    private readonly Font _regular;
    private readonly Font _bold;

    /// <summary>
    /// Makes the row of a fact. A durability has the colour of its band, as the bar on the tile, and a broken item has
    /// a bold red row.
    /// </summary>
    private Row Fact(InventoryFact fact)
    {
        (string name, string value) = _texts.Row(fact: fact);
        if (fact.Kind is InventoryFactKind.Broken)
        {
            return new Row(name: name, value: value, font: _bold, color: StylePalette.Bad);
        }

        Color color = fact.Band is { } band ? InventoryPaneTiles.BandColor(band: band) : StylePalette.Text;
        return new Row(name: name, value: value, font: _regular,
                color: value.Length == 0 ? color : StylePalette.TextQuiet)
        {
            ValueColor = color,
        };
    }

    private float Needed(Row row)
    {
        float name = Measure(font: row.Font, text: row.Name);
        return row.Value.Length == 0 ? name : name + ValueGap + Measure(font: _regular, text: row.Value);
    }

    private float Measure(Font font, string text)
    {
        _gateway.RequireThread();
        return MathF.Ceiling(x: font.GetStringSize(text: text, fontSize: TextSize).X);
    }

    /// <summary>
    /// Adds a text and returns its height. It is measured with the font itself, because a label outside the scene does
    /// not know its size yet. A text wider than its place wraps, also inside a long number. The label gets
    /// its size with its own font and before its text, because it never becomes smaller than it once had to be.
    /// </summary>
    private float Write(Control parent, string text, Font font, Color color, Rect2 at, HorizontalAlignment alignment)
    {
        _gateway.RequireThread();
        const TextServer.LineBreakFlag Breaks = TextServer.LineBreakFlag.Mandatory
                | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;
        float height = MathF.Ceiling(x: font.GetMultilineStringSize(text: text, width: at.Size.X, fontSize: TextSize,
                brkFlags: Breaks).Y);
        var label = new Label
        {
            HorizontalAlignment = alignment,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = Measure(font: font, text: text) > at.Size.X ? TextServer.AutowrapMode.WordSmart
                    : TextServer.AutowrapMode.Off,
        };
        label.AddThemeFontOverride(name: "font", font: font);
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: TextSize);
        label.AddThemeConstantOverride(name: "line_spacing", constant: 0);
        label.AddThemeColorOverride(name: "font_color", color: color);
        label.Position = at.Position;
        label.Size = new Vector2(x: at.Size.X, y: height);
        label.Text = text;
        parent.AddChild(node: label);
        return height;
    }

    /// <summary>One line of the details: a name, and the value at the right end of a fact.</summary>
    private sealed record Row
    {
        internal Row(string name, string value, Font font, Color color)
        {
            Name = name;
            Value = value;
            Font = font;
            Color = color;
        }

        internal string Name { get; }
        internal string Value { get; }
        internal Font Font { get; }
        internal Color Color { get; }
        internal Color ValueColor { get; init; }
    }
}
