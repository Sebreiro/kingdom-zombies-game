using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Makes, measures and places the texts and the buttons of the victory card and of the defeat screen. The texts enter
/// the tree unwrapped, so their full width is known before they wrap.
/// </summary>
internal sealed class OutcomeRows
{
    internal OutcomeRows(SurfaceContext context, Action<OutcomeButton> press)
    {
        _context = context;
        _press = press;
        _layout = new FoundationCampLayout(gateway: context.Gateway, sounds: context.Sounds);
    }

    internal FoundationCampLayout Layout => _layout;

    internal IReadOnlyList<Button> Buttons => _buttons;

    /// <summary>Gets the widths of the unwrapped texts.</summary>
    internal ImmutableArray<double> TextWidths => Widths(controls: _texts);

    /// <summary>Gets the smallest widths of the buttons.</summary>
    internal ImmutableArray<double> ButtonWidths => Widths(controls: _buttons);

    /// <summary>
    /// Makes the texts and the buttons of a view anew. The buttons are children of the given parent and have the names
    /// of their meaning; the first one has the accent of the style.
    /// </summary>
    internal void Fill(Control parent, OutcomeView view, int titleSize)
    {
        _context.Gateway.RequireThread();
        foreach (Control old in _texts.Concat<Control>(second: _buttons))
        {
            _layout.Retire(node: old);
        }

        _texts.Clear();
        _buttons.Clear();
        foreach (string text in (string[])[view.Title, .. view.Lines, .. view.Note is { } note ? [note] : (string[])[]])
        {
            Label label = _layout.Caption(parent: parent, text: text, height: OutcomeLayout.TextLine);
            label.Name = _texts.Count == 0 ? "Title" : "Text" + _texts.Count;
            if (_texts.Count == 0)
            {
                label.ThemeTypeVariation = "Heading";
                label.AddThemeFontSizeOverride(name: "font_size", fontSize: titleSize);
                label.AddThemeConstantOverride(name: "line_spacing", constant: 0);
            }

            label.AddThemeColorOverride(name: "font_color", color: StylePalette.Text);
            _texts.Add(item: label);
        }

        foreach (OutcomeButton meaning in view.Buttons)
        {
            Button button = _layout.ButtonAt(parent: parent, name: meaning.ToString(), text: _context.Copy.Text(
                    id: OutcomeState.TextId(button: meaning)), at: default, action: () => _press(obj: meaning));
            button.ThemeTypeVariation = _buttons.Count == 0 ? "AccentButton" : "";
            button.AccessibilityName = button.Text;
            _buttons.Add(item: button);
        }
    }

    /// <summary>Wraps every text at a width and counts its lines.</summary>
    internal ImmutableArray<int> Wrap(int width)
    {
        _context.Gateway.RequireThread();
        foreach (Label label in _texts)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.UpdateMinimumSize();
            label.Size = new Vector2(x: width, y: OutcomeLayout.TextLine);
        }

        return [.. _texts.Select(selector: label => label.GetLineCount())];
    }

    /// <summary>
    /// Puts the texts and the buttons to their places, moved by an offset. The box of each text holds all its lines.
    /// </summary>
    internal void Place(OutcomeLayout places, ImmutableArray<int> lines, int titleLine, Vector2I offset, int left)
    {
        _context.Gateway.RequireThread();
        for (int index = 0; index < _texts.Count; index++)
        {
            Label label = _texts[index: index];
            label.Position = offset + new Vector2(x: left, y: places.Tops[index: index]);
            label.Size = new Vector2(x: label.Size.X, y: lines[index: index]
                    * (index == 0 ? titleLine : OutcomeLayout.TextLine));
        }

        foreach ((Button button, InventoryModelRect at) in _buttons.Zip(second: places.Buttons))
        {
            _layout.Put(control: button, frame: at with { X = at.X + offset.X, Y = at.Y + offset.Y });
        }
    }

    private readonly SurfaceContext _context;
    private readonly Action<OutcomeButton> _press;
    private readonly FoundationCampLayout _layout;
    private readonly List<Label> _texts = [];
    private readonly List<Button> _buttons = [];

    private ImmutableArray<double> Widths(IEnumerable<Control> controls)
    {
        _context.Gateway.RequireThread();
        return [.. controls.Select(selector: control =>
        {
            control.UpdateMinimumSize();
            return (double)control.GetCombinedMinimumSize().X;
        })];
    }
}
