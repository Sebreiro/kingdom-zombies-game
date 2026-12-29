using System;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Adds ready controls for the painted parts of the "Last camp" style. They are decoration only: they take no mouse
/// input and no focus, and none of them is a <c>Panel</c>, so they never count as the panel around a button. The parent
/// must have the theme of the style. <see cref="AddScreen"/> is the one exception: it adds the panel for the controls.
/// </summary>
internal sealed class StyleDecor
{
    /// <summary>The smallest height of a notice in play, the width of its bar and the space beside its text.</summary>
    internal const float NoticeHeight = 36;
    internal const float NoticeBar = 4;
    internal const float NoticeMargin = 14;
    internal const int NoticeText = 16;

    internal StyleDecor(StylePainter painter, MainThreadGateway gateway)
    {
        _painter = painter;
        _gateway = gateway;
    }

    /// <summary>Adds the dark layer over the world. It fills its parent and follows its size.</summary>
    internal Control AddBackdrop(Control parent)
    {
        _gateway.RequireThread();
        Control backdrop = Plain(name: "Backdrop");
        backdrop.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        backdrop.Draw += () => _painter.Backdrop(target: backdrop, size: backdrop.Size);
        parent.AddChild(node: backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return backdrop;
    }

    /// <summary>
    /// Adds the panel that holds the controls of a full-screen layer. It draws nothing, fills its parent and stops the
    /// mouse, so a control in it has the same place inside the panel and on the screen.
    /// </summary>
    internal Panel AddScreen(Control parent, string name)
    {
        _gateway.RequireThread();
        var screen = new Panel { Name = name, MouseFilter = Control.MouseFilterEnum.Stop };
        screen.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxEmpty());
        parent.AddChild(node: screen);
        screen.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return screen;
    }

    /// <summary>Adds a rusted steel panel, with a blood splash in its lower right corner if asked.</summary>
    internal Control AddSteel(Control parent, string name, Rect2 rect, bool blood)
    {
        _gateway.RequireThread();
        Control steel = Plain(name: name);
        steel.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        steel.Draw += () => _painter.Steel(target: steel, rect: new Rect2(position: Vector2.Zero, size: steel.Size),
                blood: blood);
        parent.AddChild(node: steel);
        steel.Position = rect.Position;
        steel.Size = rect.Size;
        return steel;
    }

    /// <summary>Adds the striped hazard line.</summary>
    internal Control AddHazard(Control parent, Rect2 rect)
    {
        _gateway.RequireThread();
        Control hazard = Plain(name: "HazardLine");
        hazard.Draw += () => _painter.Hazard(target: hazard,
                rect: new Rect2(position: Vector2.Zero, size: hazard.Size));
        parent.AddChild(node: hazard);
        hazard.Position = rect.Position;
        hazard.Size = rect.Size;
        return hazard;
    }

    /// <summary>
    /// Adds a heading on a strip of tape, as wide as its text and ending by <paramref name="limit"/>. It is drawn in
    /// capital letters, but its text stays as given. A heading that would cross the limit is cut with an ellipsis and
    /// carries its full text as a tooltip, so only that one listens to the mouse.
    /// </summary>
    internal Label AddTape(Control parent, string text, float left, float top, float limit)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Text = text,
            Uppercase = true,
            ThemeTypeVariation = "TapeLabel",
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        parent.AddChild(node: label);
        float width = label.GetCombinedMinimumSize().X;
        if (width > limit - left)
        {
            width = Math.Max(val1: limit - left, val2: 0);
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.TooltipText = text;
            label.MouseFilter = Control.MouseFilterEnum.Pass;
        }

        label.Position = new Vector2(x: left, y: top);
        label.Size = new Vector2(x: width, y: TapeHeight);
        _ = Strip(parent: label, hovered: static () => false);
        return label;
    }

    /// <summary>
    /// Makes a button look like a heading on tape. The strip has the size of the button, so its press area does not
    /// change. It is brighter while the pointer is on the button; the theme draws the focus ring over it. A button that
    /// opens a list has a list mark at its right end, which is pale while the button is disabled.
    /// </summary>
    internal void TapeButton(Button button, bool opensList)
    {
        _gateway.RequireThread();
        button.ThemeTypeVariation = opensList ? "TapeListButton" : "TapeButton";
        Control tape = Strip(parent: button, hovered: () => button.GetDrawMode() is BaseButton.DrawMode.Hover
                or BaseButton.DrawMode.HoverPressed);
        if (opensList)
        {
            tape.Draw += () => _painter.ListMark(target: tape,
                    rect: new Rect2(position: Vector2.Zero, size: tape.Size), enabled: !button.Disabled);
        }

        button.Draw += tape.QueueRedraw;
    }

    /// <summary>
    /// Gives a label the box of a short notice: a dark fill with a thin line and an accent bar at its left end. The box
    /// is as wide as the text. The width the label has now is the limit; a longer text wraps and the box grows down.
    /// The font measures the text, because a label that was wrapped does not know its new smallest width in this frame.
    /// </summary>
    internal static void Notice(MainThreadGateway gateway, Label label, Theme? theme)
    {
        gateway.RequireThread();
        float limit = label.Size.X;
        StyleBoxFlat box = NoticeBox(gateway: gateway);
        box.ContentMarginLeft = NoticeBar + NoticeMargin;
        box.ContentMarginRight = NoticeMargin;
        box.ContentMarginTop = 4;
        box.ContentMarginBottom = 4;
        label.Theme = theme;
        label.AddThemeStyleboxOverride(name: "normal", stylebox: box);
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: NoticeText);
        label.AddThemeColorOverride(name: "font_color", color: StylePalette.Text);
        label.VerticalAlignment = VerticalAlignment.Center;
        float width = NoticeBar + (2 * NoticeMargin) + MathF.Ceiling(x: label.GetThemeFont(name: "font").GetStringSize(
                text: label.Text, fontSize: NoticeText).X);
        label.AutowrapMode = width > limit ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        label.UpdateMinimumSize();
        label.Size = new Vector2(x: MathF.Min(x: width, y: limit), y: NoticeHeight);
        label.Draw += () => label.DrawRect(rect: new Rect2(x: 0, y: 0, width: NoticeBar, height: label.Size.Y),
                color: StylePalette.Accent);
    }

    /// <summary>Gives the box of a notice without the bar at its left end.</summary>
    internal static StyleBoxFlat NoticeBox(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var box = new StyleBoxFlat
        {
            BgColor = StylePalette.Panel with { A = 0.95f },
            BorderColor = StylePalette.PanelLine,
            AntiAliasing = false,
        };
        box.SetBorderWidthAll(width: 1);
        return box;
    }

    private const float TapeHeight = 24;

    private readonly StylePainter _painter;
    private readonly MainThreadGateway _gateway;

    /// <summary>Adds the strip of tape behind the text of its parent. It follows the parent's size.</summary>
    private Control Strip(Control parent, Func<bool> hovered)
    {
        _gateway.RequireThread();
        Control tape = Plain(name: "Tape");
        tape.ShowBehindParent = true;
        tape.Draw += () => _painter.Tape(target: tape, rect: new Rect2(position: Vector2.Zero, size: tape.Size),
                hovered: hovered());
        parent.AddChild(node: tape);
        tape.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return tape;
    }

    private Control Plain(string name)
    {
        _gateway.RequireThread();
        return new Control
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            FocusMode = Control.FocusModeEnum.None,
        };
    }
}
