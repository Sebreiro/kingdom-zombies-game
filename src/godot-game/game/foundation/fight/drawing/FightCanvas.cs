using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Fight.Drawing;

/// <summary>
/// Draws all marks of one layer in a single call, so their number costs hardly anything. Main thread only.
/// </summary>
internal sealed class FightCanvas
{
    internal FightCanvas(Node2D parent, string name, int layer, Texture2D dots, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _dots = dots;
        Node = new Node2D
        {
            Name = name,
            ZIndex = layer,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
        parent.AddChild(node: Node);
    }

    internal Node2D Node { get; }

    /// <summary>
    /// Makes the picture of a drop with a sharp edge and, beside it, that of a soft cloud. Both are white.
    /// </summary>
    internal static ImageTexture Dots(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var image = Image.CreateEmpty(width: 2 * Cell, height: Cell, useMipmaps: false,
                format: Image.Format.Rgba8);
        for (int y = 0; y < Cell; y++)
        {
            for (int x = 0; x < 2 * Cell; x++)
            {
                float across = ((x % Cell) + 0.5f - Middle) / Radius;
                float down = (y + 0.5f - Middle) / Radius;
                float away = MathF.Sqrt(x: (across * across) + (down * down));
                float soft = Math.Clamp(value: 1 - away, min: 0, max: 1);
                float alpha = x < Cell ? Math.Clamp(value: ((1 - away) * Radius / 2) + 0.5f, min: 0, max: 1)
                        : soft * soft * (3 - (2 * soft));
                image.SetPixel(x: x, y: y, color: new Color(r: 1, g: 1, b: 1, a: alpha));
            }
        }

        _ = image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image: image);
    }

    /// <summary>Draws the marks. An empty layer that was empty before costs nothing.</summary>
    internal void Draw(IReadOnlyList<FightMark> marks)
    {
        _gateway.RequireThread();
        if (marks.Count == 0 && _empty)
        {
            return;
        }

        _empty = marks.Count == 0;
        Rid item = Node.GetCanvasItem();
        RenderingServer.CanvasItemClear(item: item);
        if (_empty)
        {
            return;
        }

        Fit(count: marks.Count);
        for (int index = 0; index < marks.Count; index++)
        {
            Place(mark: marks[index: index], corner: index * 4);
        }

        Array.Clear(array: _points, index: marks.Count * 4, length: _points.Length - (marks.Count * 4));
        RenderingServer.CanvasItemAddTriangleArray(item: item, indices: _indices, points: _points,
                colors: _colours, uvs: _places, texture: _dots.GetRid());
    }

    /// <summary>The size of the picture of one dot, and of the dot in it. The rest is empty.</summary>
    private const int Cell = 64;
    private const float Middle = Cell / 2f;
    private const float Radius = 28;

    /// <summary>
    /// The room for marks grows and shrinks in steps of this many, because the engine takes only whole arrays. The
    /// marks that are not used have no size.
    /// </summary>
    private const int Step = 32;

    private readonly MainThreadGateway _gateway;
    private readonly Texture2D _dots;
    private Vector2[] _points = [];
    private Vector2[] _places = [];
    private Color[] _colours = [];
    private int[] _indices = [];
    private bool _empty = true;

    private void Place(FightMark mark, int corner)
    {
        const float Edge = Middle / Radius;
        var middle = new Vector2(x: (float)mark.X, y: (float)mark.Y);
        var way = new Vector2(x: (float)mark.Way.x, y: (float)mark.Way.y);
        Vector2 along = way * (float)mark.Along * Edge;
        Vector2 across = new Vector2(x: -way.Y, y: way.X) * (float)mark.Across * Edge;
        float left = mark.Soft ? 0.5f : 0;
        (_points[corner], _places[corner]) = (middle - along - across, new Vector2(x: left, y: 0));
        (_points[corner + 1], _places[corner + 1]) = (middle + along - across, new Vector2(x: left + 0.5f, y: 0));
        (_points[corner + 2], _places[corner + 2]) = (middle + along + across, new Vector2(x: left + 0.5f, y: 1));
        (_points[corner + 3], _places[corner + 3]) = (middle - along + across, new Vector2(x: left, y: 1));
        _colours.AsSpan(start: corner, length: 4).Fill(value: new Color(r: (float)mark.Colour.Red,
                g: (float)mark.Colour.Green, b: (float)mark.Colour.Blue, a: (float)mark.Alpha));
    }

    /// <summary>Makes room for the marks. The limits of the ledger bound it.</summary>
    private void Fit(int count)
    {
        int room = (count + Step - 1) / Step * Step;
        if (_points.Length == room * 4)
        {
            return;
        }

        _points = new Vector2[room * 4];
        _places = new Vector2[room * 4];
        _colours = new Color[room * 4];
        _indices = new int[room * 6];
        for (int index = 0; index < room; index++)
        {
            ReadOnlySpan<int> corners = [0, 1, 2, 0, 2, 3];
            for (int turn = 0; turn < corners.Length; turn++)
            {
                _indices[(index * 6) + turn] = (index * 4) + corners[index: turn];
            }
        }
    }
}
