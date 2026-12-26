using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Loads the packed pictures of the campaign views once. Every part is checked at the start, so a broken pack fails
/// there and not in the middle of a night. An error names the pack and the part.
/// <para>
/// The camp window that the inspection hub builds names this class through the outcome card. So every loaded resource
/// goes through <see cref="HubResources.Keep"/>, which holds it while a hub is open and does nothing in the game.
/// </para>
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

        foreach (ImageTexture outline in _outlines.Values)
        {
            outline.Dispose();
        }

        _parts.Clear();
        _outlines.Clear();
        _atlases.Clear();
    }

    /// <summary>Names the pack of the environment, the moon and the map pictures.</summary>
    internal const string World = "world";

    /// <summary>Names the pack of the player shapes and colours.</summary>
    internal const string Identities = CampaignPack.Identities;

    /// <summary>Names the pack of the portal clips, the spit and the other effects.</summary>
    internal const string Effects = "effects-portals";

    internal CampaignArt(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        foreach (string pack in new[] { World, Identities, Effects })
        {
            Load(pack: pack);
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

        InventoryModelRect region = CampaignPack.Region(row: Row(pack: pack, key: key));
        var part = new AtlasTexture
        {
            Atlas = _atlases[key: pack],
            Region = new Rect2(x: region.X, y: region.Y, width: region.Width, height: region.Height),
            FilterClip = true,
        };
        _parts.Add(key: (pack, key), value: part);
        return part;
    }

    /// <summary>
    /// Gets the white line around a picture, made once from its opaque pixels. It is <see cref="MapOutline.Thickness"/>
    /// larger than the picture on each side.
    /// </summary>
    internal ImageTexture Outline(string pack, string key)
    {
        _gateway.RequireThread();
        if (_outlines.TryGetValue(key: (pack, key), value: out ImageTexture? cached))
        {
            return cached;
        }

        using Image? picture = Part(pack: pack, key: key).GetImage();
        if (picture is null || picture.IsEmpty() || picture.IsCompressed())
        {
            throw new InvalidDataException(message: "CAMPAIGN_ART_PIXELS " + pack + " " + key);
        }

        using var line = Image.CreateEmpty(width: picture.GetWidth() + (2 * MapOutline.Thickness),
                height: picture.GetHeight() + (2 * MapOutline.Thickness), useMipmaps: false,
                format: Image.Format.Rgba8);
        foreach ((int x, int y) in MapOutline.Pixels(width: picture.GetWidth(), height: picture.GetHeight(),
                opaque: (x, y) => picture.GetPixel(x: x, y: y).A > 0.5f))
        {
            line.SetPixel(x: x + MapOutline.Thickness, y: y + MapOutline.Thickness, color: Colors.White);
        }

        var outline = ImageTexture.CreateFromImage(image: line);
        _outlines.Add(key: (pack, key), value: outline);
        return outline;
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
        return Pack(pack: pack).Root;
    }

    private const int MaximumBytes = 2_097_152;
    private const string PackFolder = "content/packs/";
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, CampaignPack> _packs = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, Texture2D> _atlases = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<(string pack, string key), AtlasTexture> _parts = [];
    private readonly Dictionary<(string pack, string key), ImageTexture> _outlines = [];

    private void Load(string pack)
    {
        _gateway.RequireThread();
        _packs.Add(key: pack, value: CampaignPack.Read(pack: pack, data: Bytes(pack: pack), size: path =>
        {
            Texture2D atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: path))
                    ?? throw new InvalidDataException(message: "CAMPAIGN_ART_ATLAS " + pack + " " + path);
            _atlases.Add(key: pack, value: atlas);
            return (atlas.GetWidth(), atlas.GetHeight());
        }));
    }

    private byte[] Bytes(string pack)
    {
        _gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + PackFolder + pack + ".json",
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

    private CampaignPack Pack(string pack)
    {
        return _packs.TryGetValue(key: pack, value: out CampaignPack? data) ? data
                : throw new InvalidDataException(message: "CAMPAIGN_ART_PACK " + pack);
    }

    private JsonElement Row(string pack, string key)
    {
        return Pack(pack: pack).Rows.TryGetValue(key: key, value: out JsonElement row) ? row
                : throw new InvalidDataException(message: "CAMPAIGN_ART_PART " + pack + " " + key);
    }
}
