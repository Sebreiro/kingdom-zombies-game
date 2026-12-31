using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Gives the parts of the start screens their look: the one filled button of a screen, a row of a list and a text. The
/// other buttons have theirs from the theme of the scene.
/// </summary>
internal static class StartLook
{
    /// <summary>Fills the main button of a screen. Disabled it looks like every other button.</summary>
    internal static void Fill(Button button, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        (string state, Color fill)[] looks =
        [
            ("normal", StylePalette.StartAccent), ("hover", StylePalette.StartAccentHover),
            ("pressed", StylePalette.StartAccentPressed), ("hover_pressed", StylePalette.StartAccentPressed),
        ];
        foreach ((string state, Color fill) in looks)
        {
            button.AddThemeStyleboxOverride(name: state, stylebox: new StyleBoxFlat
            {
                BgColor = fill,
                ContentMarginLeft = Room,
                ContentMarginRight = Room,
            });
        }

        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color",
            "font_hover_pressed_color", "font_focus_color" })
        {
            button.AddThemeColorOverride(name: state, color: StylePalette.StartGround);
        }
    }

    /// <summary>
    /// Makes the box of a list row. A selected row is dark with a bar at the left, and the focus is a closed ring.
    /// </summary>
    internal static StyleBoxFlat Row(bool selected, bool focused, bool hovered)
    {
        Color plain = hovered ? StylePalette.StartRowHover : StylePalette.StartRow;
        var box = new StyleBoxFlat
        {
            BgColor = selected ? StylePalette.StartRowSelected : plain,
            BorderColor = StylePalette.StartAccent,
            BorderWidthLeft = selected || focused ? Line : 0,
            ContentMarginLeft = Room,
            ContentMarginRight = Room,
            ContentMarginTop = 8,
            ContentMarginBottom = 8,
        };
        if (focused)
        {
            box.SetBorderWidthAll(width: Line);
        }

        return box;
    }

    /// <summary>
    /// Gives a button the look of a list row in each of its states. Its focus is drawn over that look, so it is only
    /// the ring.
    /// </summary>
    internal static void Rows(Button row, bool selected, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        foreach ((string state, bool chosen, bool hovered) in new[] { ("normal", selected, false),
            ("disabled", selected, false), ("hover", selected, true), ("pressed", true, false),
            ("hover_pressed", true, true) })
        {
            row.AddThemeStyleboxOverride(name: state, stylebox: Row(selected: chosen, focused: false,
                    hovered: hovered));
        }

        StyleBoxFlat ring = Row(selected: selected, focused: true, hovered: false);
        ring.DrawCenter = false;
        row.AddThemeStyleboxOverride(name: "focus", stylebox: ring);
    }

    /// <summary>Gives a field the border of a wrong value, or its usual look again.</summary>
    internal static void Mark(LineEdit field, bool wrong, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (!wrong)
        {
            field.RemoveThemeStyleboxOverride(name: "normal");
            field.RemoveThemeColorOverride(name: "font_color");
            return;
        }

        var box = new StyleBoxFlat
        {
            BgColor = StylePalette.StartRowSelected,
            BorderColor = StylePalette.WarningTint,
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 4,
            ContentMarginBottom = 4,
        };
        box.SetBorderWidthAll(width: ErrorLine);
        field.AddThemeStyleboxOverride(name: "normal", stylebox: box);
        field.AddThemeColorOverride(name: "font_color", color: StylePalette.WarningTint);
    }

    /// <summary>Makes a text of a start screen that wraps in its place.</summary>
    internal static Label Text(string name, int size, MainThreadGateway gateway, Color? color = null)
    {
        gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        label.AddThemeColorOverride(name: "font_color", color: color ?? StylePalette.StartText);
        return label;
    }

    /// <summary>The free room at both sides of the text of a button, with its frame.</summary>
    private const int Room = 16;
    private const int Line = 4;
    private const int ErrorLine = 2;
}
