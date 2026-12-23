using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Draws the parts of the "Last camp" style on any canvas item. Call a method only inside that item's <c>Draw</c>
/// signal. Straight parts are drawn as shapes, so they stay sharp at every window size; rust and blood come from the
/// sheet the theme carries and are left out when it has none.
/// </summary>
internal sealed class StylePainter
{
    /// <summary>The space a list mark needs at the end of a tape, with its distance to the text.</summary>
    internal const int ListMarkSpace = 16;

    internal StylePainter(MainThreadGateway gateway, Theme? theme)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _sheet = theme is not null && theme.HasIcon(name: StyleTheme.SheetIcon, themeType: StyleTheme.ThemeName)
                ? theme.GetIcon(name: StyleTheme.SheetIcon, themeType: StyleTheme.ThemeName) : null;
    }

    /// <summary>Darkens the world behind a full-screen layer, more at the edges than in the middle.</summary>
    internal void Backdrop(CanvasItem target, Vector2 size)
    {
        _gateway.RequireThread();
        _backdrop ??= Radial();
        target.DrawTextureRect(texture: _backdrop, rect: new Rect2(position: Vector2.Zero, size: size), tile: false);
    }

    /// <summary>
    /// Draws a rusted steel panel: fill, rust, a thin double frame and a rivet near each corner. With
    /// <paramref name="blood"/> one splash lies in the lower right corner, partly behind the frame.
    /// </summary>
    internal void Steel(CanvasItem target, Rect2 rect, bool blood)
    {
        _gateway.RequireThread();
        target.DrawRect(rect: rect, color: StylePalette.Panel);
        if (_sheet is not null)
        {
            target.DrawTextureRectRegion(texture: _sheet, rect: rect, srcRect: _rust,
                    modulate: new Color(r: 1, g: 1, b: 1, a: RustOpacity));
            if (blood)
            {
                float side = Math.Min(val1: BloodSize, val2: rect.Size.X / 4);
                var splash = new Rect2(position: rect.End + _bloodOverlap - new Vector2(x: side, y: side),
                        size: new Vector2(x: side, y: side));
                target.DrawTextureRectRegion(texture: _sheet, rect: splash, srcRect: _splash);
            }
        }

        Outline(target: target, rect: rect, inset: 0, color: StylePalette.PanelFrame);
        Outline(target: target, rect: rect, inset: InnerLine, color: StylePalette.PanelLine);
        foreach (float x in (float[])[rect.Position.X + RivetInset, rect.End.X - RivetInset])
        {
            foreach (float y in (float[])[rect.Position.Y + RivetInset, rect.End.Y - RivetInset])
            {
                target.DrawCircle(position: new Vector2(x: x, y: y), radius: RivetRadius, color: StylePalette.Rivet,
                        antialiased: true);
                target.DrawCircle(position: new Vector2(x: x - 0.8f, y: y - 0.8f), radius: RivetRadius / 2,
                        color: StylePalette.RivetLight, antialiased: true);
            }
        }
    }

    /// <summary>Draws a strip of tape with torn left and right ends, brighter under the pointer.</summary>
    internal void Tape(CanvasItem target, Rect2 rect, bool hovered)
    {
        _gateway.RequireThread();
        float step = rect.Size.Y / (_leftTear.Length - 1);
        IEnumerable<Vector2> left = _leftTear.Select(selector: (deep, index) =>
                new Vector2(x: rect.Position.X + deep, y: rect.Position.Y + (step * index)));
        IEnumerable<Vector2> right = _rightTear.Select(selector: (deep, index) =>
                new Vector2(x: rect.End.X - deep, y: rect.Position.Y + (step * index)));
        target.DrawColoredPolygon(points: [.. left, .. right.Reverse()],
                color: hovered ? StylePalette.Tape.Lightened(amount: 0.2f) : StylePalette.Tape);
        float edge = rect.End.Y - 1;
        target.DrawLine(from: new Vector2(x: rect.Position.X + _leftTear[^1], y: edge),
                to: new Vector2(x: rect.End.X - _rightTear[^1], y: edge),
                color: StylePalette.OnTape with { A = 0.3f }, width: 1);
    }

    /// <summary>
    /// Draws the mark of a heading that opens a list: a small triangle that points down, inside the right end of the
    /// tape. The theme keeps the text of such a heading out of <see cref="ListMarkSpace"/>.
    /// </summary>
    internal void ListMark(CanvasItem target, Rect2 rect, bool enabled)
    {
        _gateway.RequireThread();
        const float Width = 10;
        const float Height = 6;
        var corner = new Vector2(x: rect.End.X - StyleTheme.TapeAcross - Width,
                y: MathF.Round(x: rect.GetCenter().Y - (Height / 2)));
        target.DrawColoredPolygon(points: [corner, corner + new Vector2(x: Width, y: 0),
            corner + new Vector2(x: Width / 2, y: Height)],
                color: enabled ? StylePalette.OnTape : StylePalette.OnTape with { A = 0.35f });
    }

    /// <summary>Draws slanted orange and dark stripes, cut straight at both ends of the rectangle.</summary>
    internal void Hazard(CanvasItem target, Rect2 rect)
    {
        _gateway.RequireThread();
        target.DrawRect(rect: rect, color: StylePalette.EmptySlot);
        Vector2[] whole = [rect.Position, new(x: rect.End.X, y: rect.Position.Y), rect.End,
            new(x: rect.Position.X, y: rect.End.Y)];
        float slant = rect.Size.Y;
        for (float x = rect.Position.X - slant; x < rect.End.X; x += Stripe * 2)
        {
            Vector2[] stripe = [new(x: x + slant, y: rect.Position.Y), new(x: x + slant + Stripe, y: rect.Position.Y),
                new(x: x + Stripe, y: rect.End.Y), new(x: x, y: rect.End.Y)];
            if (x >= rect.Position.X && x + slant + Stripe <= rect.End.X)
            {
                target.DrawColoredPolygon(points: stripe, color: StylePalette.Accent);
            }
            else if (rect.End.X - x >= 1)
            {
                foreach (Vector2[] part in Geometry2D.IntersectPolygons(polygonA: stripe, polygonB: whole))
                {
                    target.DrawColoredPolygon(points: part, color: StylePalette.Accent);
                }
            }
        }
    }

    /// <summary>
    /// Draws a meter bar: a dark track with a thin outline, filled from the left. The fraction is limited to 0 to 1; a
    /// value that is not a number shows an empty bar.
    /// </summary>
    internal void Meter(CanvasItem target, Rect2 rect, float fraction, Color fill)
    {
        _gateway.RequireThread();
        target.DrawRect(rect: rect, color: StylePalette.EmptySlot);
        if (fraction > 0)
        {
            Rect2 inside = rect.Grow(by: -1);
            target.DrawRect(rect: new Rect2(position: inside.Position,
                    size: new Vector2(x: inside.Size.X * Math.Min(val1: fraction, val2: 1), y: inside.Size.Y)),
                    color: fill);
        }

        Outline(target: target, rect: rect, inset: 0, color: StylePalette.PanelLine);
    }

    private const float RustOpacity = 0.35f;
    /// <summary>The largest side of the blood splash, half its size on the sheet.</summary>
    private const float BloodSize = 90;
    /// <summary>The distance between the frame of a panel and the line inside it.</summary>
    private const float InnerLine = 3;
    private const float RivetInset = 9;
    private const float RivetRadius = 3;
    private const float Stripe = 14;

    /// <summary>The rust and the splash on the sheet, as tools/interface-art/generate.cjs places them.</summary>
    private static readonly Rect2 _rust = new(x: 0, y: 0, width: 640, height: 640);
    private static readonly Rect2 _splash = new(x: 656, y: 0, width: 176, height: 176);
    /// <summary>How far the picture of the splash passes the corner. Its ink then crosses the frame a little.</summary>
    private static readonly Vector2 _bloodOverlap = new(x: 8, y: 12);
    /// <summary>How deep each point of a torn tape end lies inside the strip, from top to bottom.</summary>
    private static readonly float[] _leftTear = [2, 5, 3, 4, 2];
    private static readonly float[] _rightTear = [3, 2, 5, 2, 4];

    private readonly MainThreadGateway _gateway;
    private readonly Texture2D? _sheet;
    private GradientTexture2D? _backdrop;

    /// <summary>Draws a one pixel frame whose outer edge lies <paramref name="inset"/> inside the rectangle.</summary>
    private void Outline(CanvasItem target, Rect2 rect, float inset, Color color)
    {
        _gateway.RequireThread();
        target.DrawRect(rect: rect.Grow(by: -inset - 0.5f), color: color, filled: false, width: 1);
    }

    private GradientTexture2D Radial()
    {
        _gateway.RequireThread();
        return new GradientTexture2D
        {
            Gradient = new Gradient
            {
                Offsets = [0, 1],
                Colors = [StylePalette.BackdropCentre, StylePalette.BackdropEdge],
            },
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(x: 0.5f, y: 0.5f),
            FillTo = new Vector2(x: 1, y: 1),
            Width = 256,
            Height = 256,
        };
    }
}
