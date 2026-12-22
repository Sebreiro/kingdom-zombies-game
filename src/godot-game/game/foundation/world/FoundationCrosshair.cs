using System;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The aim of a bow: the cross on the world input surface, which replaces the system pointer while it shows, a ring
/// around it that fills with the power of the draw, and the preview of the arrow's path.
/// </summary>
internal sealed class FoundationCrosshair : IDisposable
{
    /// <summary>Gives the system pointer back; the surface frees the drawn cross with its other children.</summary>
    public void Dispose()
    {
        Show(visible: false);
        _node.Draw -= PaintPower;
        _path.Dispose();
    }

    internal FoundationCrosshair(Control surface, Node2D world, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _surface = surface;
        _path = new FoundationArrowPreview(world: world, gateway: gateway);
        _node = new Node2D { Name = "Aim", Visible = false, ZIndex = 48 };
        _node.Draw += PaintPower;
        _surface.AddChild(node: _node);
        _node.AddChild(node: Stroke(from: new Vector2(x: -3, y: 0), to: new Vector2(x: 4, y: 0)));
        _node.AddChild(node: Stroke(from: new Vector2(x: 0, y: -3), to: new Vector2(x: 0, y: 4)));
    }

    /// <summary>
    /// Shows the cross at the pointer, with the running draw, or gives the system pointer back. Nothing of a draw
    /// shows without the cross.
    /// </summary>
    internal void Show(bool visible, LocalDraw? draw = null, EquipmentProjectionFrame? frame = null)
    {
        _gateway.RequireThread();
        LocalDraw? shown = visible ? draw : null;
        _path.Show(draw: shown, frame: frame);
        Follow(power: shown?.Fraction);
        if (visible)
        {
            Vector2 point = _surface.GetLocalMousePosition();
            _node.Position = new Vector2(x: MathF.Round(x: point.X), y: MathF.Round(x: point.Y));
        }

        if (_node.Visible == visible)
        {
            return;
        }

        _node.Visible = visible;
        if (visible)
        {
            _previousMouseMode = Input.MouseMode;
            Input.MouseMode = Input.MouseModeEnum.Hidden;
        }
        else if (_previousMouseMode is { } previous)
        {
            Input.MouseMode = previous;
            _previousMouseMode = null;
        }
    }

    private const float RingRadius = 15;

    /// <summary>The time in which the ring settles after the bow became full, in milliseconds.</summary>
    private const double PulseMilliseconds = 220;

    private readonly MainThreadGateway _gateway;
    private readonly Control _surface;
    private readonly Node2D _node;
    private readonly FoundationArrowPreview _path;
    private Input.MouseModeEnum? _previousMouseMode;
    private double? _power;
    private ulong _fullAt;

    private Line2D Stroke(Vector2 from, Vector2 to)
    {
        _gateway.RequireThread();
        return new Line2D { Points = [from, to], Width = 1, DefaultColor = new Color(r: 0.95f, g: 0.93f, b: 0.85f) };
    }

    private void Follow(double? power)
    {
        _gateway.RequireThread();
        if (power >= 1 && !(_power >= 1))
        {
            _fullAt = Time.GetTicksMsec();
        }

        if (power.HasValue || _power.HasValue)
        {
            _node.QueueRedraw();
        }

        _power = power;
    }

    /// <summary>
    /// Draws the power ring: an empty track, the drawn share clockwise from the top, and at full draw a closed warm
    /// ring with a halo that settles.
    /// </summary>
    private void PaintPower()
    {
        _gateway.RequireThread();
        if (_power is not { } power)
        {
            return;
        }

        Ring(radius: RingRadius, share: 1, color: FoundationArrowPreview.Rim, opacity: 0.6f, width: 6);
        Ring(radius: RingRadius, share: 1, color: FoundationArrowPreview.Light, opacity: 0.28f, width: 2);
        if (power < 1)
        {
            Ring(radius: RingRadius, share: (float)power, color: FoundationArrowPreview.Light, opacity: 1, width: 3.4f);
            return;
        }

        float settle = 1 - (float)Math.Min(val1: 1, val2: (Time.GetTicksMsec() - _fullAt) / PulseMilliseconds);
        Ring(radius: RingRadius, share: 1, color: FoundationArrowPreview.Full, opacity: 1, width: 4);
        Ring(radius: RingRadius + 4.5f + 7 * settle, share: 1, color: FoundationArrowPreview.Full,
                opacity: 0.45f + 0.4f * settle, width: 1.6f);
    }

    private void Ring(float radius, float share, Color color, float opacity, float width)
    {
        _gateway.RequireThread();
        if (share > 0)
        {
            _node.DrawArc(center: new Vector2(x: 0.5f, y: 0.5f), radius: radius, startAngle: -Mathf.Pi / 2,
                    endAngle: -Mathf.Pi / 2 + Mathf.Tau * share, pointCount: 48,
                    color: new Color(r: color.R, g: color.G, b: color.B, a: opacity), width: width, antialiased: true);
        }
    }
}
