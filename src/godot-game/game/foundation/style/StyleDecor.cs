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
        Control tape = Plain(name: "Tape");
        tape.ShowBehindParent = true;
        tape.Draw += () => _painter.Tape(target: tape, rect: new Rect2(position: Vector2.Zero, size: tape.Size));
        label.AddChild(node: tape);
        tape.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return label;
    }

    private const float TapeHeight = 24;

    private readonly StylePainter _painter;
    private readonly MainThreadGateway _gateway;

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
