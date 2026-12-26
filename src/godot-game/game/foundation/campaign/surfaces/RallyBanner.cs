using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws the banners of the rally points in the world, the node <c>RallyBanners</c>. Every banner looks the same on
/// both sides and in every state, and every player and spectator sees it.
/// </summary>
internal sealed class RallyBanner : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        Reset();
    }

    internal RallyBanner(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Puts one banner at each published rally. The first world creates the layer.</summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        if (Layer() is not { } layer)
        {
            return;
        }

        ImmutableArray<RallyFlag> flags = RallyFlag.Read(world: frame.World);
        foreach (RallyFlag flag in flags)
        {
            if (!_banners.TryGetValue(key: flag.Id, value: out (Node2D root, Sprite2D cloth) banner))
            {
                banner = Create(id: flag.Id);
                layer.AddChild(node: banner.root);
                _banners.Add(key: flag.Id, value: banner);
            }

            banner.root.Position = new Vector2(x: (float)flag.X, y: CampWorldScene.Ground);
            banner.cloth.Texture = _context.Art.Part(pack: CampaignArt.World, key: "banner-" + flag.Picture);
        }

        foreach (string gone in _banners.Keys.Except(second: flags.Select(selector: flag => flag.Id),
                comparer: StringComparer.Ordinal).ToArray())
        {
            layer.RemoveChild(node: _banners[key: gone].root);
            _banners[key: gone].root.QueueFree();
            _ = _banners.Remove(key: gone);
        }
    }

    /// <summary>Removes the banners together with their layer, because the world goes too.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _banners.Clear();
        _layer?.GetParent()?.RemoveChild(node: _layer);
        _layer?.QueueFree();
        _layer = null;
    }

    /// <summary>The upper left corners from the foot of the pole, in authored pixels.</summary>
    private static readonly Vector2 _pole = new(x: -19, y: -68);
    private static readonly Vector2 _cloth = new(x: -19, y: -66);

    private readonly SurfaceContext _context;
    private readonly Dictionary<string, (Node2D root, Sprite2D cloth)> _banners = new(comparer: StringComparer.Ordinal);
    private Node2D? _layer;

    /// <summary>
    /// Gets the layer. It comes once the camp has its nodes, and stands after the buildings and before the archers: of
    /// two things on one layer the later node is in front. So a workshop never hides the cloth, and the cloth never
    /// covers the archer of the tower beside the rally.
    /// </summary>
    private Node2D? Layer()
    {
        _context.Gateway.RequireThread();
        if (_layer is null && _context.World() is { } world
                && world.GetNodeOrNull<Node2D>(path: FoundationCampWorld.ArchersNode) is { } archers)
        {
            _layer = new Node2D { Name = "RallyBanners", ZIndex = RallyFlag.Layer };
            world.AddChild(node: _layer);
            world.MoveChild(childNode: _layer, toIndex: archers.GetIndex());
        }

        return _layer;
    }

    private (Node2D root, Sprite2D cloth) Create(string id)
    {
        _context.Gateway.RequireThread();
        var root = new Node2D
        {
            Name = id.Replace(oldChar: '.', newChar: '_'),
            Scale = Vector2.One * FoundationSpectator.AuthoredArtScale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        root.AddChild(node: new Sprite2D
        {
            Name = "Pole",
            Centered = false,
            Offset = _pole,
            Texture = _context.Art.Part(pack: CampaignArt.World, key: "banner-pole"),
        });
        var cloth = new Sprite2D { Name = "Flag", Centered = false, Offset = _cloth };
        root.AddChild(node: cloth);
        return (root, cloth);
    }
}
