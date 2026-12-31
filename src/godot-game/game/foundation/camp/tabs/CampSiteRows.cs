using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Builds and keeps the rows of the site column by name: lines, bars, priced buttons and the frames of the workshop
/// bench. A row is made once and then updated in place, so the focus, a held key and the scroll place survive live
/// updates (UIC-18).
/// </summary>
internal sealed class CampSiteRows
{
    /// <summary>The space between two rows.</summary>
    internal const int Gap = 3;

    internal CampSiteRows(VBoxContainer column, FoundationCampLayout layout, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _column = column;
        _layout = layout;
        _gateway = gateway;
        column.AddThemeConstantOverride(name: "separation", constant: Gap);
    }

    /// <summary>
    /// Gets or creates a wrapped label of the column (never clipped: it grows on its backplate). A quiet line explains;
    /// a reason why a button is disabled is not quiet. A heading gets its font only inside the column, because it is
    /// made from the font of the theme. A line with a height never moves the rows below it while its text fits.
    /// </summary>
    internal Label Line(string name, string text, int size, bool quiet = false, int height = 0)
    {
        _gateway.RequireThread();
        if (Find(name: name) is not Label label)
        {
            label = new Label
            {
                Name = name,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(x: 0, y: height),
            };
            label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
            _column.AddChild(node: label);
            if (size >= 24)
            {
                _layout.Heading(label: label);
            }

            _rows[name] = label;
        }

        label.ThemeTypeVariation = quiet ? "QuietLabel" : "";
        label.Text = text;
        return label;
    }

    /// <summary>
    /// Gets or creates a 16 px bar: a dark track with a fill anchored to the committed fraction, the health colour for
    /// health and a paid repair, otherwise the accent (UA-13).
    /// </summary>
    internal ColorRect Bar(string name, double fraction, bool repair)
    {
        _gateway.RequireThread();
        if (Find(name: name) is not ColorRect track)
        {
            track = new ColorRect
            {
                Name = name,
                Color = StylePalette.EmptySlot,
                CustomMinimumSize = new Vector2(x: 0, y: BarHeight),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            var bar = new ColorRect { Name = "Fill", MouseFilter = Control.MouseFilterEnum.Ignore };
            track.AddChild(node: bar);
            bar.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
            _column.AddChild(node: track);
            _rows[name] = track;
        }

        ColorRect filled = track.GetNode<ColorRect>(path: "Fill");
        filled.Color = repair ? StylePalette.Health : StylePalette.Accent;
        filled.AnchorRight = (float)Math.Clamp(value: fraction, min: 0, max: 1);
        filled.OffsetRight = 0;
        return track;
    }

    /// <summary>
    /// Gets or creates a full-width button (48 px at least, growing with wrapped text). A screen reader also reads the
    /// description, which a line below the button shows.
    /// </summary>
    internal Button Button(string name, string text, string description, bool enabled, Action press)
    {
        _gateway.RequireThread();
        if (Find(name: name) is not Button button)
        {
            button = new Button
            {
                Name = name,
                CustomMinimumSize = new Vector2(x: 0, y: 48),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            _column.AddChild(node: button);
            button.Pressed += press;
            _layout.Hovered(button: button);
            _rows[name] = button;
        }

        button.Text = text;
        button.AccessibilityDescription = description;
        button.Disabled = !enabled;
        return button;
    }

    /// <summary>Gets the row of a name, or makes it once and puts it into the column.</summary>
    internal Control Keep(string name, Func<Control> make)
    {
        _gateway.RequireThread();
        if (Find(name: name) is { } kept)
        {
            return kept;
        }

        Control row = make();
        row.Name = name;
        _column.AddChild(node: row);
        _rows[name] = row;
        return row;
    }

    internal Control? Find(string name)
    {
        return _rows.GetValueOrDefault(key: name);
    }

    /// <summary>
    /// Moves the listed rows into column order and retires every other row. The focus of a retired row is lost; the
    /// panel hands it on.
    /// </summary>
    internal void Arrange(List<Control> order)
    {
        _gateway.RequireThread();
        var keep = new HashSet<Control>(collection: order);
        foreach (string name in _rows.Keys.ToList())
        {
            Control row = _rows[name];
            if (!keep.Contains(item: row))
            {
                _layout.Retire(node: row);
                _ = _rows.Remove(key: name);
            }
        }

        for (int index = 0; index < order.Count; index++)
        {
            _column.MoveChild(childNode: order[index], toIndex: index);
        }
    }

    private const int BarHeight = 16;
    private readonly VBoxContainer _column;
    private readonly FoundationCampLayout _layout;
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, Control> _rows = new(comparer: StringComparer.Ordinal);
}
