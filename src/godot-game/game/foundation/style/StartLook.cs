using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Gives the parts of the start screens their look: the one filled button of a screen, a row of a list and a text. The
/// other buttons have theirs from the theme of the scene.
/// </summary>
internal static class StartLook
{
    /// <summary>
    /// Gives a start screen its two weights: a normal one for everything, and a bold one for its headings. The engine
    /// has one font between both, so each weight is made from it, also for letters that come from the computer. Call it
    /// before the screen gets its controls, because some of them are measured at once.
    /// </summary>
    internal static void Weigh(Control screen, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var theme = new Theme { DefaultFont = Weight(strength: Normal) };
        theme.SetTypeVariation(themeType: Headings, baseType: "Label");
        theme.SetFont(name: "font", themeType: Headings, font: Weight(strength: Bold));
        theme.SetColor(name: "font_color", themeType: "Label", color: StylePalette.StartText);
        screen.Theme = theme;
        if (screen.GetNodeOrNull<Label>(path: "Title") is { } title)
        {
            title.ThemeTypeVariation = Headings;
        }
    }

    /// <summary>Writes a line that can tell an error. Only an error has the warning colour.</summary>
    internal static void Tell(Label line, string text, bool wrong, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        line.Text = text;
        Warn(line: line, wrong: wrong, gateway: gateway);
    }

    /// <summary>Gives a line the warning colour, or the usual one of its theme again.</summary>
    internal static void Warn(Label line, bool wrong, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (!wrong)
        {
            line.RemoveThemeColorOverride(name: "font_color");
        }
        else if (!line.HasThemeColorOverride(name: "font_color"))
        {
            line.AddThemeColorOverride(name: "font_color", color: StylePalette.WarningTint);
        }
    }

    /// <summary>
    /// Gives a button the font of its width: 24 px from 200 px on, and 20 px below. <paramref name="width"/> is the
    /// one of the place, because a longer text makes the button itself wider.
    /// </summary>
    internal static void Size(Button button, int width, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        button.AddThemeFontSizeOverride(name: "font_size", fontSize: width < WideButton ? NarrowSize : HeadingSize);
    }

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

    /// <summary>
    /// Makes a text of a start screen that wraps in its place. From the size of a heading on it is bold.
    /// </summary>
    internal static Label Text(string name, int size, MainThreadGateway gateway, Color? color = null)
    {
        gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ThemeTypeVariation = size >= HeadingSize ? Headings : "",
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        label.AddThemeColorOverride(name: "font_color", color: color ?? StylePalette.StartText);
        return label;
    }

    /// <summary>The free room at both sides of the text of a button, with its frame.</summary>
    private const int Room = 16;
    private const int Line = 4;
    private const int ErrorLine = 2;
    private const int HeadingSize = 24;
    private const int NarrowSize = 20;
    private const int WideButton = 200;
    private const string Headings = "StartHeading";

    /// <summary>
    /// How much thicker than the font of the engine a weight is. Its strokes are 0.115 of the font size wide. With
    /// these values they are 0.090 and 0.147 wide, as in the normal and the bold cut of the same family.
    /// </summary>
    private const float Normal = -0.4f;
    private const float Bold = 0.5f;

    private static FontVariation Weight(float strength)
    {
        return new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = strength };
    }
}
