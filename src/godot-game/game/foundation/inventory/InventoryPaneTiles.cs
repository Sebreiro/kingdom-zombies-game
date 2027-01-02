using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Draws the item tiles, equipment slots, item rows and quick slots: the background tinted by the kind of item with its
/// focus frame, and over the icon the short name, the count or the condition number and the condition bar. A container
/// that holds items has an orange plate with their count in its lower left corner; an empty one has none. These texts
/// are drawn, not labels, because a name may touch the edge of its tile. Paint a button after its icon is added.
/// </summary>
internal sealed class InventoryPaneTiles
{
    /// <summary>The text size of slot names, short names and condition numbers.</summary>
    internal const int SmallText = 11;

    internal InventoryPaneTiles(MainThreadGateway gateway, Theme theme)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _regular = theme.DefaultFont;
        _bold = theme.GetFont(name: "font", themeType: "Heading");
    }

    /// <summary>Gets the place of the icon on a grid tile: below the short name and above the condition bar.</summary>
    internal static Rect2 CellIcon(Vector2 size)
    {
        return new Rect2(x: 3, y: 9, width: size.X - 6, height: size.Y - 14);
    }

    /// <summary>Gets the place of the icon on an equipment slot: below the slot name.</summary>
    internal static Rect2 SlotIcon(Vector2 size)
    {
        return new Rect2(x: 4, y: 18, width: size.X - 8, height: size.Y - 24);
    }

    /// <summary>Gets the place of the icon on an item row: a square at the left end.</summary>
    internal static Rect2 RowIcon(Vector2 size)
    {
        return new Rect2(x: 4, y: 4, width: size.Y - 8, height: size.Y - 8);
    }

    /// <summary>Gets the place of the icon on a quick slot, between the number and the count.</summary>
    internal static Rect2 QuickIcon(Vector2 size)
    {
        return new Rect2(x: 8, y: 8, width: size.X - 16, height: size.Y - 16);
    }

    /// <summary>Gets the colour of a condition band, for bars and texts. A broken item has the colour of bad.</summary>
    internal static Color BandColor(InventoryItemBand band)
    {
        return band switch
        {
            InventoryItemBand.Good => StylePalette.Good,
            InventoryItemBand.Worn => StylePalette.Worn,
            _ => StylePalette.Bad,
        };
    }

    /// <summary>
    /// Paints the tile of an item in a storage grid. Its background leaves one pixel at each edge, so the lines between
    /// the cells stay visible. <paramref name="name"/> is the short name at its upper edge.
    /// </summary>
    internal void PaintCell(Button button, InventoryModelItem item, string name)
    {
        _gateway.RequireThread();
        SetBoxes(button: button, tint: InventoryItemLabels.Tint(definition: item.Definition), inset: 1);
        AddMarks(button: button, draw: marks =>
        {
            Write(target: marks, font: _regular, size: SmallText, text: name,
                    end: new Vector2(x: marks.Size.X - 2, y: NameBaseline), color: StylePalette.ItemName);
            WriteState(marks: marks, item: item, broken: "×");
            WriteHeld(marks: marks, item: item);
        });
    }

    /// <summary>
    /// Paints an equipment slot. The slot name and the words "Empty" and "× Broken" are labels of the slot itself.
    /// </summary>
    internal void PaintSlot(Button button, InventoryModelItem? item)
    {
        _gateway.RequireThread();
        SetBoxes(button: button, tint: item is null ? null : InventoryItemLabels.Tint(definition: item.Definition));
        if (item is not null)
        {
            AddMarks(button: button, draw: marks =>
            {
                WriteState(marks: marks, item: item, broken: "");
                WriteHeld(marks: marks, item: item);
            });
        }
    }

    /// <summary>
    /// Paints an item row. The full name is the text of the button, between the icon and the count, and a broken item
    /// has the text <paramref name="broken"/> in place of its number.
    /// </summary>
    internal void PaintRow(Button button, InventoryModelItem item, string broken)
    {
        _gateway.RequireThread();
        SetBoxes(button: button, tint: InventoryItemLabels.Tint(definition: item.Definition), row: true);
        AddMarks(button: button, draw: marks =>
        {
            WriteState(marks: marks, item: item, broken: broken);
            WriteHeld(marks: marks, item: item);
        });
    }

    /// <summary>Paints a quick slot with its number, and with the count of its food when some is assigned.</summary>
    internal void PaintQuick(Button button, int number, string? definition, int quantity)
    {
        _gateway.RequireThread();
        SetBoxes(button: button, tint: definition is null ? null : InventoryItemLabels.Tint(definition: definition));
        AddMarks(button: button, draw: marks =>
        {
            string label = number.ToString(provider: CultureInfo.InvariantCulture);
            float width = _bold.GetStringSize(text: label, fontSize: SmallText).X;
            Write(target: marks, font: _bold, size: SmallText, text: label,
                    end: new Vector2(x: 4 + width, y: NameBaseline + 2), color: StylePalette.Accent);
            if (definition is not null)
            {
                WriteCount(marks: marks, quantity: quantity);
            }
        });
    }

    private const int CountText = 14;
    private const int Outline = 3;
    private const int NameBaseline = 11;
    /// <summary>The height of the plate of a container that holds items, and its least width.</summary>
    private const int PlateSize = 15;
    /// <summary>The free space from the plate to the left edge of its tile.</summary>
    private const int PlateLeft = 3;
    /// <summary>The free space from the plate to the lower edge of its tile, where the condition bar is.</summary>
    private const int PlateBottom = 7;
    /// <summary>The space of a row left of its name, for the icon.</summary>
    private const int RowIconSpace = 58;
    /// <summary>The space of a row right of its name, for the count or the word "Broken".</summary>
    private const int RowStateSpace = 76;

    private static readonly Color _shadow = StylePalette.EmptySlot with { A = 0.9f };
    private static readonly Dictionary<InventoryItemTint, Color> _tints = new()
    {
        [InventoryItemTint.Money] = new Color(code: "#5a4a1c"),
        [InventoryItemTint.Arrows] = new Color(code: "#3c3a2a"),
        [InventoryItemTint.Weapon] = new Color(code: "#2b3437"),
        [InventoryItemTint.Food] = new Color(code: "#2c3a24"),
        [InventoryItemTint.Clothing] = new Color(code: "#38302a"),
        [InventoryItemTint.Armor] = new Color(code: "#2a3040"),
        [InventoryItemTint.Bags] = new Color(code: "#33352a"),
    };

    private readonly MainThreadGateway _gateway;
    private readonly Font _regular;
    private readonly Font _bold;
    private readonly Dictionary<(InventoryItemTint? tint, int inset, bool row), (StyleBox normal, StyleBox active)>
            _boxes = [];
    private StyleBox? _ring;

    /// <summary>
    /// Gives a button its background and the orange frame for hover, press and focus. Tiles of one kind share their
    /// boxes, because a stash page can hold a hundred of them. Without a tint the button looks like an empty slot.
    /// </summary>
    private void SetBoxes(Button button, InventoryItemTint? tint, int inset = 0, bool row = false)
    {
        _gateway.RequireThread();
        if (!_boxes.TryGetValue(key: (tint, inset, row), value: out (StyleBox normal, StyleBox active) boxes))
        {
            Color fill = tint is { } kind ? _tints[key: kind] : StylePalette.EmptySlot;
            Color line = tint is null ? StylePalette.PanelLine : StylePalette.ItemEdge;
            boxes = (Box(fill: fill, line: line, width: 1, inset: inset, row: row),
                    Box(fill: fill.Lightened(amount: 0.06f), line: StylePalette.Accent, width: 2, inset: 0, row: row));
            _boxes.Add(key: (tint, inset, row), value: boxes);
        }

        button.AddThemeStyleboxOverride(name: "normal", stylebox: boxes.normal);
        button.AddThemeStyleboxOverride(name: "disabled", stylebox: boxes.normal);
        foreach (string state in (string[])["hover", "pressed", "hover_pressed"])
        {
            button.AddThemeStyleboxOverride(name: state, stylebox: boxes.active);
        }

        _ring ??= Ring();
        button.AddThemeStyleboxOverride(name: "focus", stylebox: _ring);
    }

    /// <summary>
    /// A square box without content margins, except in a row, whose text stands between the icon and the count. With an
    /// inset the box is drawn that much smaller than the button on every side.
    /// </summary>
    private StyleBoxFlat Box(Color fill, Color line, int width, int inset, bool row)
    {
        _gateway.RequireThread();
        var box = new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = line,
            AntiAliasing = false,
            ContentMarginLeft = row ? RowIconSpace : 0,
            ContentMarginRight = row ? RowStateSpace : 0,
            ContentMarginTop = 0,
            ContentMarginBottom = 0,
        };
        box.SetBorderWidthAll(width: width);
        box.SetExpandMarginAll(size: -inset);
        return box;
    }

    private StyleBoxFlat Ring()
    {
        _gateway.RequireThread();
        StyleBoxFlat ring = Box(fill: Colors.Transparent, line: StylePalette.Accent, width: 2, inset: 0, row: false);
        ring.DrawCenter = false;
        return ring;
    }

    /// <summary>Adds the layer over the icon that draws the texts and the bar. It takes no input.</summary>
    private void AddMarks(Button button, Action<Control> draw)
    {
        _gateway.RequireThread();
        var marks = new Control
        {
            Name = "Marks",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddChild(node: marks);
        marks.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        marks.Draw += () => draw(obj: marks);
    }

    /// <summary>
    /// Draws the count of a stack, or the condition bar and number of an item that wears out. A broken item has an
    /// empty bar and the given red text in place of the number.
    /// </summary>
    private void WriteState(Control marks, InventoryModelItem item, string broken)
    {
        _gateway.RequireThread();
        if (item.MaxStack > 1)
        {
            WriteCount(marks: marks, quantity: item.Quantity);
            return;
        }
        if (item.Condition is not { } condition || item.MaximumCondition is not { } maximum || maximum <= 0)
        {
            return;
        }

        InventoryItemBand band = InventoryItemLabels.Band(condition: condition, maximum: maximum);
        var track = new Rect2(x: 2, y: marks.Size.Y - 5, width: marks.Size.X - 4, height: 3);
        marks.DrawRect(rect: track, color: StylePalette.EmptySlot);
        var end = new Vector2(x: marks.Size.X - 3, y: marks.Size.Y - 7);
        if (band is InventoryItemBand.Broken)
        {
            Write(target: marks, font: _bold, size: CountText, text: broken, end: end, color: StylePalette.Bad);
            return;
        }

        float filled = track.Size.X * (float)InventoryItemLabels.Fraction(condition: condition, maximum: maximum);
        marks.DrawRect(rect: track with { Size = new Vector2(x: Math.Max(val1: 1, val2: filled), y: 3) },
                color: BandColor(band: band));
        Write(target: marks, font: _regular, size: SmallText, text: InventoryItemLabels.Condition(
                condition: condition), end: end, color: StylePalette.Text);
    }

    /// <summary>
    /// Draws the mark of a container that holds items: an orange plate with a dark edge in the lower left corner, over
    /// the icon and above the condition bar, with the count of the items directly inside it. The name is at the
    /// upper edge and the count of a stack or the condition number is at the right end, so the plate hides none of
    /// them, and its colours read on every tint. An empty container and an item without storage get nothing.
    /// </summary>
    private void WriteHeld(Control marks, InventoryModelItem item)
    {
        _gateway.RequireThread();
        if (InventoryItemLabels.Mark(item: item) is not { } text)
        {
            return;
        }

        float wide = MathF.Ceiling(x: _bold.GetStringSize(text: text, fontSize: CountText).X);
        var plate = new Rect2(x: PlateLeft, y: marks.Size.Y - PlateBottom - PlateSize,
                width: Math.Max(val1: PlateSize, val2: wide + 6), height: PlateSize);
        marks.DrawRect(rect: plate.Grow(by: 1), color: _shadow);
        marks.DrawRect(rect: plate, color: StylePalette.Accent);
        marks.DrawString(font: _bold, pos: new Vector2(x: plate.Position.X + MathF.Floor(x: (plate.Size.X - wide)
                / 2), y: plate.End.Y - 3), text: text, fontSize: CountText, modulate: StylePalette.OnAccent);
    }

    private void WriteCount(Control marks, int quantity)
    {
        _gateway.RequireThread();
        Write(target: marks, font: _bold, size: CountText,
                text: quantity.ToString(provider: CultureInfo.InvariantCulture),
                end: marks.Size - new Vector2(x: 3, y: 4), color: StylePalette.Text);
    }

    /// <summary>Draws one line with a dark edge. It ends at the given point, but never starts outside.</summary>
    private void Write(Control target, Font font, int size, string text, Vector2 end, Color color)
    {
        _gateway.RequireThread();
        float left = MathF.Floor(x: end.X - font.GetStringSize(text: text, fontSize: size).X);
        var from = new Vector2(x: Math.Max(val1: 0, val2: left), y: end.Y);
        target.DrawStringOutline(font: font, pos: from, text: text, fontSize: size, size: Outline, modulate: _shadow);
        target.DrawString(font: font, pos: from, text: text, fontSize: size, modulate: color);
    }
}
