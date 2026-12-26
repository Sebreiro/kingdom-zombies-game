using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Builds the "Last camp" theme in code: dark steel panels, bone text and hazard orange for focus and active state.
/// It knows no screen, so any control of a run can use it. The caller gives the packaged font and the sheet with the
/// rust and blood shapes; without a sheet the theme still works and the painted parts stay plain.
/// </summary>
internal sealed class StyleTheme
{
    /// <summary>The name of the theme resource, and the type its own icons are stored under.</summary>
    internal const string ThemeName = "LastCamp";
    /// <summary>The theme icon that holds the rust and blood sheet, stored under <see cref="ThemeName"/>.</summary>
    internal const string SheetIcon = "sheet";
    /// <summary>The distance between the text on a tape and both ends of the tape.</summary>
    internal const int TapeAcross = 10;

    internal static Theme Build(MainThreadGateway gateway, Font font, Texture2D? sheet)
    {
        gateway.RequireThread();
        var theme = new Theme { ResourceName = ThemeName, DefaultFont = font, DefaultFontSize = TextSize };
        var style = new StyleTheme(gateway: gateway, theme: theme, font: font);
        style.AddButtons();
        style.AddTabButton();
        style.AddSelectedButtons();
        style.AddAccentButton();
        style.AddTapeButtons();
        style.AddLabels();
        style.AddFields();
        style.AddPanels();
        style.AddPopups();
        style.AddScrollBars();
        style.AddContainers();
        if (sheet is not null)
        {
            theme.SetIcon(name: SheetIcon, themeType: ThemeName, texture: sheet);
        }

        return theme;
    }

    private const int TextSize = 16;
    private const int ButtonAcross = 14;
    private const int ButtonDown = 6;

    private readonly MainThreadGateway _gateway;
    private readonly Theme _theme;
    private readonly Font _font;

