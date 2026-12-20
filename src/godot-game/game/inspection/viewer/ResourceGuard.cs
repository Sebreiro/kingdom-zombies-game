using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Viewer;

/// <summary>
/// The structural tower guard of one resource preview, drawn from the guard pack: the torso and the arms with the
/// bow of one release frame, placed by the frame's anchor at the guard's feet. Holding shows the first frame; a
/// release shows the frame of the given time and returns to the first frame once the release is over.
/// </summary>
internal sealed class ResourceGuard
{
    internal const string Source = "content/packs/guards.json";

    internal ResourceGuard(MainThreadGateway gateway, Node2D art, Func<string, byte[]?> read,
            JsonElement definition)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _definition = definition;
        JsonElement atlas = Field(parent: definition, name: "atlas");
        if (Text(parent: atlas, name: "path") is not Atlas
                || Frames().Length == 0 || Number(parent: Frames()[0], name: "time") != 0)
        {
            throw new InvalidDataException(message: "GUARD_DEFINITION");
        }

        string path = Atlas["res://".Length..];
        byte[] pixels = read(arg: path) ?? throw new InvalidDataException(message: "GUARD_ATLAS_MISSING");
        if (!StringComparer.Ordinal.Equals(x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: pixels)),
                y: Text(parent: atlas, name: "sha256")))
        {
            throw new InvalidDataException(message: "GUARD_ATLAS_HASH");
        }

        _atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: "res://" + path))
                ?? throw new InvalidDataException(message: "GUARD_ATLAS_NATIVE");
        _art = art;
        art.AddChild(node: new Node2D { Name = Guard, Position = _feet, Scale = new Vector2(x: Zoom, y: Zoom) });
    }

    internal void Show(bool release, double seconds)
    {
        _gateway.RequireThread();
        JsonElement[] frames = Frames();
        double stop = Number(parent: Field(parent: _definition, name: "timing"), name: "stop");
        int index = release && seconds < stop
                ? Array.FindLastIndex(array: frames, match: frame => Number(parent: frame, name: "time") <= seconds)
                : 0;
        JsonElement frame = frames[Math.Max(val1: 0, val2: index)];
        JsonElement anchor = Field(parent: frame, name: "anchor");
        if (anchor.ValueKind is not JsonValueKind.Array || anchor.GetArrayLength() != 2)
        {
            throw new InvalidDataException(message: "GUARD_ANCHOR");
        }

        Node2D guard = _art.GetNode<Node2D>(path: Guard);
        foreach (Node child in guard.GetChildren())
        {
            guard.RemoveChild(node: child);
            child.QueueFree();
        }

        foreach ((string name, string field) in new[] { ("Body", "body"), ("Arms", "arms") })
        {
            string part = Text(parent: frame, name: field);
            var sprite = new Sprite2D
            {
                Name = name,
                Centered = false,
                Texture = Part(key: part),
                Position = new Vector2(x: -anchor[0].GetSingle(), y: -anchor[1].GetSingle()),
            };
            sprite.SetMeta(name: "part", value: part);
            sprite.SetMeta(name: "source", value: "guards");
            guard.AddChild(node: sprite);
        }

        guard.SetMeta(name: "guard", value: JsonSerializer.Serialize(value: new
        {
            frame = Math.Max(val1: 0, val2: index),
            time = Number(parent: frame, name: "time"),
            body = Text(parent: frame, name: "body"),
            arms = Text(parent: frame, name: "arms"),
            release,
            loot = false,
        }));
    }

    internal void Close()
    {
        _gateway.RequireThread();
        foreach (AtlasTexture texture in _parts.Values)
        {
            texture.Dispose();
        }

        _parts.Clear();
    }

    private const string Atlas = "res://assets/characters/structural-guard.png";
    private const string Guard = "Guard";
    private const float Zoom = 6;

    private static readonly Vector2 _feet = new(x: 150, y: 100);

    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _definition;
    private readonly Texture2D _atlas;
    private readonly Node2D _art;
    private readonly Dictionary<string, AtlasTexture> _parts = new(comparer: StringComparer.Ordinal);

    private static JsonElement Field(JsonElement parent, string name)
    {
        return parent.ValueKind is JsonValueKind.Object
                && parent.TryGetProperty(propertyName: name, value: out JsonElement value)
                ? value : throw new InvalidDataException(message: "GUARD_FIELD " + name);
    }

    private static string Text(JsonElement parent, string name)
    {
        JsonElement value = Field(parent: parent, name: name);
        return value.ValueKind is JsonValueKind.String ? value.GetString() ?? ""
                : throw new InvalidDataException(message: "GUARD_TEXT " + name);
    }

    private static double Number(JsonElement parent, string name)
    {
        JsonElement value = Field(parent: parent, name: name);
        return value.ValueKind is JsonValueKind.Number ? value.GetDouble()
                : throw new InvalidDataException(message: "GUARD_NUMBER " + name);
    }

    private JsonElement[] Frames()
    {
        JsonElement frames = Field(parent: _definition, name: "frames");
        return frames.ValueKind is JsonValueKind.Array ? [.. frames.EnumerateArray()]
                : throw new InvalidDataException(message: "GUARD_FRAMES");
    }

    private AtlasTexture Part(string key)
    {
        if (!_parts.TryGetValue(key: key, value: out AtlasTexture? texture))
        {
            JsonElement parts = Field(parent: _definition, name: "parts");
            JsonElement row = parts.ValueKind is JsonValueKind.Array
                    ? parts.EnumerateArray().FirstOrDefault(predicate: part => StringComparer.Ordinal.Equals(
                            x: Text(parent: part, name: "key"), y: key))
                    : default;
            JsonElement rect = Field(parent: row, name: "atlasRect");
            if (rect.ValueKind is not JsonValueKind.Array || rect.GetArrayLength() != 4)
            {
                throw new InvalidDataException(message: "GUARD_PART " + key);
            }

            var region = new Rect2(x: rect[0].GetSingle(), y: rect[1].GetSingle(), width: rect[2].GetSingle(),
                    height: rect[3].GetSingle());
            if (region.Position.X < 0 || region.Position.Y < 0 || region.Size.X <= 0 || region.Size.Y <= 0
                    || region.End.X > _atlas.GetWidth() || region.End.Y > _atlas.GetHeight())
            {
                throw new InvalidDataException(message: "GUARD_PART " + key);
            }

            texture = new AtlasTexture { Atlas = _atlas, Region = region, FilterClip = true };
            _parts.Add(key: key, value: texture);
        }

        return texture;
    }
}
