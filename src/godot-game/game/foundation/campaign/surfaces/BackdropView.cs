using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the sky behind the world: its colour, the clouds, the sun or the moon, the hills and two forests. It also puts
/// the light of the day on the world. Everything follows <see cref="SkyCycle"/>, and nothing here is text (UA-8).
/// </summary>
internal sealed class BackdropView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        Reset();
        if (_sky is null)
        {
            _stage.Free();
        }
        else
        {
            _stage.QueueFree();
        }
    }

    /// <summary>Reads the authored light and pictures once and builds the layers of <see cref="SkyCycle.Order"/>.
    /// </summary>
    internal BackdropView(SurfaceContext context)
    {
        context.Gateway.RequireThread();
        _context = context;
        _layers = [.. SkyCycle.Order.Select(selector: Layer)];
        _clouds = Find(id: SkyCycle.Clouds);
        _sun = Find(id: SkyCycle.Sun);
        _sun.Draw += DrawSun;
        _moon = Find(id: SkyCycle.Moon);
        _moon.AddChild(node: new Sprite2D
        {
            Texture = context.Art.Part(pack: CampaignArt.World, key: SkyCycle.Moon),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Scale = Vector2.One * CloudScale,
        });
        _rows =
        [
            new Row(node: Find(id: SkyCycle.Hills.Id), layer: SkyCycle.Hills),
            new Row(node: Find(id: SkyCycle.Middle.Id), layer: SkyCycle.Middle),
            new Row(node: Find(id: SkyCycle.Near.Id), layer: SkyCycle.Near),
        ];
        try
        {
            using var document = JsonDocument.Parse(utf8Json: MapBytes());
            _keys = SkyCycle.Keys(map: document.RootElement);
            Fill(map: document.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or FormatException or IndexOutOfRangeException or InvalidDataException)
        {
            throw new InvalidDataException(message: "CAMPAIGN_SKY " + MapPath + " " + error.Message,
                    innerException: error);
        }
    }

    /// <summary>Gets the body in the sky and its place on the screen.</summary>
    internal SkyReport Report { get; private set; } = new();

    /// <summary>
    /// Shows the look of the newest public world at its own time. Before the first world the day look shows.
    /// </summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        CampaignWorld world = frame.World;
        SkyLook look = SkyCycle.At(night: world.Night, started: world.PhaseStartedAt, ends: world.PhaseEndsAt,
                elapsed: world.Elapsed, width: frame.ViewportWidth, keys: _keys);
        Enter().Color = Paint(colour: look.Sky);
        _stage.Visible = true;
        Node2D body = look.Body is SkyCycle.Moon ? _moon : _sun;
        body.Position = new Vector2(x: (float)look.X, y: (float)look.Y);
        foreach (Node2D layer in _layers)
        {
            layer.Visible = layer == body || (layer != _sun && layer != _moon);
        }

        foreach (Row row in _rows)
        {
            Move(row: row, camera: frame.Camera / 1000, width: frame.ViewportWidth);
        }

        Light(tint: Paint(colour: look.Tint));
        Report = new SkyReport { Body = look.Body, X = look.X, Y = look.Y };
    }

    /// <summary>Hides the backdrop and gives the menu its first colour and the world its full light back.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _stage.Visible = false;
        if (_sky is not null)
        {
            _sky.Color = _menuSky;
        }

        Light(tint: Colors.White);
        Report = new SkyReport();
    }

    private const string MapPath = "content/world/map.json";
    private const int MaximumBytes = 1_048_576;

    /// <summary>The screen pixels of one authored pixel of the clouds and the moon.</summary>
    private const float CloudScale = 2;

    /// <summary>How far a cloud rises on the screen for each authored pixel above the ground.</summary>
    private const float CloudRise = 1.5f;

    /// <summary>The authored X of the first and the last cloud that stand in the view.</summary>
    private const float FirstCloud = 60;
    private const float LastCloud = 1020;
    private const float SunRadius = 32;
    private const float SunRim = 2;

    /// <summary>The way in authored pixels from the birch to the oak of one group, in each forest.</summary>
    private const float MiddleOak = 150;
    private const float NearOak = 280;

    /// <summary>The empty authored rows below the foot of both trunks in their pictures.</summary>
    private const float BelowTrunk = 2;

    /// <summary>The near forest is a dark shape, so nobody takes it for the trees of the camp.</summary>
    private static readonly Color _nearColour = new(r: 0.30f, g: 0.36f, b: 0.34f);

    private readonly SurfaceContext _context;

    /// <summary>Holds all layers. The views are created before the scene has its sky, so it enters it later.</summary>
    private readonly Node2D _stage = new() { Name = "Backdrop" };
    private ColorRect? _sky;
    private Color _menuSky;
    private readonly ImmutableArray<SkyKey> _keys;
    private readonly Node2D _clouds;
    private readonly Node2D _sun;
    private readonly Node2D _moon;
    private readonly ImmutableArray<Row> _rows;

    /// <summary>All layers in the order in which they lie over each other.</summary>
    private readonly ImmutableArray<Node2D> _layers;

    /// <summary>Reads the map once. An error names the file.</summary>
    private byte[] MapBytes()
    {
        _context.Gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + MapPath, flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > MaximumBytes)
        {
            throw new InvalidDataException(message: "size");
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        return (ulong)bytes.Length == length && file.GetError() is Error.Ok or Error.FileEof ? bytes
                : throw new InvalidDataException(message: "read");
    }

    /// <summary>Gets the sky of the scene; the first frame of the first run puts the layers into it.</summary>
    private ColorRect Enter()
    {
        _context.Gateway.RequireThread();
        if (_sky is null)
        {
            _sky = _context.Root.GetNode<ColorRect>(path: "Sky");
            _menuSky = _sky.Color;
            _sky.AddChild(node: _stage);
        }

        return _sky;
    }

    /// <summary>Adds an empty layer over the ones before it.</summary>
    private Node2D Layer(string name)
    {
        _context.Gateway.RequireThread();
        var layer = new Node2D { Name = name };
        _stage.AddChild(node: layer);
        return layer;
    }

    /// <summary>Gets a layer by its name in <see cref="SkyCycle.Order"/>.</summary>
    private Node2D Find(string id)
    {
        _context.Gateway.RequireThread();
        return _layers[index: SkyCycle.Order.IndexOf(item: id)];
    }

    /// <summary>
    /// Places the clouds and collects the pieces of the repeated rows. The two authored trees of the middle forest,
    /// the birch and the oak, stand in both forests.
    /// </summary>
    private void Fill(JsonElement map)
    {
        _context.Gateway.RequireThread();
        JsonElement[] nodes = [.. map.GetProperty(propertyName: "native").GetProperty(propertyName: "nodes")
                .EnumerateArray()];
        foreach (Piece cloud in nodes.Where(predicate: node => node.GetProperty(propertyName: "part").ValueEquals(
                text: "cloud")).Select(selector: Authored).Where(predicate: cloud => cloud.X is >= FirstCloud
                        and <= LastCloud))
        {
            Sprite2D sprite = Sprite(piece: cloud, scale: CloudScale);
            sprite.Position = new Vector2(x: cloud.X, y: WorldCamera.GroundScreenPixels + (cloud.Y * CloudRise));
            _clouds.AddChild(node: sprite);
        }

        Piece[] birch = Tree(nodes: nodes, number: "0");
        Piece[] oak = Tree(nodes: nodes, number: "1");
        Piece hill = Named(nodes: nodes, id: "hill_0");
        _rows[index: 0].Pieces = [hill with { X = 0, Y = -Height(piece: hill) }];
        _rows[index: 1].Pieces = [.. birch, .. oak.Select(selector: piece => piece with { X = piece.X + MiddleOak })];
        _rows[index: 2].Pieces = [.. birch.Concat(second: oak.Select(selector: piece => piece with
        {
            X = piece.X + NearOak,
        })).Select(selector: piece => piece with { Colour = _nearColour })];
    }

    /// <summary>Gets the trunk and the leaves of an authored tree with the foot of the trunk at (0, 0).</summary>
    private Piece[] Tree(JsonElement[] nodes, string number)
    {
        _context.Gateway.RequireThread();
        Piece trunk = Named(nodes: nodes, id: "middle_trunk_" + number);
        Piece leaves = Named(nodes: nodes, id: "middle_leaves_" + number);
        float foot = trunk.Y + Height(piece: trunk) - BelowTrunk;
        return [trunk with { X = 0, Y = trunk.Y - foot },
            leaves with { X = leaves.X - trunk.X, Y = leaves.Y - foot }];
    }

    private Piece Named(JsonElement[] nodes, string id)
    {
        _context.Gateway.RequireThread();
        return Authored(node: nodes.First(predicate: node => node.GetProperty(propertyName: "id").ValueEquals(
                text: id)));
    }

    private Piece Authored(JsonElement node)
    {
        _context.Gateway.RequireThread();
        JsonElement place = node.GetProperty(propertyName: "position");
        JsonElement colour = node.GetProperty(propertyName: "color");
        return new Piece
        {
            Picture = _context.Art.Part(pack: CampaignArt.World, key: node.GetProperty(propertyName: "part")
                    .GetString() ?? ""),
            X = place[index: 0].GetSingle(),
            Y = place[index: 1].GetSingle(),
            Colour = new Color(r: colour[index: 0].GetSingle(), g: colour[index: 1].GetSingle(),
                    b: colour[index: 2].GetSingle()),
        };
    }

    private float Height(Piece piece)
    {
        _context.Gateway.RequireThread();
        return piece.Picture.GetHeight();
    }

    /// <summary>Makes a picture whose upper left corner is at the place of the piece.</summary>
    private Sprite2D Sprite(Piece piece, float scale)
    {
        _context.Gateway.RequireThread();
        return new Sprite2D
        {
            Texture = piece.Picture,
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = new Vector2(x: piece.X, y: piece.Y) * scale,
            Scale = Vector2.One * scale,
            SelfModulate = piece.Colour,
        };
    }

    /// <summary>
    /// Moves the copies of a row to the camera. A wider window than before adds copies; none is ever removed.
    /// </summary>
    private void Move(Row row, double camera, double width)
    {
        _context.Gateway.RequireThread();
        ImmutableArray<double> places = SkyCycle.Repeat(camera: camera, factor: row.Layer.Factor,
                period: row.Layer.Period, width: width);
        while (row.Node.GetChildCount() < places.Length)
        {
            var copy = new Node2D();
            foreach (Piece piece in row.Pieces)
            {
                copy.AddChild(node: Sprite(piece: piece, scale: (float)row.Layer.Scale));
            }

            row.Node.AddChild(node: copy);
            row.Copies.Add(item: copy);
        }

        for (int index = 0; index < row.Copies.Count; index++)
        {
            row.Copies[index: index].Visible = index < places.Length;
            if (index < places.Length)
            {
                row.Copies[index: index].Position = new Vector2(x: (float)places[index: index],
                        y: WorldCamera.GroundScreenPixels);
            }
        }
    }

    /// <summary>Puts the light on the backdrop and on the parts of the world that take it.</summary>
    private void Light(Color tint)
    {
        _context.Gateway.RequireThread();
        foreach (Node2D layer in _layers)
        {
            layer.Modulate = tint;
        }

        if (_context.World() is not { } world)
        {
            return;
        }

        for (int index = 0; index < world.GetChildCount(); index++)
        {
            if (world.GetChild(idx: index) is CanvasItem part && SkyCycle.Tinted(node: part.Name))
            {
                part.Modulate = tint;
            }
        }
    }

    private void DrawSun()
    {
        _context.Gateway.RequireThread();
        _sun.DrawCircle(position: Vector2.Zero, radius: SunRadius, color: Color.FromHtml(rgba: "FFF3C4"));
        _sun.DrawCircle(position: Vector2.Zero, radius: SunRadius - (SunRim / 2), color: Color.FromHtml(
                rgba: "4A3218"), filled: false, width: SunRim);
    }

    private static Color Paint((double r, double g, double b) colour)
    {
        return new Color(r: (float)colour.r, g: (float)colour.g, b: (float)colour.b);
    }

    /// <summary>One authored picture with its place in authored pixels from the foot of its group.</summary>
    private sealed record Piece
    {
        internal required AtlasTexture Picture { get; init; }
        internal required float X { get; init; }
        internal required float Y { get; init; }
        internal required Color Colour { get; init; }
    }

    /// <summary>One repeated row with its copies on the screen.</summary>
    private sealed class Row
    {
        internal Row(Node2D node, SkyLayer layer)
        {
            Node = node;
            Layer = layer;
        }

        internal Node2D Node { get; }
        internal SkyLayer Layer { get; }
        internal ImmutableArray<Piece> Pieces { get; set; } = [];
        internal List<Node2D> Copies { get; } = [];
    }
}
