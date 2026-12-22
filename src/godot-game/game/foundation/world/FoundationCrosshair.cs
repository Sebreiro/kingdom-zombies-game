using System;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>The aim cross on the world input surface; it replaces the system pointer while it shows.</summary>
internal sealed class FoundationCrosshair : IDisposable
{
    /// <summary>Gives the system pointer back; the surface frees the drawn cross with its other children.</summary>
    public void Dispose()
    {
        Show(visible: false);
    }

    internal FoundationCrosshair(Control surface, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _surface = surface;
        _node = new Node2D { Name = "Aim", Visible = false, ZIndex = 48 };
        _surface.AddChild(node: _node);
        _node.AddChild(node: Stroke(from: new Vector2(x: -3, y: 0), to: new Vector2(x: 4, y: 0)));
        _node.AddChild(node: Stroke(from: new Vector2(x: 0, y: -3), to: new Vector2(x: 0, y: 4)));
    }

    /// <summary>Shows the cross at the pointer or gives the system pointer back.</summary>
    internal void Show(bool visible)
    {
        _gateway.RequireThread();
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

    private readonly MainThreadGateway _gateway;
    private readonly Control _surface;
    private readonly Node2D _node;
    private Input.MouseModeEnum? _previousMouseMode;

    private Line2D Stroke(Vector2 from, Vector2 to)
    {
        _gateway.RequireThread();
        return new Line2D { Points = [from, to], Width = 1, DefaultColor = new Color(r: 0.95f, g: 0.93f, b: 0.85f) };
    }
}