    private StyleTheme(MainThreadGateway gateway, Theme theme, Font font)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _theme = theme;
        _font = font;
    }

    private void AddButtons()
    {
        _gateway.RequireThread();
        foreach (string type in (string[])["Button", "OptionButton"])
        {
            StyleBoxFlat pressed = ButtonBox(fill: StylePalette.Cell, line: StylePalette.Accent);
            _theme.SetStylebox(name: "normal", themeType: type,
                    texture: ButtonBox(fill: StylePalette.Button, line: StylePalette.PanelFrame));
            _theme.SetStylebox(name: "hover", themeType: type,
                    texture: ButtonBox(fill: StylePalette.ButtonHover, line: StylePalette.Accent));
            _theme.SetStylebox(name: "pressed", themeType: type, texture: pressed);
            _theme.SetStylebox(name: "hover_pressed", themeType: type, texture: pressed);
            _theme.SetStylebox(name: "disabled", themeType: type,
                    texture: ButtonBox(fill: StylePalette.Panel, line: StylePalette.CellLine));
            _theme.SetStylebox(name: "focus", themeType: type,
                    texture: Ring(line: StylePalette.Accent, across: ButtonAcross, down: ButtonDown));
            _theme.SetFontSize(name: "font_size", themeType: type, fontSize: TextSize);
            SetButtonText(type: type, normal: StylePalette.Text, hover: StylePalette.Text, pressed: StylePalette.Text,
                    disabled: StylePalette.TextDisabled);
        }
    }

    /// <summary>
    /// A tab of a screen. The open tab is filled with the accent colour, so its focus ring is bone, not orange. The
    /// narrow side margins leave room for the meters beside the tabs.
    /// </summary>
    private void AddTabButton()
    {
        _gateway.RequireThread();
        const string Type = "TabButton";
        const int Across = 10;
        StyleBoxFlat open = Box(fill: StylePalette.Accent, line: StylePalette.Accent, across: Across, down: ButtonDown);
        _theme.SetTypeVariation(themeType: Type, baseType: "Button");
        _theme.SetStylebox(name: "normal", themeType: Type, texture: Box(fill: StylePalette.Button,
                line: StylePalette.PanelFrame, across: Across, down: ButtonDown));
        _theme.SetStylebox(name: "hover", themeType: Type, texture: Box(fill: StylePalette.ButtonHover,
                line: StylePalette.Accent, across: Across, down: ButtonDown));
        _theme.SetStylebox(name: "pressed", themeType: Type, texture: open);
        _theme.SetStylebox(name: "hover_pressed", themeType: Type, texture: open);
        _theme.SetStylebox(name: "disabled", themeType: Type, texture: Box(fill: StylePalette.Panel,
                line: StylePalette.CellLine, across: Across, down: ButtonDown));
        _theme.SetStylebox(name: "focus", themeType: Type,
                texture: Ring(line: StylePalette.Text, across: Across, down: ButtonDown));
        _theme.SetFont(name: "font", themeType: Type, font: Bold(spacing: 0));
        SetButtonText(type: Type, normal: StylePalette.TextQuiet, hover: StylePalette.Text,
                pressed: StylePalette.OnAccent, disabled: StylePalette.TextDisabled);
    }

    /// <summary>
    /// A chosen row. It stays dark, because the rows hold light labels of their own. SelectedButton is a toggle that
    /// shows it while pressed; CurrentButton is a plain button that shows it always.
    /// </summary>
    private void AddSelectedButtons()
    {
        _gateway.RequireThread();
        StyleBoxFlat chosen = ButtonBox(fill: StylePalette.Cell, line: StylePalette.Accent);
        chosen.SetBorderWidthAll(width: 2);
        chosen.BorderWidthLeft = 5;
        foreach (string type in (string[])["SelectedButton", "CurrentButton"])
        {
            _theme.SetTypeVariation(themeType: type, baseType: "Button");
            _theme.SetStylebox(name: "pressed", themeType: type, texture: chosen);
            _theme.SetStylebox(name: "hover_pressed", themeType: type, texture: chosen);
        }

        _theme.SetStylebox(name: "normal", themeType: "CurrentButton", texture: chosen);
        _theme.SetStylebox(name: "hover", themeType: "CurrentButton", texture: chosen);
    }

    /// <summary>The one button a screen waits for. While it is disabled it looks like every disabled button.</summary>
    private void AddAccentButton()
    {
        _gateway.RequireThread();
        const string Type = "AccentButton";
        Color light = StylePalette.Accent.Lightened(amount: 0.2f);
        _theme.SetTypeVariation(themeType: Type, baseType: "Button");
        foreach ((string state, Color fill) in new[] { ("normal", StylePalette.Accent), ("hover", light),
            ("pressed", light), ("hover_pressed", light) })
        {
            _theme.SetStylebox(name: state, themeType: Type, texture: ButtonBox(fill: fill, line: fill));
        }

        _theme.SetStylebox(name: "focus", themeType: Type,
                texture: Ring(line: StylePalette.Text, across: ButtonAcross, down: ButtonDown));
        SetButtonText(type: Type, normal: StylePalette.OnAccent, hover: StylePalette.OnAccent,
                pressed: StylePalette.OnAccent, disabled: StylePalette.TextDisabled);
    }

    /// <summary>
    /// A button with the text of a tape label. Its boxes are empty, because <see cref="StyleDecor.TapeButton"/> paints
    /// the torn strip behind it. TapeListButton keeps the space of the list mark free after its text.
    /// </summary>
    private void AddTapeButtons()
    {
        _gateway.RequireThread();
        const int Down = 2;
        foreach ((string type, int mark) in new[] { ("TapeButton", 0), ("TapeListButton", StylePainter.ListMarkSpace) })
        {
            var empty = new StyleBoxEmpty
            {
                ContentMarginLeft = TapeAcross,
                ContentMarginRight = TapeAcross + mark,
                ContentMarginTop = Down,
                ContentMarginBottom = Down,
            };
            _theme.SetTypeVariation(themeType: type, baseType: "Button");
            foreach (string state in (string[])["normal", "hover", "pressed", "hover_pressed", "disabled"])
            {
                _theme.SetStylebox(name: state, themeType: type, texture: empty);
            }

            _theme.SetStylebox(name: "focus", themeType: type,
                    texture: Ring(line: StylePalette.Accent, across: TapeAcross, down: Down));
            _theme.SetFont(name: "font", themeType: type, font: Bold(spacing: 1));
            SetButtonText(type: type, normal: StylePalette.OnTape, hover: StylePalette.OnTape,
                    pressed: StylePalette.OnTape, disabled: StylePalette.OnTape);
        }
    }

    private void AddLabels()
    {
        _gateway.RequireThread();
        AddLabel(type: "Label", font: _font, size: TextSize, spacing: 5, color: StylePalette.Text);
        AddLabel(type: "Body", font: _font, size: TextSize, spacing: 5, color: StylePalette.Text);
        AddLabel(type: "QuietLabel", font: _font, size: TextSize, spacing: 5, color: StylePalette.TextQuiet);
        AddLabel(type: "DisabledLabel", font: _font, size: TextSize, spacing: 5, color: StylePalette.TextDisabled);
        AddLabel(type: "ControlLabel", font: _font, size: 20, spacing: 7, color: StylePalette.Text);
        AddLabel(type: "Heading", font: Bold(spacing: 0), size: 24, spacing: 1, color: StylePalette.Text);
        AddLabel(type: "TapeLabel", font: Bold(spacing: 1), size: TextSize, spacing: 1, color: StylePalette.OnTape);
        _theme.SetStylebox(name: "normal", themeType: "TapeLabel",
                texture: new StyleBoxEmpty { ContentMarginLeft = TapeAcross, ContentMarginRight = TapeAcross });
    }

    /// <summary>
    /// Sets one label type. The font and its size are always written: a theme answers with its default font for a
    /// type that has none, before it asks the base type.
    /// </summary>
    private void AddLabel(string type, Font font, int size, int spacing, Color color)
    {
        _gateway.RequireThread();
        if (type is not "Label")
        {
            _theme.SetTypeVariation(themeType: type, baseType: "Label");
        }

        _theme.SetFont(name: "font", themeType: type, font: font);
        _theme.SetFontSize(name: "font_size", themeType: type, fontSize: size);
        _theme.SetConstant(name: "line_spacing", themeType: type, constant: spacing);
        _theme.SetColor(name: "font_color", themeType: type, color: color);
    }

    private void AddFields()
    {
        _gateway.RequireThread();
        const string Type = "LineEdit";
        const int Across = 8;
        const int Down = 5;
        _theme.SetStylebox(name: "normal", themeType: Type, texture: Box(fill: StylePalette.EmptySlot,
                line: StylePalette.PanelLine, across: Across, down: Down));
        _theme.SetStylebox(name: "read_only", themeType: Type, texture: Box(fill: StylePalette.Panel,
                line: StylePalette.CellLine, across: Across, down: Down));
        _theme.SetStylebox(name: "focus", themeType: Type,
                texture: Ring(line: StylePalette.Accent, across: Across, down: Down));
        _theme.SetColor(name: "font_color", themeType: Type, color: StylePalette.Text);
        _theme.SetColor(name: "font_selected_color", themeType: Type, color: StylePalette.Text);
        _theme.SetColor(name: "font_uneditable_color", themeType: Type, color: StylePalette.TextDisabled);
        _theme.SetColor(name: "font_placeholder_color", themeType: Type, color: StylePalette.TextDisabled);
        _theme.SetColor(name: "caret_color", themeType: Type, color: StylePalette.Accent);
        _theme.SetColor(name: "selection_color", themeType: Type,
                color: StylePalette.Accent with { A = 0.35f });
    }

    private void AddPanels()
    {
        _gateway.RequireThread();
        StyleBoxFlat padded = Box(fill: StylePalette.Panel, line: StylePalette.PanelFrame, across: 16, down: 8);
        _theme.SetTypeVariation(themeType: "ToastPanel", baseType: "PanelContainer");
        _theme.SetStylebox(name: "panel", themeType: "PanelContainer", texture: padded);
        _theme.SetStylebox(name: "panel", themeType: "ToastPanel", texture: padded);
        _theme.SetStylebox(name: "panel", themeType: "Panel",
                texture: Box(fill: StylePalette.Panel, line: StylePalette.PanelFrame, across: 0, down: 0));
    }

    /// <summary>
    /// The menus and the details of an item. The details are opaque: they can lie over the light tape of a bag window,
    /// and its text must not show through.
    /// </summary>
    private void AddPopups()
    {
        _gateway.RequireThread();
        const string Menu = "PopupMenu";
        _theme.SetStylebox(name: "panel", themeType: Menu,
                texture: Box(fill: StylePalette.Panel, line: StylePalette.PanelFrame, across: 8, down: 6));
        _theme.SetStylebox(name: "hover", themeType: Menu,
                texture: Box(fill: StylePalette.ButtonHover, line: StylePalette.Accent, across: 4, down: 2));
        _theme.SetFontSize(name: "font_size", themeType: Menu, fontSize: TextSize);
        _theme.SetColor(name: "font_color", themeType: Menu, color: StylePalette.Text);
        _theme.SetColor(name: "font_hover_color", themeType: Menu, color: StylePalette.Text);
        _theme.SetColor(name: "font_disabled_color", themeType: Menu, color: StylePalette.TextDisabled);
        _theme.SetStylebox(name: "panel", themeType: "TooltipPanel", texture: Box(
                fill: new Color(code: "#0f0d0b"), line: StylePalette.Accent, across: 12, down: 8));
        _theme.SetFontSize(name: "font_size", themeType: "TooltipLabel", fontSize: TextSize);
        _theme.SetColor(name: "font_color", themeType: "TooltipLabel", color: StylePalette.Text);
    }

    /// <summary>
    /// Slim scroll bars. Godot takes the thickness from the margins of the track, and its own theme has no arrow icons,
    /// so none are set here.
    /// </summary>
    private void AddScrollBars()
    {
        _gateway.RequireThread();
        const int Half = 4;
        StyleBoxFlat grabber = Box(fill: StylePalette.PanelFrame, line: StylePalette.PanelFrame, across: Half,
                down: Half);
        StyleBoxFlat active = Box(fill: StylePalette.Accent, line: StylePalette.Accent, across: Half, down: Half);
        foreach (string type in (string[])["VScrollBar", "HScrollBar"])
        {
            int across = type is "VScrollBar" ? Half : 0;
            _theme.SetStylebox(name: "scroll", themeType: type, texture: Box(fill: StylePalette.EmptySlot,
                    line: StylePalette.EmptySlot, across: across, down: Half - across));
            _theme.SetStylebox(name: "scroll_focus", themeType: type, texture: Box(fill: StylePalette.EmptySlot,
                    line: StylePalette.Accent, across: across, down: Half - across));
            _theme.SetStylebox(name: "grabber", themeType: type, texture: grabber);
            _theme.SetStylebox(name: "grabber_highlight", themeType: type, texture: active);
            _theme.SetStylebox(name: "grabber_pressed", themeType: type, texture: active);
        }
    }

    private void AddContainers()
    {
        _gateway.RequireThread();
        foreach (string type in (string[])["VBoxContainer", "HBoxContainer", "HFlowContainer", "VFlowContainer"])
        {
            _theme.SetConstant(name: "separation", themeType: type, constant: 8);
        }
    }

    private void SetButtonText(string type, Color normal, Color hover, Color pressed, Color disabled)
    {
        _gateway.RequireThread();
        _theme.SetColor(name: "font_color", themeType: type, color: normal);
        _theme.SetColor(name: "font_focus_color", themeType: type, color: normal);
        _theme.SetColor(name: "font_hover_color", themeType: type, color: hover);
        _theme.SetColor(name: "font_pressed_color", themeType: type, color: pressed);
        _theme.SetColor(name: "font_hover_pressed_color", themeType: type, color: pressed);
        _theme.SetColor(name: "font_disabled_color", themeType: type, color: disabled);
    }

    private FontVariation Bold(int spacing)
    {
        _gateway.RequireThread();
        return new FontVariation { BaseFont = _font, VariationEmbolden = 0.5f, SpacingGlyph = spacing };
    }

    private StyleBoxFlat ButtonBox(Color fill, Color line)
    {
        _gateway.RequireThread();
        return Box(fill: fill, line: line, across: ButtonAcross, down: ButtonDown);
    }

    /// <summary>A square box with a one pixel border and the given content margins.</summary>
    private StyleBoxFlat Box(Color fill, Color line, int across, int down)
    {
        _gateway.RequireThread();
        var box = new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = line,
            AntiAliasing = false,
            ContentMarginLeft = across,
            ContentMarginRight = across,
            ContentMarginTop = down,
            ContentMarginBottom = down,
        };
        box.SetBorderWidthAll(width: 1);
        return box;
    }

    /// <summary>A focus ring: a two pixel border without a fill, drawn over the control.</summary>
    private StyleBoxFlat Ring(Color line, int across, int down)
    {
        _gateway.RequireThread();
        StyleBoxFlat ring = Box(fill: Colors.Transparent, line: line, across: across, down: down);
        ring.DrawCenter = false;
        ring.SetBorderWidthAll(width: 2);
        return ring;
    }
}
