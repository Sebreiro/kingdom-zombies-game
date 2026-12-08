using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>Resolves the tracked Phase 4 metadata and exact imported gameplay atlas references.</summary>
internal sealed class FoundationAppearanceAssets : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Crown.Dispose();
        Arrow.Dispose();
        foreach (AtlasTexture part in _parts.Values)
        {
            part.Dispose();
        }

        _parts.Clear();
        _metadata.Clear();
    }

    internal FoundationAppearanceAssets(MainThreadGateway gateway)
    {
        _gateway = gateway;
        _gateway.RequireThread();
        byte[] corpse = Required(path: "content/packs/corpses-wildlife.json");
        _death = CharacterPreview.ReadDefinition(bytes: corpse, expectedId: "corpses-wildlife");
        JsonElement common = CorpsePreview.ReadPack(read: Read, id: "common");
        JsonElement tools = CharacterPreview.ReadDefinition(bytes: Required(path: "content/packs/items-01-10.json"),
                expectedId: "items-01-10");
        Crown = SpriteTexture(pack: common, rows: "resources", identity: "id",
                key: "common.s0.7985", expectedPath: "assets/common/donor-kit.png");
        Arrow = SpriteTexture(pack: tools, rows: "parts", identity: "key",
                key: "IT_02_master", expectedPath: "assets/equipment/items-01-10.png");
    }

    internal AtlasTexture Crown { get; }
    internal AtlasTexture Arrow { get; }
    internal double CollapseMilliseconds => _death.GetProperty(propertyName: "collapseSeconds").GetDouble() * 1000;

    internal AppearanceState State()
    {
        _gateway.RequireThread();
        return new AppearanceState(definition: Required(path: "content/packs/corpses-wildlife.json"));
    }

    internal CharacterPresentation Presentation()
    {
        _gateway.RequireThread();
        return new CharacterPresentation(animation: Required(path: "content/animation/locomotion-melee.json"),
                items: Required(path: "content/config/items.json"),
                combat: Required(path: "content/config/combat.json"),
                bow: Required(path: "content/animation/bow.json"));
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

        using Godot.FileAccess? file = Godot.FileAccess.Open(path: "res://" + path,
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
    /// Gets the camp produced-art catalog, parsed once from the packaged documents through <see cref="Read"/>. Plain
    /// sessions without camp rows never call it.
    /// </summary>
    internal FoundationCampCueState.Art CampArt()
    {
        _gateway.RequireThread();
        _campArt ??= FoundationCampCueState.Art.Parse(defenses: Required(path: "content/packs/defenses.json"),
                mainBuildings: Required(path: "content/packs/main-buildings.json"),
                world: Required(path: "content/packs/world.json"), map: Required(path: "content/world/map.json"),
                corpses: Required(path: "content/packs/corpses-wildlife.json"),
                common: Required(path: "content/packs/common.json"),
                guards: Required(path: "content/packs/guards.json"),
                portals: Required(path: "content/packs/effects-portals.json"),
                assemblies: Required(path: "content/world/portal-assemblies.json"),
                work: Required(path: "content/animation/work-special.json"),
                structures: Required(path: "content/config/structures.json"),
                towers: Required(path: "content/config/towers.json"),
                inventory: Required(path: "content/config/inventory.json"));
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

        FoundationCampCueState.Art art = CampArt();
        string path = art.Atlas(pack: pack) ?? throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS " + pack);
        FoundationInventoryInteraction.Rect rect = art.Region(pack: pack, key: key)
                ?? throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS_REGION " + key);
        Texture2D texture = ResourceLoader.Load<Texture2D>(path: path)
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

    /// <summary>Gets one cached common.json sprite texture (wildlife, carcasses and the portal ruin).</summary>
    internal AtlasTexture Common(string spriteId)
    {
        _gateway.RequireThread();
        return Part(pack: FoundationCampCueState.Art.Common, key: spriteId);
    }

    private static readonly HashSet<string> _expected = new(collection:
            ["content/animation/fits-a.json", "content/animation/fits-b.json", "content/animation/fits-c.json",
                "content/packs/bodies-a.json", "content/packs/bodies-b.json", "content/packs/bodies-c.json",
                "content/packs/items-01-10.json", "content/packs/items-11-24.json", "content/packs/common.json",
                "content/packs/corpses-wildlife.json", "content/animation/locomotion-melee.json",
                "content/config/items.json", "content/config/combat.json", "content/animation/bow.json",
                "content/packs/defenses.json", "content/packs/main-buildings.json", "content/packs/world.json",
                "content/world/map.json", "content/packs/guards.json", "content/packs/effects-portals.json",
                "content/world/portal-assemblies.json", "content/animation/work-special.json",
                "content/config/structures.json", "content/config/towers.json", "content/config/inventory.json"],
            comparer: StringComparer.Ordinal);
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, byte[]> _metadata = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<(string Pack, string Key), AtlasTexture> _parts = [];
    private readonly JsonElement _death;
    private FoundationCampCueState.Art? _campArt;

    private byte[] Required(string path)
    {
        return Read(path: path) ?? throw new InvalidDataException(message: "RUN_APPEARANCE_RESOURCE_MISSING " + path);
    }

    private AtlasTexture SpriteTexture(JsonElement pack, string rows, string identity, string key, string expectedPath)
    {
        _gateway.RequireThread();
        string? path = pack.GetProperty(propertyName: "atlas").GetProperty(propertyName: "path").GetString();
        if (!StringComparer.Ordinal.Equals(x: path, y: expectedPath))
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS " + key);
        }

        JsonElement resource = pack.GetProperty(propertyName: rows).EnumerateArray().Single(predicate: part =>
                StringComparer.Ordinal.Equals(x: part.GetProperty(propertyName: identity).GetString(), y: key));
        JsonElement rect = resource.GetProperty(propertyName: "atlasRect");
        Texture2D texture = ResourceLoader.Load<Texture2D>(path: "res://" + expectedPath)
                ?? throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS " + expectedPath);
        int x = rect[0].GetInt32();
        int y = rect[1].GetInt32();
        int width = rect[2].GetInt32();
        int height = rect[3].GetInt32();
        if (x < 0 || y < 0 || width <= 0 || height <= 0 || x > texture.GetWidth() - width
                || y > texture.GetHeight() - height)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_ATLAS_REGION " + key);
        }

        return new AtlasTexture
        {
            Atlas = texture,
            Region = new Rect2(x: x, y: y, width: width, height: height),
            FilterClip = true,
        };
    }
}
