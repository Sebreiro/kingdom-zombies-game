using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Draws the arrows that stick in the world, behind the actors. The point where the shaft disappears lies on the
/// impact and is the pivot of the tilt and the quiver.
/// </summary>
internal sealed class FoundationStuckArrows : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _nodes.Clear();
        _layer.GetParent()?.RemoveChild(node: _layer);
        _layer.QueueFree();
    }

    internal FoundationStuckArrows(Node2D world, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _layer = new Node2D { Name = "StuckArrows", ZIndex = CampWorldLayer.StuckArrows };
        world.AddChild(node: _layer);
    }

    /// <summary>Follows the published impacts; the world tells which structures still stand.</summary>
    internal void Project(EquipmentProjectionFrame frame, JsonElement? world)
    {
        _gateway.RequireThread();
        long now = checked((long)Time.GetTicksMsec());
        _arrows.Follow(frame: frame, now: now);
        if (world is { } current)
        {
            _arrows.Release(world: current);
        }

        foreach (StuckArrow arrow in _arrows.Current)
        {
            if (!_nodes.TryGetValue(key: arrow.Impact.Id, value: out Sprite2D? node))
            {
                node = Create();
                _nodes.Add(key: arrow.Impact.Id, value: node);
            }

            node.Position = new Vector2(x: (float)((arrow.Impact.At.x - frame.Origin) * 16 / 1000),
                    y: WorldCamera.GroundWorldPixels - (float)((arrow.Impact.At.y - frame.Ground) * 16 / 1000));
            node.Rotation = (float)arrow.Rotation(now: now);
            node.Modulate = new Color(r: 1, g: 1, b: 1, a: (float)arrow.Opacity(now: now));
        }

        if (_nodes.Count > _arrows.Current.Count)
        {
            Prune();
        }
    }

    private const string TexturePath = "res://assets/characters/rig/arrow-stuck.svg";
    private static readonly Vector2 _entry = new(x: 104, y: 11);
    private readonly MainThreadGateway _gateway;
    private readonly Node2D _layer;
    private readonly StuckArrows _arrows = new();
    private readonly Dictionary<long, Sprite2D> _nodes = [];
    private Texture2D? _texture;

    private Sprite2D Create()
    {
        _gateway.RequireThread();
        _texture ??= HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: TexturePath))
                ?? throw new InvalidDataException(message: "RUN_APPEARANCE_STUCK_ARROW");
        var node = new Sprite2D
        {
            Texture = _texture,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            Centered = false,
            Offset = -_entry,
            Scale = new Vector2(x: 0.125f, y: 0.125f),
        };
        _layer.AddChild(node: node);
        return node;
    }

    private void Prune()
    {
        _gateway.RequireThread();
        foreach (long id in _nodes.Keys.Except(second: _arrows.Current.Select(selector: arrow => arrow.Impact.Id))
                .ToArray())
        {
            Sprite2D node = _nodes[id];
            _layer.RemoveChild(node: node);
            node.QueueFree();
            _ = _nodes.Remove(key: id);
        }
    }
}
