using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using Godot;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the sky behind the world: its colour and the sun or the moon. Everything follows <see cref="SkyCycle"/>, and
/// nothing here is text (UA-8).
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

    /// <summary>Reads the authored light once and builds the two bodies.</summary>
    internal BackdropView(SurfaceContext context)
    {
        context.Gateway.RequireThread();
        _context = context;
        _sun = Layer(name: "Sun");
        _sun.Draw += DrawSun;
        _moon = Layer(name: "Moon");
        _moon.AddChild(node: new Sprite2D
        {
            Texture = context.Art.Part(pack: CampaignArt.World, key: SkyCycle.Moon),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Scale = Vector2.One * MoonScale,
        });
        _layers = [_sun, _moon];
        try
        {
            using var document = JsonDocument.Parse(utf8Json: MapBytes());
            _keys = SkyCycle.Keys(map: document.RootElement);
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
            layer.Visible = layer == body;
        }

        Report = new SkyReport { Body = look.Body, X = look.X, Y = look.Y };
    }

    /// <summary>Hides the bodies and gives the menu its first colour back.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _stage.Visible = false;
        if (_sky is not null)
        {
            _sky.Color = _menuSky;
        }

        Report = new SkyReport();
    }

    private const string MapPath = "content/world/map.json";
    private const int MaximumBytes = 1_048_576;

    /// <summary>The screen pixels of one authored pixel of the moon.</summary>
    private const float MoonScale = 2;

    private const float SunRadius = 32;
    private const float SunRim = 2;

    private readonly SurfaceContext _context;

    /// <summary>Holds all layers. The views are created before the scene has its sky, so it enters it later.</summary>
    private readonly Node2D _stage = new() { Name = "Backdrop" };
    private ColorRect? _sky;
    private Color _menuSky;
    private readonly ImmutableArray<SkyKey> _keys;
    private readonly Node2D _sun;
    private readonly Node2D _moon;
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
}
