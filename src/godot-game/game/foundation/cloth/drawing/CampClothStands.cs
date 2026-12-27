using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Cloth.Drawing;

/// <summary>
/// Draws what holds the cloths: the flag poles on the roof, and the two posts of the washing line with the line between
/// them, which moves a little in the wind. Main thread only.
/// </summary>
internal sealed class CampClothStands : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _poles.QueueFree();
        _line.QueueFree();
    }

    internal CampClothStands(Node2D roof, Node2D yard, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _poles = new Node2D { Name = "Poles" };
        _line = new Node2D { Name = "Line" };
        roof.AddChild(node: _poles);
        yard.AddChild(node: _line);
    }

    internal void Draw(ImmutableArray<System.Numerics.Vector2> poles, Vector2 ground, double seconds)
    {
        _gateway.RequireThread();
        _poles.Position = ground;
        _line.Position = ground;
        Rid item = _poles.GetCanvasItem();
        RenderingServer.CanvasItemClear(item: item);
        foreach (System.Numerics.Vector2 pole in poles)
        {
            float height = CampClothPlan.PoleHeight * Pixels;
            Vector2 foot = new Vector2(x: pole.X, y: pole.Y) * Pixels;
            Box(item: item, x: foot.X - 2, y: foot.Y - height, width: 2, height: height + 3, colour: _dark);
            Box(item: item, x: foot.X - 1, y: foot.Y - height, width: 1, height: height + 3, colour: _light);
            Box(item: item, x: foot.X - 3, y: foot.Y - height - 3, width: 4, height: 3, colour: _knob);
        }

        Yard(seconds: seconds);
    }

    private const float Pixels = FoundationSpectator.PixelsPerUnit;

    /// <summary>The number of straight pieces of the washing line.</summary>
    private const int LinePieces = 16;

    private static readonly Color _dark = Color.Color8(r8: 0x46, g8: 0x2c, b8: 0x23);
    private static readonly Color _light = Color.Color8(r8: 0x9a, g8: 0x5a, b8: 0x34);
    private static readonly Color _knob = Color.Color8(r8: 0xd9, g8: 0xb1, b8: 0x3b);
    private static readonly Color _rope = Color.Color8(r8: 0xc2, g8: 0x8e, b8: 0x4a);

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _poles;
    private readonly Node2D _line;

    private void Yard(double seconds)
    {
        _gateway.RequireThread();
        Rid item = _line.GetCanvasItem();
        RenderingServer.CanvasItemClear(item: item);
        foreach (float x in new[] { CampClothPlan.LineLeft, CampClothPlan.LineRight })
        {
            float left = MathF.Round(x: x * Pixels);
            float height = MathF.Round(x: (CampClothPlan.LineHeight + 0.2f) * Pixels);
            Box(item: item, x: left - 2, y: -height, width: 3, height: height, colour: _dark);
            Box(item: item, x: left - 1, y: -height + 1, width: 1, height: height - 1, colour: _light);
            Box(item: item, x: left - 4, y: -height + 2, width: 7, height: 2, colour: _dark);
        }

        Vector2[] points = [.. Enumerable.Range(start: 0, count: LinePieces + 1).Select(selector: index =>
        {
            System.Numerics.Vector2 at = CampClothPlan.OnLine(x: CampClothPlan.LineLeft + ((CampClothPlan.LineRight
                    - CampClothPlan.LineLeft) * index / LinePieces), seconds: seconds);
            return new Vector2(x: at.X, y: at.Y) * Pixels;
        })];
        RenderingServer.CanvasItemAddPolyline(item: item, points: points, colors: [_rope], width: 1);
    }

    private void Box(Rid item, float x, float y, float width, float height, Color colour)
    {
        _gateway.RequireThread();
        RenderingServer.CanvasItemAddRect(item: item, rect: new Rect2(x: x, y: y, width: width, height: height),
                color: colour);
    }
}
