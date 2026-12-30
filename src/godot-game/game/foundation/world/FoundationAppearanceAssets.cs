using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Resolves the art the running world draws: the character rigs, the tracked camp metadata and the exact imported
/// camp atlas references.
/// </summary>
internal sealed class FoundationAppearanceAssets : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Rigs.Dispose();
        foreach (AtlasTexture part in _parts.Values)
        {
            part.Dispose();
        }

        foreach (ImageTexture? inside in _insides.Values)
        {
            inside?.Dispose();
        }

        _parts.Clear();
        _insides.Clear();
        _metadata.Clear();
    }

    internal FoundationAppearanceAssets(MainThreadGateway gateway)
    {
        _gateway = gateway;
        _gateway.RequireThread();
        Rigs = new RigLibrary(gateway: gateway);
    }

    internal RigLibrary Rigs { get; }

    /// <summary>Gets the numbers that move an actor of a body. The name of its node makes the offset its own.</summary>
    internal RigFacts Facts(string body, string node)
    {
        _gateway.RequireThread();
        return Rigs.Facts(body: body) with
        {
            Offset = RigBodies.Hash(text: node) % 1000 / 1000.0,
        };
    }

    internal byte[]? Read(string path)
    {
        _gateway.RequireThread();
        if (!_expected.Contains(item: path))
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_RESOURCE " + path);
        }

        if (_metadata.TryGetValue(key: path, value: out byte[]? previous))
        {
            return previous;
        }

        using var file = Godot.FileAccess.Open(path: "res://" + path,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > 2097152)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_RESOURCE_SIZE " + path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_RESOURCE_READ " + path);
        }

        _metadata.Add(key: path, value: bytes);
        return bytes;
    }

    /// <summary>
    /// Gets the camp produced-art catalog, parsed once from the packaged documents through <see cref="Read"/>, with
    /// the pictures of the barracks, the sawmill and the workshop set on it once. Plain sessions without camp rows
    /// never call it.
    /// </summary>
    internal CampArtCatalog CampArt()
    {
        _gateway.RequireThread();
        _campArt ??= CampArtReader.Parse(defenses: Required(path: "content/packs/defenses.json"),
                mainBuildings: Required(path: "content/packs/main-buildings.json"),
                world: Required(path: "content/packs/world.json"), map: Required(path: "content/world/map.json"),
                corpses: Required(path: "content/packs/corpses-wildlife.json"),
                common: Required(path: "content/packs/common.json"),
                portals: Required(path: "content/packs/effects-portals.json"),
                assemblies: Required(path: "content/world/portal-assemblies.json"),
                work: Required(path: "content/animation/work-special.json"),
                structures: Required(path: "content/config/structures.json"),
                towers: Required(path: "content/config/towers.json"),
                inventory: Required(path: "content/config/inventory.json"));
        _campArt.Buildings ??= CampBuildingReader.Parse(pack: Required(path: "content/packs/camp-buildings.json"),
                buildings: Required(path: "content/config/buildings.json"), model: _campArt.Model);
        return _campArt;
    }

    /// <summary>
    /// Gets one cached atlas texture per camp pack key through the delivered atlas rules: the catalog's res:// atlas
    /// path and a region inside the imported texture.
    /// </summary>
    internal AtlasTexture Part(string pack, string key)
    {
        _gateway.RequireThread();
        if (_parts.TryGetValue(key: (pack, key), value: out AtlasTexture? cached))
        {
            return cached;
        }

        CampArtCatalog art = CampArt();
        string path = art.Atlas(pack: pack) ?? throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS " + pack);
        InventoryModelRect rect = art.Region(pack: pack, key: key)
                ?? throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS_REGION " + key);
        Texture2D texture = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: path))
                ?? throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS " + path);
        if (rect.X > texture.GetWidth() - rect.Width || rect.Y > texture.GetHeight() - rect.Height)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS_REGION " + key);
        }

        var part = new AtlasTexture
        {
            Atlas = texture,
            Region = new Rect2(x: rect.X, y: rect.Y, width: rect.Width, height: rect.Height),
            FilterClip = true,
        };
        _parts.Add(key: (pack, key), value: part);
        return part;
    }

    /// <summary>
    /// Puts the dark inside of a hall behind the sprite of its layer (<see cref="CampArtInside"/>); a layer without
    /// an inside gets nothing. The inside is a child of the sprite that is drawn behind it, so it has the place, the
    /// scale and the light of the picture and matches it cell by cell. Its picture is made once for each part from
    /// the pixels of the atlas. When the engine does not give these pixels, the hall stays as it is.
    /// </summary>
    internal void AddInside(CampArtLayer layer, Sprite2D facade)
    {
        _gateway.RequireThread();
        if (!layer.Inside)
        {
            return;
        }

        if (!_insides.TryGetValue(key: (layer.Pack, layer.Key), value: out ImageTexture? inside))
        {
            inside = Inside(part: Part(pack: layer.Pack, key: layer.Key));
            _insides.Add(key: (layer.Pack, layer.Key), value: inside);
        }

        if (inside is not null)
        {
            facade.AddChild(node: new Sprite2D
            {
                Name = "Inside",
                Texture = inside,
                Centered = false,
                ShowBehindParent = true,
            });
        }
    }

    /// <summary>Gets one cached common.json sprite texture (wildlife, carcasses and the portal ruin).</summary>
    internal AtlasTexture Common(string spriteId)
    {
        _gateway.RequireThread();
        return Part(pack: CampArtCatalog.Common, key: spriteId);
    }

    private static readonly HashSet<string> _expected = new(collection:
            ["content/packs/common.json", "content/packs/corpses-wildlife.json", "content/packs/defenses.json",
                "content/packs/main-buildings.json", "content/packs/world.json",
                "content/world/map.json", "content/packs/effects-portals.json",
                "content/world/portal-assemblies.json", "content/animation/work-special.json",
                "content/config/structures.json", "content/config/towers.json", "content/config/inventory.json",
                "content/packs/camp-buildings.json", "content/config/buildings.json"],
            comparer: StringComparer.Ordinal);
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, byte[]> _metadata = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<(string Pack, string Key), AtlasTexture> _parts = [];
    private readonly Dictionary<(string Pack, string Key), ImageTexture?> _insides = [];
    private CampArtCatalog? _campArt;

    /// <summary>Paints the inside of one part from the pixels of its region of the atlas, or gets null.</summary>
    private static ImageTexture? Inside(AtlasTexture part)
    {
        using Image? sheet = part.Atlas.GetImage();
        if (sheet is null || sheet.IsEmpty() || (sheet.IsCompressed() && sheet.Decompress() is not Error.Ok))
        {
            return null;
        }

        var region = new Rect2I(x: (int)part.Region.Position.X, y: (int)part.Region.Position.Y,
                width: (int)part.Region.Size.X, height: (int)part.Region.Size.Y);
        using Image picture = sheet.GetRegion(region: region);
        picture.Convert(format: Image.Format.Rgba8);
        byte[] pixels = picture.GetData();
        int width = region.Size.X;
        using var painted = Image.CreateFromData(width: width, height: region.Size.Y, useMipmaps: false,
                format: Image.Format.Rgba8, data: CampArtInside.Picture(width: width, height: region.Size.Y,
                        solid: (x, y) => pixels[(((y * width) + x) * 4) + 3] > 0));
        return ImageTexture.CreateFromImage(image: painted);
    }

    private byte[] Required(string path)
    {
        return Read(path: path) ?? throw new InvalidDataException(message: "RUN_APPEARANCE_RESOURCE_MISSING " + path);
    }
}
