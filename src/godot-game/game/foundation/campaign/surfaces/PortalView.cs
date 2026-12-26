using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws what changes at a portal: its loop, its debris, the flash of a hit and its destruction with the fading rocks.
/// The rocks of a living portal and the ruin belong to the camp layer, which asks the same <see cref="PortalStage"/>.
/// This view shows no text and no number.
/// </summary>
internal sealed class PortalView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        Reset();
        _glow.Dispose();
    }

    /// <summary>Loads the clips and the debris once.</summary>
    internal PortalView(SurfaceContext context)
    {
        context.Gateway.RequireThread();
        _context = context;
        _clips = PortalStage.Clips.ToImmutableDictionary(keySelector: name => name, elementSelector: Clip,
                keyComparer: StringComparer.Ordinal);
        _debris = Assemblies();
        _glow = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
    }

    /// <summary>Gets one row for each drawn portal.</summary>
    internal ImmutableArray<PortalReport> Report { get; private set; } = [];

    /// <summary>Draws the portals of the newest public world at its own time, as the camp layer does.</summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        if (Layer() is not { } layer)
        {
            return;
        }

        CampaignWorld world = frame.World;
        ImmutableArray<PortalReport>.Builder report = ImmutableArray.CreateBuilder<PortalReport>();
        foreach (PortalRow row in world.Portals)
        {
            decimal health = PortalStage.Amount(value: row.Health);
            if (PortalStage.Of(health: health, maximum: PortalStage.Amount(value: row.Maximum),
                    destroyedAt: row.DestroyedAt, elapsed: world.Elapsed) is not { } look)
            {
                continue;
            }

            if (!_portals.TryGetValue(key: row.Id, value: out PortalNodes? nodes))
            {
                nodes = Create(id: row.Id);
                layer.AddChild(node: nodes.Root);
                _portals.Add(key: row.Id, value: nodes);
            }

            nodes.Root.Position = new Vector2(x: (float)((row.X - world.Origin) * FoundationSpectator.PixelsPerUnit
                    / 1000), y: CampWorldScene.Ground);
            double flash = _flash.Strength(portalId: row.Id, health: health, living: row.DestroyedAt is null,
                    elapsed: world.Elapsed);
            Draw(nodes: nodes, look: look, brightness: PortalStage.Brightness(look: look, elapsed: world.Elapsed,
                    lastFlash: _flash.LastStart(portalId: row.Id)), flash: flash);
            report.Add(item: new PortalReport
            {
                Id = row.Id,
                Stage = look.Stage,
                Debris = look.Debris,
                Rocks = look.Rocks,
            });
        }

        Report = report.ToImmutable();
        Prune(layer: layer);
    }

    /// <summary>Removes every picture together with the layer, because the world goes too.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _portals.Clear();
        _flash.Clear();
        _layer?.GetParent()?.RemoveChild(node: _layer);
        _layer?.QueueFree();
        _layer = null;
        Report = [];
    }

    private const string AssembliesPath = "content/world/portal-assemblies.json";
    private const int MaximumBytes = 65_536;

    /// <summary>How opaque a bright copy is at the start of a flash.</summary>
    private const float GlowAlpha = 0.6f;

    /// <summary>The loop lies between the authored back and front and behind every character.</summary>
    private const int LoopZ = 2;

    /// <summary>The debris and the destruction lie over the loop and still behind the front.</summary>
    private const int DebrisZ = 3;

    private readonly SurfaceContext _context;
    private readonly ImmutableDictionary<string, PortalClip> _clips;
    private readonly ImmutableDictionary<string, ImmutableArray<AtlasTexture>> _debris;
    private readonly Dictionary<string, PortalNodes> _portals = new(comparer: StringComparer.Ordinal);
    private readonly PortalFlash _flash = new();
    private readonly CanvasItemMaterial _glow;
    private Node2D? _layer;

    /// <summary>
    /// Loads one clip. Every step has the same picture in all layers that have pictures, so the first layer is enough.
    /// <see cref="PortalStage.Foot"/> says how far the whole clip moves.
    /// </summary>
    private PortalClip Clip(string name)
    {
        _context.Gateway.RequireThread();
        JsonElement clip = _context.Art.Root(pack: CampaignArt.Effects).GetProperty(propertyName: "portalClips")
                .EnumerateArray().Single(predicate: row => row.GetProperty(propertyName: "name").ValueEquals(
                        text: name));
        JsonElement[] keys = [.. clip.GetProperty(propertyName: "layers")[index: 0].GetProperty(propertyName: "keys")
                .EnumerateArray()];
        string[] sprites = [.. keys.Select(selector: key => key.GetProperty(propertyName: "sprite").GetString() ?? "")];
        ImmutableArray<AtlasTexture> pictures = [.. sprites.Select(selector: Part)];
        ImmutableArray<Vector2> places = [.. sprites.Select(selector: sprite => _context.Art.Place(
                pack: CampaignArt.Effects, key: sprite) ?? throw new InvalidDataException(
                        message: "CAMPAIGN_PORTAL_CLIP " + sprite))];
        (double x, double y) = PortalStage.Foot(last: (places[^1].X, places[^1].Y),
                size: (pictures[^1].GetWidth(), pictures[^1].GetHeight()),
                loop: clip.GetProperty(propertyName: "loop").GetBoolean());
        var foot = new Vector2(x: (float)x, y: (float)y);
        return new PortalClip
        {
            Times = [.. keys.Select(selector: key => key.GetProperty(propertyName: "time").GetDouble())],
            Pictures = pictures,
            Places = [.. places.Select(selector: place => place + foot)],
        };
    }

    /// <summary>Reads the debris of every portal in its packed order. An error names the file.</summary>
    private ImmutableDictionary<string, ImmutableArray<AtlasTexture>> Assemblies()
    {
        _context.Gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + AssembliesPath,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > MaximumBytes)
        {
            throw new InvalidDataException(message: "CAMPAIGN_PORTALS_SIZE " + AssembliesPath);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw new InvalidDataException(message: "CAMPAIGN_PORTALS_READ " + AssembliesPath);
        }

        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes);
            return document.RootElement.GetProperty(propertyName: "portals").EnumerateArray().ToImmutableDictionary(
                    keySelector: portal => portal.GetProperty(propertyName: "id").GetString() ?? "",
                    elementSelector: Debris, keyComparer: StringComparer.Ordinal);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or ArgumentException or InvalidDataException)
        {
            throw new InvalidDataException(message: "CAMPAIGN_PORTALS " + AssembliesPath + " " + error.Message,
                    innerException: error);
        }
    }

    private ImmutableArray<AtlasTexture> Debris(JsonElement portal)
    {
        _context.Gateway.RequireThread();
        ImmutableArray<AtlasTexture> pieces = [.. portal.GetProperty(propertyName: "debris").EnumerateArray()
                .Select(selector: piece => Part(key: piece.GetString() ?? ""))];
        return pieces.Length == PortalStage.MostDebris ? pieces
                : throw new InvalidDataException(message: "debris");
    }

    private AtlasTexture Part(string key)
    {
        _context.Gateway.RequireThread();
        return _context.Art.Part(pack: CampaignArt.Effects, key: key);
    }

    /// <summary>Gets the node of all portals; the first frame with a world creates it.</summary>
    private Node2D? Layer()
    {
        _context.Gateway.RequireThread();
        if (_layer is null && _context.World() is { } world)
        {
            _layer = new Node2D { Name = "PortalEffects" };
            world.AddChild(node: _layer);
        }

        return _layer;
    }

    private PortalNodes Create(string id)
    {
        _context.Gateway.RequireThread();
        var root = new Node2D { Name = id.Replace(oldChar: '.', newChar: '_') };
        Sprite2D moving = Sprite(place: Vector2.Zero);
        moving.Name = "Moving";
        root.AddChild(node: moving);
        var debris = new Node2D { Name = "Debris", ZIndex = DebrisZ };
        ImmutableArray<AtlasTexture> pieces = _debris.GetValueOrDefault(key: id, defaultValue: []);
        for (int index = 0; index < pieces.Length; index++)
        {
            AtlasTexture texture = pieces[index: index];
            (double x, double y) = PortalStage.Stone(index: index, size: (texture.GetWidth(), texture.GetHeight()));
            Sprite2D piece = Sprite(place: new Vector2(x: (float)x, y: (float)y));
            piece.Texture = texture;
            debris.AddChild(node: piece);
        }

        root.AddChild(node: debris);
        Node2D rocks = Rocks(name: "Rocks", material: null);
        root.AddChild(node: rocks);
        Node2D glow = Rocks(name: "Glow", material: _glow);
        root.AddChild(node: glow);
        return new PortalNodes(root: root, moving: moving, debris: debris, rocks: rocks, glow: glow);
    }

    /// <summary>Makes a copy of the authored back and front of a portal.</summary>
    private Node2D Rocks(string name, Material? material)
    {
        _context.Gateway.RequireThread();
        var rocks = new Node2D { Name = name, Visible = false };
        foreach ((string part, int x, int y, int z) in PortalStage.Rocks)
        {
            Sprite2D copy = Sprite(place: new Vector2(x: x, y: y));
            copy.Texture = _context.Art.Part(pack: CampaignArt.World, key: part);
            copy.Material = material;
            copy.ZIndex = z;
            rocks.AddChild(node: copy);
        }

        return rocks;
    }

    /// <summary>Makes a picture whose upper left corner is at a place in authored pixels from the foot.</summary>
    private Sprite2D Sprite(Vector2 place)
    {
        _context.Gateway.RequireThread();
        return new Sprite2D
        {
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = place * FoundationSpectator.AuthoredArtScale,
            Scale = Vector2.One * FoundationSpectator.AuthoredArtScale,
        };
    }

    /// <summary>Changes the nodes of a portal only when its look changed.</summary>
    private void Draw(PortalNodes nodes, PortalLook look, double brightness, double flash)
    {
        _context.Gateway.RequireThread();
        PortalClip? clip = look.Clip is { } name ? _clips[key: name] : null;
        int picture = clip is null ? 0 : PortalStage.Picture(times: clip.Times, seconds: look.Seconds);
        (string, int, double, double, double) drawn = (look.Stage, picture, brightness, look.Rocks, flash);
        if (nodes.Drawn == drawn)
        {
            return;
        }

        nodes.Drawn = drawn;
        nodes.Moving.Visible = clip is not null;
        if (clip is not null)
        {
            float light = (float)brightness;
            nodes.Moving.Texture = clip.Pictures[index: picture];
            nodes.Moving.Position = clip.Places[index: picture] * FoundationSpectator.AuthoredArtScale;
            nodes.Moving.ZIndex = look.Stage is "Destroying" ? DebrisZ : LoopZ;
            nodes.Moving.Modulate = new Color(r: light, g: light, b: light);
        }

        nodes.Rocks.Visible = look.Rocks > 0;
        nodes.Rocks.Modulate = new Color(r: 1, g: 1, b: 1, a: (float)look.Rocks);
        nodes.Glow.Visible = flash > 0;
        nodes.Glow.Modulate = new Color(r: 1, g: 1, b: 1, a: (float)flash * GlowAlpha);
        foreach (Sprite2D piece in nodes.Debris.GetChildren().OfType<Sprite2D>())
        {
            piece.Visible = piece.GetIndex() < look.Debris;
        }
    }

    /// <summary>Removes the portals that have no public row any more.</summary>
    private void Prune(Node2D layer)
    {
        _context.Gateway.RequireThread();
        if (_portals.Count == Report.Length)
        {
            return;
        }

        var shown = Report.Select(selector: row => row.Id).ToHashSet(comparer: StringComparer.Ordinal);
        foreach (string id in _portals.Keys.Where(predicate: id => !shown.Contains(item: id)).ToArray())
        {
            Node2D root = _portals[key: id].Root;
            layer.RemoveChild(node: root);
            root.QueueFree();
            _ = _portals.Remove(key: id);
        }
    }
}
