using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>The atlas textures, offsets and retirement of the art one character preview draws.</summary>
internal sealed class CharacterArt
{
    internal CharacterArt(MainThreadGateway gateway, CharacterView view)
    {
        _gateway = gateway;
        _view = view;
    }

    internal void RetireArt()
    {
        _gateway.RequireThread();
        Node2D art = _view.Root.GetNode<Node2D>(path: "Art");
        foreach (Node child in art.GetChildren())
        {
            art.RemoveChild(node: child);
            child.QueueFree();
        }

        foreach (Texture2D texture in _view.OwnedTextures)
        {
            texture.Dispose();
        }

        _view.OwnedTextures.Clear();
    }

    internal Vector2 SegmentOffset(bool lower)
    {
        _gateway.RequireThread();
        if (_view.Sample.ValueKind is not JsonValueKind.Object)
        {
            return Vector2.Zero;
        }

        Vector2 offset = Point(value: _view.Sample.GetProperty(propertyName: "lowerOffset"));
        if (!lower)
        {
            offset += Point(value: _view.Sample.GetProperty(propertyName: "upperOffset"));
            offset.X += _view.Sample.GetProperty(propertyName: "flinchOffset").GetSingle();
            offset.Y += _view.Sample.GetProperty(propertyName: "transitionOffset").GetSingle();
        }

        return offset;
    }

    internal bool BowActive()
    {
        return _view.Sample.ValueKind is JsonValueKind.Object
                && CharacterJson.Text(value: _view.Sample, name: "action") is "bow"
                && CharacterJson.Text(value: _view.Sample, name: "bowStage") is not "inactive";
    }

    internal string BodyAtlas()
    {
        _gateway.RequireThread();
        string atlas = _view.Bodies.TryGetProperty(propertyName: "atlases", value: out JsonElement atlases)
                ? CharacterJson.Text(value: atlases, name: _view.Body)
                : CharacterJson.Text(value: _view.Bodies.GetProperty(propertyName: "atlas"), name: "path");
        string[] allowed = ["res://assets/characters/bodies-a.png", "res://assets/characters/bodies-b.png",
            "res://assets/characters/bodies-c.png"];
        if (!allowed.Contains(value: atlas, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "CHARACTER_PROFILE_ATLAS " + _view.Body);
        }

        return atlas[6..];
    }

    internal AtlasTexture Texture(JsonElement pack, JsonElement part, string atlas)
    {
        _gateway.RequireThread();
        _ = pack;
        if (!_view.Textures.TryGetValue(key: atlas, value: out Texture2D? texture))
        {
            texture = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: "res://" + atlas))
                    ?? throw new InvalidDataException(message: "CHARACTER_ATLAS_MISSING " + atlas);
            _view.Textures.Add(key: atlas, value: texture);
        }

        JsonElement rect = part.GetProperty(propertyName: "atlasRect");
        int x = rect[0].GetInt32();
        int y = rect[1].GetInt32();
        int width = rect[2].GetInt32();
        int height = rect[3].GetInt32();
        if (x < 0 || y < 0 || width <= 0 || height <= 0 || x + width > texture.GetWidth()
                || y + height > texture.GetHeight())
        {
            throw new InvalidDataException(message: "CHARACTER_ATLAS_BOUNDS");
        }

        var result = new AtlasTexture
        {
            Atlas = texture,
            Region = new Rect2(x: x, y: y, width: width, height: height),
            FilterClip = true
        };
        _view.OwnedTextures.Add(item: result);
        return result;
    }

    internal Vector2 Point(JsonElement value)
    {
        _gateway.RequireThread();
        return new Vector2(x: value[0].GetSingle(), y: value[1].GetSingle());
    }

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
}
