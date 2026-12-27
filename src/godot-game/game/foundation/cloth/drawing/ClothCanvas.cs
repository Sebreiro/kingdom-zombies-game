using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Cloth.Drawing;

/// <summary>
/// Draws a cloth as cells of one colour each, so it looks like the pixel pictures of the buildings while it moves. All
/// cells go to the engine in one call. Main thread only.
/// </summary>
internal sealed class ClothCanvas
{
    internal ClothCanvas(Node2D parent, string name, ImmutableArray<uint> colours, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _colours = [.. colours.Select(selector: colour => Color.Color8(r8: (byte)(colour >> 16),
                g8: (byte)(colour >> 8), b8: (byte)colour))];
        Node = new Node2D { Name = name };
        parent.AddChild(node: Node);
    }

    internal Node2D Node { get; }

    /// <summary>Draws the cloth as it is now, at the pixels per unit of the world.</summary>
    internal void Draw(ClothSheet sheet)
    {
        _gateway.RequireThread();
        Fit(sheet: sheet);
        ReadOnlySpan<System.Numerics.Vector2> at = sheet.Points;
        int corner = 0;
        for (int cell = 0; cell < _colours.Length; cell++)
        {
            if (!sheet.Shows(cell: cell))
            {
                continue;
            }

            (int first, int second, int third, int fourth) = sheet.Shape.Corners(cell: cell);
            float light = ClothShade.Of(sheet: sheet, cell: cell);
            Color colour = _colours[cell];
            var shade = new Color(r: colour.R * light, g: colour.G * light, b: colour.B * light,
                    a: sheet.Presence(point: first));
            foreach (int point in (ReadOnlySpan<int>)[first, second, third, fourth])
            {
                _points[corner] = new Vector2(x: at[point].X, y: at[point].Y) * Pixels;
                _shades[corner] = shade;
                corner++;
            }
        }

        Rid item = Node.GetCanvasItem();
        RenderingServer.CanvasItemClear(item: item);
        if (corner > 0)
        {
            RenderingServer.CanvasItemAddTriangleArray(item: item, indices: _indices, points: _points,
                    colors: _shades);
        }
    }

    private const float Pixels = FoundationSpectator.PixelsPerUnit;

    /// <summary>The corners of the two triangles of a cell.</summary>
    private static readonly int[] _corners = [0, 1, 2, 0, 2, 3];

    private readonly MainThreadGateway _gateway;
    private readonly Color[] _colours;
    private Vector2[] _points = [];
    private Color[] _shades = [];
    private int[] _indices = [];
    private int _version = -1;

    /// <summary>
    /// Makes room for the cells that are there, with the two triangles of each, after one came or went.
    /// </summary>
    private void Fit(ClothSheet sheet)
    {
        if (_version == sheet.Version)
        {
            return;
        }

        _version = sheet.Version;
        int cells = Enumerable.Range(start: 0, count: _colours.Length).Count(predicate: cell => sheet.Shows(
                cell: cell));
        _points = new Vector2[cells * 4];
        _shades = new Color[cells * 4];
        _indices = [.. Enumerable.Range(start: 0, count: cells).SelectMany(selector: cell =>
                _corners.Select(selector: corner => (cell * 4) + corner))];
    }
}
