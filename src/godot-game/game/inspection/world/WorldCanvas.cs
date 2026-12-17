using System.Collections.Generic;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Creates sprites, textures and colors, finds effect rows and holds what a world preview retires.</summary>
internal sealed class WorldCanvas
{
    internal WorldCanvas(MainThreadGateway gateway, JsonElement world, JsonElement effects)
    {
        _gateway = gateway;
        _world = world;
        _effects = effects;
    }

    internal List<Node2D> Owners { get; } = [];

    internal List<Resource> Resources { get; } = [];

    internal Texture2D? WorldAtlas { get; set; }

    internal Texture2D? EffectAtlas { get; set; }

    internal Sprite2D Sprite(string key, bool world, string id)
    {
        _gateway.RequireThread();
        var sprite = new Sprite2D
        {
            Texture = Texture(key: key, world: world),
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        sprite.SetMeta(name: "resource_id", value: id);
        sprite.SetMeta(name: "part", value: key);
        Owners[0].AddChild(node: sprite);
        return sprite;
    }

    internal AtlasTexture Texture(string key, bool world)
    {
        _gateway.RequireThread();
        JsonElement part = WorldJson.Part(pack: world ? _world : _effects, key: key);
        JsonElement rect = part.GetProperty(propertyName: "atlasRect");
        var texture = new AtlasTexture
        {
            Atlas = world ? WorldAtlas : EffectAtlas,
            Region = new Rect2(x: rect[0].GetSingle(), y: rect[1].GetSingle(), width: rect[2].GetSingle(),
                    height: rect[3].GetSingle()),
            FilterClip = true
        };
        Resources.Add(item: texture);
        return texture;
    }

    internal Color ReadColor(JsonElement row)
    {
        _gateway.RequireThread();
        return new Color(r: row[0].GetSingle(), g: row[1].GetSingle(), b: row[2].GetSingle(), a: row[3].GetSingle());
    }

    internal JsonElement Effect(string id)
    {
        return WorldJson.Find(rows: _effects.GetProperty(propertyName: "effects"), key: "id", value: id);
    }

    internal void RequireActive(Node2D root, bool open)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: open && GodotObject.IsInstanceValid(instance: root)
                && (Owners.Count == 0 || (GodotObject.IsInstanceValid(instance: Owners[0])
                        && ReferenceEquals(objA: Owners[0].GetParent(), objB: root))),
                code: "WORLD_OWNER_CLOSED");
    }

    internal void Retire(Node2D root)
    {
        _gateway.RequireThread();
        foreach (Node2D owner in Owners)
        {
            if (GodotObject.IsInstanceValid(instance: owner))
            {
                if (GodotObject.IsInstanceValid(instance: root))
                {
                    root.RemoveChild(node: owner);
                }

                owner.Free();
            }
        }

        Owners.Clear();

        foreach (Resource resource in Resources)
        {
            resource.Dispose();
        }

        Resources.Clear();
    }

    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _world;
    private readonly JsonElement _effects;
}
