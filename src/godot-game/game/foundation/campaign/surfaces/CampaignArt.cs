using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Loads the packed pictures of the campaign views once. Every part is checked at the start, so a broken pack fails
/// there and not in the middle of a night. An error names the pack and the part.
/// </summary>
internal sealed class CampaignArt : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        foreach (AtlasTexture part in _parts.Values)
        {
            part.Dispose();
        }

        _parts.Clear();
        _atlases.Clear();
    }

    /// <summary>Names the pack of the environment, the moon and the map pictures.</summary>
    internal const string World = "world";

    /// <summary>Names the pack of the player shapes and colours.</summary>
    internal const string Identities = "player-identities";

    /// <summary>Names the pack of the portal clips, the spit and the other effects.</summary>
    internal const string Effects = "effects-portals";

    internal CampaignArt(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        foreach (string pack in new[] { World, Identities, Effects })
        {
            try
            {
                Load(pack: pack);
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException
                    or KeyNotFoundException or FormatException or IndexOutOfRangeException)
            {
                throw new InvalidDataException(message: "CAMPAIGN_ART " + pack + " " + error.Message,
                        innerException: error);
            }
        }
    }

    /// <summary>Gets one cached picture.</summary>
    internal AtlasTexture Part(string pack, string key)
    {
        _gateway.RequireThread();
        if (_parts.TryGetValue(key: (pack, key), value: out AtlasTexture? cached))
        {
            return cached;
        }

        Rect2I region = Region(row: Row(pack: pack, key: key));
        var part = new AtlasTexture
        {
            Atlas = _atlases[key: pack],
            Region = new Rect2(position: region.Position, size: region.Size),
            FilterClip = true,
        };
        _parts.Add(key: (pack, key), value: part);
        return part;
    }

    /// <summary>
    /// Gets the offset of the upper left corner of a part from its contact point in authored pixels, or null when the
    /// pack states none.
    /// </summary>
    internal Vector2? Place(string pack, string key)
    {
        JsonElement row = Row(pack: pack, key: key);
        if (!row.TryGetProperty(propertyName: "registration", value: out JsonElement registration)
                || registration.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }

        JsonElement offset = registration.GetProperty(propertyName: "offsetTopLeftExact");
        return new Vector2(x: offset[index: 0].GetSingle(), y: offset[index: 1].GetSingle());
    }

    /// <summary>Gets the parsed pack for its shapes, colours and clips.</summary>
    internal JsonElement Root(string pack)
    {
        return _roots.TryGetValue(key: pack, value: out JsonElement root) ? root
                : throw new InvalidDataException(message: "CAMPAIGN_ART_PACK " + pack);
    }

    private const int MaximumBytes = 2_097_152;
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, JsonElement> _roots = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, Texture2D> _atlases = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<(string pack, string key), JsonElement> _rows = [];
    private readonly Dictionary<(string pack, string key), AtlasTexture> _parts = [];

    private void Load(string pack)
    {
        _gateway.RequireThread();
        using var document = JsonDocument.Parse(utf8Json: Bytes(pack: pack), options: new JsonDocumentOptions
        {
            AllowDuplicateProperties = false,
            MaxDepth = 64,
        });
        JsonElement root = document.RootElement.Clone();
        string path = root.GetProperty(propertyName: "atlas").GetProperty(propertyName: "path").GetString() ?? "";
        path = path.StartsWith(value: "res://", comparisonType: StringComparison.Ordinal) ? path : "res://" + path;
        Texture2D atlas = ResourceLoader.Load<Texture2D>(path: path)
                ?? throw new InvalidDataException(message: "CAMPAIGN_ART_ATLAS " + pack + " " + path);
        var bounds = new Rect2I(x: 0, y: 0, width: atlas.GetWidth(), height: atlas.GetHeight());
        foreach (JsonElement row in root.GetProperty(propertyName: "parts").EnumerateArray())
        {
            string key = row.GetProperty(propertyName: pack is Identities ? "id" : "key").GetString() ?? "";
            Rect2I region = Region(row: row);
            if (!region.HasArea() || !bounds.Encloses(b: region) || !_rows.TryAdd(key: (pack, key), value: row))
            {
                throw new InvalidDataException(message: "CAMPAIGN_ART_PART " + pack + " " + key);
            }
        }

        _roots.Add(key: pack, value: root);
        _atlases.Add(key: pack, value: atlas);
    }

    private byte[] Bytes(string pack)
    {
        _gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://content/packs/" + pack + ".json",
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > MaximumBytes)
        {
            throw new InvalidDataException(message: "CAMPAIGN_ART_SIZE " + pack);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        return (ulong)bytes.Length == length && file.GetError() is Error.Ok or Error.FileEof ? bytes
                : throw new InvalidDataException(message: "CAMPAIGN_ART_READ " + pack);
    }

    private JsonElement Row(string pack, string key)
    {
        return _rows.TryGetValue(key: (pack, key), value: out JsonElement row) ? row
                : throw new InvalidDataException(message: "CAMPAIGN_ART_PART " + pack + " " + key);
    }

    private static Rect2I Region(JsonElement row)
    {
        JsonElement rect = row.GetProperty(propertyName: "atlasRect");
        return new Rect2I(x: rect[index: 0].GetInt32(), y: rect[index: 1].GetInt32(),
                width: rect[index: 2].GetInt32(), height: rect[index: 3].GetInt32());
    }
}
