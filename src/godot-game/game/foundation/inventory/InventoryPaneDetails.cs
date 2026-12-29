using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the details of an item for the hover tooltip and for the keyboard focus: the slot name, the full item name
/// and one row per fact. It reads only the lines of the tooltip text, so both always say the same as that text.
/// </summary>
internal sealed class InventoryPaneDetails
{
    internal InventoryPaneDetails(MainThreadGateway gateway, Theme theme)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _regular = theme.DefaultFont;
        _bold = theme.GetFont(name: "font", themeType: "Heading");
    }

    /// <summary>
    /// Builds the content without a box around it. Its size and its minimum size are the space the rows need.
    /// </summary>
    /// <param name="text">
    /// The name of the item and its facts, one per line, after the slot name if there is one.
    /// </param>
    /// <param name="slot">The slot name that is the first line of the text, or nothing.</param>
    internal Control Build(string text, string slot)
    {
        _gateway.RequireThread();
        string[] lines = text.Split(separator: '\n');
        var rows = new List<Row>();
        if (slot.Length > 0 && lines.Length > 1 && StringComparer.Ordinal.Equals(x: lines[0], y: slot))
        {
            rows.Add(item: new Row(name: slot, value: "", font: _regular, color: StylePalette.TextQuiet));
        }

        rows.Add(item: new Row(name: lines[rows.Count], value: "", font: _bold, color: StylePalette.Text));
        rows.AddRange(collection: lines.Skip(count: rows.Count).Select(selector: Fact));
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
                        color: ValueColor(name: row.Name, value: row.Value),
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
    private readonly Font _regular;
    private readonly Font _bold;

    /// <summary>
    /// Reads a line such as "Weight 0.8 kg" as the name and the value of a fact. A line of one word has no value; the
    /// only one is "Broken".
    /// </summary>
    private Row Fact(string line)
    {
        int space = line.IndexOf(value: ' ', comparisonType: StringComparison.Ordinal);
        return space > 0 ? new Row(name: line[..space], value: line[(space + 1)..], font: _regular,
                color: StylePalette.TextQuiet)
                : new Row(name: line, value: "", font: _bold, color: StylePalette.Bad);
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

    /// <summary>Gets the colour of a value: a durability has the colour of its band, as the bar on the tile.</summary>
    private static Color ValueColor(string name, string value)
    {
        return name is "Durability" && value.Split(separator: " / ") is [{ } left, { } right]
                && decimal.TryParse(s: left, style: NumberStyles.Number, provider: CultureInfo.InvariantCulture,
                        result: out decimal condition)
                && decimal.TryParse(s: right, style: NumberStyles.Number, provider: CultureInfo.InvariantCulture,
                        result: out decimal maximum) && maximum > 0
                ? InventoryPaneTiles.BandColor(band: InventoryItemLabels.Band(condition: condition, maximum: maximum))
                : StylePalette.Text;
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
    }
}
