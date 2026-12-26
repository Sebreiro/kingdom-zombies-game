using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.World;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws spit, splashes, bursts and stains in the world. <see cref="EffectLedger"/> says what shows; this view only
/// keeps one node for each picture. It sends nothing and takes no input.
/// </summary>
internal sealed class SplashView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        Reset();
        _spitColor.Dispose();
    }

    /// <summary>Loads every picture once, with the length and the size of a stain from the zombie table.</summary>
    internal SplashView(SurfaceContext context)
    {
        context.Gateway.RequireThread();
        _context = context;
        _stain = Table();
        JsonElement pack = context.Art.Root(pack: CampaignArt.Effects);
        JsonElement spit = Row(pack: pack, id: "spit.projectile");
        JsonElement stain = Row(pack: pack, id: "bloater.stain");
        _spitPart = Part(key: spit.GetProperty(propertyName: "part"));
        _stainPart = Part(key: stain.GetProperty(propertyName: "part"));
        _splashParts = [.. pack.GetProperty(propertyName: "splashFrames").EnumerateArray().Select(selector: Part)];
        _splashColor = Tint(row: Row(pack: pack, id: "spit.splash"));
        _burstColor = Tint(row: Row(pack: pack, id: "bloater.burst"));
        _stainColor = Tint(row: stain);
        using var tint = new Shader { Code = TintCode };
        _spitColor = new ShaderMaterial { Shader = tint };
        _spitColor.SetShaderParameter(param: "tint", value: Tint(row: spit));
    }

    /// <summary>Gets how many effects are drawn.</summary>
    internal EffectReport Report { get; private set; } = new();

    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        if (frame.Equipment is not { } drawn || Layer() is not { } layer)
        {
            return;
        }

        ImmutableArray<EffectPicture> pictures = EffectLedger.Show(sources: EffectLedger.Read(frame: frame),
                elapsed: frame.Elapsed, cameraX: frame.Camera, stain: _stain);
        foreach (EffectPicture picture in pictures)
        {
            if (!_nodes.TryGetValue(key: (picture.Kind, picture.Id), value: out Node2D? node))
            {
                node = Create(kind: picture.Kind);
                node.Name = picture.Kind + "_" + picture.Id;
                layer.AddChild(node: node);
                _nodes.Add(key: (picture.Kind, picture.Id), value: node);
            }

            node.Position = FoundationAppearanceCrowd.Point(frame: drawn, position: (picture.X, picture.Y),
                    gateway: _context.Gateway);
            Draw(node: node, picture: picture);
        }

        Prune(layer: layer, pictures: pictures);
        Report = new EffectReport
        {
            Spits = pictures.Count(predicate: picture => picture.Kind is EffectKind.Spit),
            Splashes = pictures.Count(predicate: picture => picture.Kind is EffectKind.Splash),
            Bursts = pictures.Count(predicate: picture => picture.Kind is EffectKind.Burst),
            Stains = pictures.Count(predicate: picture => picture.Kind is EffectKind.Stain),
        };
    }

    /// <summary>Removes every picture together with the layer, because the world goes too.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _nodes.Clear();
        _layer?.GetParent()?.RemoveChild(node: _layer);
        _layer?.QueueFree();
        _layer = null;
        Report = new EffectReport();
    }

    private const string TablePath = "content/config/zombies.json";
    private const int MaximumTableBytes = 65_536;

    /// <summary>In front of all characters and trees, and just behind the arrows in flight.</summary>
    private const int AirZ = 45;

    /// <summary>The drop of the packed picture falls: its head points down, a quarter turn from the right.</summary>
    private const float DropAngle = MathF.PI / 2;

    /// <summary>How far the head of the drop lies below the middle of its picture, in pixels.</summary>
    private const float DropHead = 5;

    /// <summary>
    /// Gives the picture its packed colour. The picture of the spit is purple, so multiplying it by the green colour
    /// would show a nearly black drop.
    /// </summary>
    private const string TintCode = """
            shader_type canvas_item;
            uniform vec4 tint : source_color = vec4(1.0);
            void fragment() { COLOR = vec4(tint.rgb, texture(TEXTURE, UV).a * tint.a); }
            """;

    private readonly SurfaceContext _context;
    private readonly (double lifetime, double radius) _stain;
    private readonly AtlasTexture _spitPart;
    private readonly AtlasTexture _stainPart;
    private readonly ImmutableArray<AtlasTexture> _splashParts;
    private readonly ShaderMaterial _spitColor;
    private readonly Color _splashColor;
    private readonly Color _burstColor;
    private readonly Color _stainColor;
    private readonly Dictionary<(EffectKind kind, string id), Node2D> _nodes = [];
    private Node2D? _layer;

    private static JsonElement Row(JsonElement pack, string id)
    {
        return pack.GetProperty(propertyName: "effects").EnumerateArray().Single(predicate: row =>
                row.GetProperty(propertyName: "id").ValueEquals(text: id));
    }

    /// <summary>Gets the packed colour of an effect. Its opacity belongs to <see cref="EffectLedger"/>.</summary>
    private static Color Tint(JsonElement row)
    {
        JsonElement color = row.GetProperty(propertyName: "color");
        return new Color(r: color[index: 0].GetSingle(), g: color[index: 1].GetSingle(),
                b: color[index: 2].GetSingle());
    }

    private AtlasTexture Part(JsonElement key)
    {
        _context.Gateway.RequireThread();
        return _context.Art.Part(pack: CampaignArt.Effects, key: key.GetString() ?? "");
    }

    /// <summary>Reads the lifetime and the radius of a stain. An error names the file.</summary>
    private (double lifetime, double radius) Table()
    {
        _context.Gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + TablePath, flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > MaximumTableBytes)
        {
            throw new InvalidDataException(message: "CAMPAIGN_ZOMBIES_SIZE " + TablePath);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw new InvalidDataException(message: "CAMPAIGN_ZOMBIES_READ " + TablePath);
        }

        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes);
            return EffectLedger.Stain(zombies: document.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or FormatException or InvalidDataException)
        {
            throw new InvalidDataException(message: "CAMPAIGN_ZOMBIES " + TablePath + " " + error.Message,
                    innerException: error);
        }
    }

    /// <summary>Gets the node of all pictures; the first drawn state of a world creates it.</summary>
    private Node2D? Layer()
    {
        _context.Gateway.RequireThread();
        if (_layer is null && _context.World() is { } world)
        {
            _layer = new Node2D { Name = "CampaignEffects", ZIndex = 0 };
            world.AddChild(node: _layer);
        }

        return _layer;
    }

    private Node2D Create(EffectKind kind)
    {
        _context.Gateway.RequireThread();
        if (kind is EffectKind.Burst)
        {
            var burst = new Node2D { ZIndex = AirZ };
            for (int index = 0; index < EffectLedger.BurstPieces; index++)
            {
                burst.AddChild(node: Sprite(part: _splashParts[index: 0]));
            }

            return burst;
        }

        Sprite2D sprite = Sprite(part: kind switch
        {
            EffectKind.Spit => _spitPart,
            EffectKind.Stain => _stainPart,
            _ => _splashParts[index: 0],
        });
        sprite.ZIndex = kind is EffectKind.Stain ? EffectLedger.StainLayer : AirZ;
        if (kind is EffectKind.Spit)
        {
            sprite.Hframes = EffectLedger.SeriesPictures;
            sprite.Offset = new Vector2(x: 0, y: -DropHead);
            sprite.Material = _spitColor;
        }

        return sprite;
    }

    private Sprite2D Sprite(AtlasTexture part)
    {
        _context.Gateway.RequireThread();
        return new Sprite2D { Texture = part, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
    }

    private void Draw(Node2D node, EffectPicture picture)
    {
        _context.Gateway.RequireThread();
        float alpha = (float)picture.Alpha;
        if (picture.Kind is EffectKind.Burst)
        {
            node.Modulate = new Color(c: _burstColor, a: alpha);
            foreach (Sprite2D piece in node.GetChildren().OfType<Sprite2D>())
            {
                piece.Texture = _splashParts[index: picture.Frame];
                (double x, double y) = EffectLedger.Piece(index: piece.GetIndex(), progress: picture.Progress,
                        radius: picture.Radius);
                piece.Position = new Vector2(x: (float)x, y: (float)-y);
            }
        }
        else if (node is Sprite2D sprite)
        {
            switch (picture.Kind)
            {
                case EffectKind.Spit:
                    sprite.Frame = picture.Frame;
                    sprite.Rotation = (float)picture.Rotation - DropAngle;
                    break;
                case EffectKind.Stain:
                    sprite.Modulate = new Color(c: _stainColor, a: alpha);
                    sprite.Position += Vector2.Up * (float)EffectLedger.StainRise;
                    sprite.Scale = new Vector2(x: (float)picture.Radius * 2, y: (float)EffectLedger.StainHeight)
                            / _stainPart.GetSize();
                    break;
                default:
                    sprite.Modulate = new Color(c: _splashColor, a: alpha);
                    sprite.Texture = _splashParts[index: picture.Frame];
                    break;
            }
        }
    }

    private void Prune(Node2D layer, ImmutableArray<EffectPicture> pictures)
    {
        _context.Gateway.RequireThread();
        if (_nodes.Count == pictures.Length)
        {
            return;
        }

        var shown = pictures.Select(selector: picture => (picture.Kind, picture.Id)).ToHashSet();
        foreach ((EffectKind kind, string id) key in _nodes.Keys.Where(predicate: key => !shown.Contains(item: key))
                .ToArray())
        {
            Node2D node = _nodes[key: key];
            layer.RemoveChild(node: node);
            node.QueueFree();
            _ = _nodes.Remove(key: key);
        }
    }
}
