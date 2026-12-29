using System;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Draws where the arrow of the local survivor's drawn bow will fly: dots along the path that grow smaller and
/// fainter, and a mark on the ground. Dark rims keep them readable in front of a bright sky and a dark wood alike.
/// </summary>
internal sealed class FoundationArrowPreview : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _node.Draw -= Paint;
        _node.GetParent()?.RemoveChild(node: _node);
        _node.QueueFree();
        _dot.Dispose();
    }

    internal FoundationArrowPreview(Node2D world, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _node = new Node2D
        {
            Name = "ArrowPreview",
            Visible = false,
            ZIndex = LayerZ,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
        world.AddChild(node: _node);
        _node.Draw += Paint;
    }

    /// <summary>The light tone of an aim that still gains power.</summary>
    internal static Color Light { get; } = new(r: 0.957f, g: 0.949f, b: 0.91f);

    /// <summary>The warm tone of a bow at full draw.</summary>
    internal static Color Full { get; } = new(r: 0.98f, g: 0.8f, b: 0.4f);

    internal static Color Rim { get; } = new(r: 0.094f, g: 0.145f, b: 0.169f);

    /// <summary>Shows the path of a draw, or nothing without one.</summary>
    internal void Show(LocalDraw? draw, EquipmentProjectionFrame? frame)
    {
        _gateway.RequireThread();
        _trail.Follow(draw: frame is null ? null : draw, ground: frame?.Ground ?? 0);
        _node.Visible = _trail.Count > 0;
        if (draw is null || frame is null || !_node.Visible)
        {
            return;
        }

        _origin = (frame.Origin, frame.Ground);
        _tone = draw.Fraction >= 1 ? Full : Light;
        _strength = Math.Min(val1: 1, val2: draw.Fraction / FadeInShare);
        _node.QueueRedraw();
    }

    /// <summary>Above the world and its cues, below the HUD.</summary>
    private const int LayerZ = 14;

    /// <summary>The first part of the draw, in which the dots appear; a quick tap shows no flash.</summary>
    private const double FadeInShare = 0.12;

    /// <summary>The size of the dot texture; a dot shows smaller.</summary>
    private const int DotPixels = 32;

    /// <summary>The share of a dot's radius that its light core takes; the rest is the dark rim.</summary>
    private const float CoreShare = 0.7f;

    private readonly MainThreadGateway _gateway;
    private readonly ImageTexture _dot = Dot();
    private readonly Node2D _node;
    private readonly ArrowTrail _trail = new();
    private (long x, long ground) _origin;
    private Color _tone;
    private double _strength;

    /// <summary>
    /// Makes the one picture of all dots: a white core, which takes the tone of the aim, in a dark rim. A picture is
    /// far cheaper to draw a hundred times in each frame than circles.
    /// </summary>
    private static ImageTexture Dot()
    {
        using var image = Image.CreateEmpty(width: DotPixels, height: DotPixels, useMipmaps: false,
                format: Image.Format.Rgba8);
        const float Radius = DotPixels / 2f;
        for (int index = 0; index < DotPixels * DotPixels; index++)
        {
            int x = index % DotPixels;
            int y = index / DotPixels;
            float distance = new Vector2(x: x + 0.5f - Radius, y: y + 0.5f - Radius).Length();
            float core = Math.Clamp(value: Radius * CoreShare - distance + 0.5f, min: 0, max: 1);
            Color color = Rim.Lerp(to: Colors.White, weight: core);
            color.A = Math.Clamp(value: Radius - distance, min: 0, max: 1) * (0.7f + 0.3f * core);
            image.SetPixel(x: x, y: y, color: color);
        }

        _ = image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image: image);
    }

    private static float Screen(double pixels)
    {
        return (float)(pixels / WorldCamera.Zoom);
    }

    private static Color Faded(Color color, double opacity)
    {
        return new Color(r: color.R, g: color.G, b: color.B, a: (float)opacity);
    }

    private Vector2 Point(double x, double y)
    {
        _gateway.RequireThread();
        return new Vector2(x: (float)((x - _origin.x) * 16 / 1000),
                y: WorldCamera.GroundWorldPixels - (float)((y - _origin.ground) * 16 / 1000));
    }

    private void Paint()
    {
        _gateway.RequireThread();
        for (int index = 0; index < _trail.Count; index++)
        {
            (double x, double y, double share) = _trail[index];
            float radius = Screen(pixels: 4.4 - 2 * share);
            var half = new Vector2(x: radius, y: radius);
            _node.DrawTextureRect(texture: _dot, rect: new Rect2(position: Point(x: x, y: y) - half, size: half * 2),
                    tile: false, modulate: Faded(color: _tone,
                            opacity: _strength * ArrowTrail.Strength(share: share)));
        }

        if (_trail.Landing is { } landing)
        {
            Mark(at: Point(x: landing.x, y: landing.y));
        }
    }

    /// <summary>Draws the landing mark: a small flat ring around the point on the ground.</summary>
    private void Mark(Vector2 at)
    {
        _gateway.RequireThread();
        double opacity = _strength * 0.75;
        _node.DrawSetTransform(position: at, rotation: 0, scale: new Vector2(x: 1, y: 0.42f));
        _node.DrawArc(center: Vector2.Zero, radius: Screen(pixels: 10), startAngle: 0, endAngle: Mathf.Tau,
                pointCount: 28, color: Faded(color: Rim, opacity: opacity), width: Screen(pixels: 7),
                antialiased: true);
        _node.DrawArc(center: Vector2.Zero, radius: Screen(pixels: 10), startAngle: 0, endAngle: Mathf.Tau,
                pointCount: 28, color: Faded(color: _tone, opacity: opacity), width: Screen(pixels: 2.6),
                antialiased: true);
        _node.DrawSetTransform(position: Vector2.Zero);
    }
}
