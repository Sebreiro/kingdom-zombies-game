using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.World;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws the spit in the world. <see cref="EffectLedger"/> says what shows; this view only keeps one node for each
/// picture. It sends nothing and takes no input.
/// </summary>
internal sealed class SplashView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        Reset();
        _spitColor.Dispose();
    }

    internal SplashView(SurfaceContext context)
    {
        context.Gateway.RequireThread();
        _context = context;
        JsonElement spit = Row(id: "spit.projectile");
        _spit = Part(row: spit);
        using var tint = new Shader { Code = TintCode };
        _spitColor = new ShaderMaterial { Shader = tint };
        _spitColor.SetShaderParameter(param: "tint", value: Tint(row: spit));
    }

    /// <summary>Gets how many effects are drawn.</summary>
    internal EffectReport Report { get; private set; } = new();

    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        ImmutableArray<EffectPicture> pictures = EffectLedger.Show(sources: EffectLedger.Read(frame: frame),
                elapsed: frame.Elapsed);
        if (frame.Equipment is not { } drawn || Layer() is not { } layer)
        {
            return;
        }

        foreach (EffectPicture picture in pictures)
        {
            if (!_nodes.TryGetValue(key: (picture.Kind, picture.Id), value: out Sprite2D? node))
            {
                node = Create(picture: picture);
                layer.AddChild(node: node);
                _nodes.Add(key: (picture.Kind, picture.Id), value: node);
            }

            node.Position = FoundationAppearanceCrowd.Point(frame: drawn, position: (picture.X, picture.Y),
                    gateway: _context.Gateway);
            node.Rotation = (float)picture.Rotation - DropAngle;
            node.Frame = picture.Frame;
        }

        Prune(layer: layer, pictures: pictures);
        Report = new EffectReport { Spits = pictures.Length };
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
    private readonly AtlasTexture _spit;
    private readonly ShaderMaterial _spitColor;
    private readonly Dictionary<(EffectKind kind, string id), Sprite2D> _nodes = [];
    private Node2D? _layer;

    private JsonElement Row(string id)
    {
        return _context.Art.Root(pack: CampaignArt.Effects).GetProperty(propertyName: "effects").EnumerateArray()
                .Single(predicate: row => row.GetProperty(propertyName: "id").ValueEquals(text: id));
    }

    private AtlasTexture Part(JsonElement row)
    {
        _context.Gateway.RequireThread();
        return _context.Art.Part(pack: CampaignArt.Effects,
                key: row.GetProperty(propertyName: "part").GetString() ?? "");
    }

    private static Color Tint(JsonElement row)
    {
        JsonElement color = row.GetProperty(propertyName: "color");
        return new Color(r: color[index: 0].GetSingle(), g: color[index: 1].GetSingle(),
                b: color[index: 2].GetSingle());
    }

    /// <summary>Gets the node of all pictures; the first call in a world creates it.</summary>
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

    private Sprite2D Create(EffectPicture picture)
    {
        _context.Gateway.RequireThread();
        return new Sprite2D
        {
            Name = picture.Kind + "_" + picture.Id,
            Texture = _spit,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Hframes = EffectLedger.SeriesPictures,
            Offset = new Vector2(x: 0, y: -DropHead),
            Material = _spitColor,
            ZIndex = AirZ,
        };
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
            Sprite2D node = _nodes[key: key];
            layer.RemoveChild(node: node);
            node.QueueFree();
            _ = _nodes.Remove(key: key);
        }
    }
}
