using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using static KingdomZombies.Foundation.Camp.Cues.CampArtJson;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>Reads the packaged camp art documents strictly into the tables of a <see cref="CampArtCatalog"/>.</summary>
internal sealed class CampArtReader
{
    /// <summary>
    /// Parses the packaged art documents strictly. A duplicate key, a rect outside its declared atlas or a
    /// missing state, part, sprite, clip or component throws CAMP_CUE_ART. Every document but defenses.json is
    /// optional, so a caller may parse only what it draws.
    /// </summary>
    internal static CampArtCatalog Parse(ReadOnlySpan<byte> defenses, ReadOnlySpan<byte> mainBuildings = default,
            ReadOnlySpan<byte> world = default, ReadOnlySpan<byte> map = default,
            ReadOnlySpan<byte> corpses = default, ReadOnlySpan<byte> common = default,
            ReadOnlySpan<byte> portals = default, ReadOnlySpan<byte> assemblies = default,
            ReadOnlySpan<byte> work = default, ReadOnlySpan<byte> structures = default,
            ReadOnlySpan<byte> towers = default, ReadOnlySpan<byte> inventory = default)
    {
        var art = new CampArtReader();
        Load(bytes: defenses, read: art.ReadDefenses);
        Load(bytes: mainBuildings, read: art.ReadMain);
        Load(bytes: world, read: art.ReadEnvironment);
        Load(bytes: map, read: art.ReadMap);
        Load(bytes: corpses, read: art.ReadCorpses);
        Load(bytes: work, read: art.ReadWork);
        Load(bytes: structures, read: art.ReadStructures);
        Load(bytes: towers, read: art.ReadTowers);
        Load(bytes: inventory, read: art.ReadInventory);
        Load(bytes: assemblies, read: art.ReadAssemblies);
        Load(bytes: portals, read: art.ReadPortalClips);
        Load(bytes: common, read: art.ReadCommon);
        art._model.Validate();
        return new CampArtCatalog { Model = art._model };
    }

    private readonly CampArtModel _model = new();
    private readonly Dictionary<string, (string Frame, string Damaged)> _frames =
            new(comparer: StringComparer.Ordinal);
    private string? _portalRuinClip;

    private CampArtReader()
    {
    }

    private Dictionary<(string Pack, string Key), Rect> Rects => _model.Rects;
    private Dictionary<string, string> Atlases => _model.Atlases;
    private Dictionary<(string Kind, int Tier), Dictionary<string, string>> Tiers => _model.Tiers;
    private Dictionary<string, (int X, int Y)> Anchors => _model.Anchors;
    private Dictionary<(string Structure, string Socket), (int X, int Y, int Facing)> Sockets => _model.Sockets;
    private Dictionary<string, CampMapNode> Nodes => _model.Nodes;
    private Dictionary<string, (int Layers, int Capacity, long Reach)> Plants => _model.Plants;
    private Dictionary<string, CampMapClearing> Clearings => _model.Clearings;
    private Dictionary<string, long> StructureReaches => _model.StructureReaches;
    private Dictionary<string, (bool Stump, bool Mark, double Rotation, double Seconds)> States => _model.States;
    private Dictionary<string, string> Living => _model.Living;
    private Dictionary<string, string> Endpoints => _model.Endpoints;
    private Dictionary<string, CampWildlifeClip> Clips => _model.Clips;
    private Dictionary<string, (double X, double Y)> Registrations => _model.Registrations;
    private Dictionary<string, CampWorkClip> WorkClips => _model.WorkClips;
    private Dictionary<string, (int X, int Y)> Pivots => _model.Pivots;

    private static string AtlasPath(string path)
    {
        const string Source = "src/godot-game/";
        string local = path.StartsWith(value: "res://", comparisonType: StringComparison.Ordinal) ? path[6..]
                : path.StartsWith(value: Source, comparisonType: StringComparison.Ordinal)
                        ? path[Source.Length..] : path;
        return local.StartsWith(value: "assets/", comparisonType: StringComparison.Ordinal)
                && local.EndsWith(value: ".png", comparisonType: StringComparison.Ordinal)
                && !local.Contains(value: "..", comparisonType: StringComparison.Ordinal)
                ? "res://" + local : throw Fail(code: ArtCode, detail: path);
    }

    private static void Load(ReadOnlySpan<byte> bytes, Reader read)
    {
        if (bytes.IsEmpty)
        {
            return;
        }

        if (bytes.Length > 2_097_152)
        {
            throw Fail(code: ArtCode, detail: "size");
        }

        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes.ToArray(), options: new JsonDocumentOptions
            {
                AllowDuplicateProperties = false,
                MaxDepth = 64,
            });
            read(root: document.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or FormatException or IndexOutOfRangeException)
        {
            throw new InvalidDataException(message: ArtCode + " " + error.Message, innerException: error);
        }
    }

    /// <summary>Records every keyed rect of a pack inside the pack's declared atlas.</summary>
    private void ReadRects(string pack, JsonElement root, string rows, string identity)
    {
        JsonElement atlas = ArtField(parent: root, name: "atlas");
        (int width, int height) = atlas.TryGetProperty(propertyName: "size", value: out JsonElement size)
                ? ArtPair(value: size, detail: pack) : (ArtInteger(value: ArtField(parent: atlas, name: "width"),
                        detail: pack), ArtInteger(value: ArtField(parent: atlas, name: "height"), detail: pack));
        Atlases[pack] = AtlasPath(path: ArtText(parent: atlas, name: "path"));
        foreach (JsonElement part in ArtField(parent: root, name: rows).EnumerateArray())
        {
            if (!part.TryGetProperty(propertyName: "atlasRect", value: out JsonElement value))
            {
                continue;
            }

            string key = ArtText(parent: part, name: identity);
            if (value.ValueKind is not JsonValueKind.Array || value.GetArrayLength() != 4)
            {
                throw Fail(code: ArtCode, detail: key);
            }

            var rect = new Rect(x: ArtInteger(value: value[0], detail: key), y: ArtInteger(value: value[1],
                    detail: key), width: ArtInteger(value: value[2], detail: key), height: ArtInteger(
                            value: value[3], detail: key));
            if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X > width - rect.Width
                    || rect.Y > height - rect.Height || !Rects.TryAdd(key: (pack, key), value: rect))
            {
                throw Fail(code: ArtCode, detail: key);
            }
        }
    }

    private void ReadDefenses(JsonElement root)
    {
        ReadRects(pack: Defenses, root: root, rows: "parts", identity: "key");
        foreach (JsonElement part in ArtField(parent: root, name: "parts").EnumerateArray())
        {
            string key = ArtText(parent: part, name: "key");
            if (key is "site-wall" or "site-tower")
            {
                (int x, int y) = ArtPair(value: ArtField(parent: part, name: "anchor"), detail: key);
                Rect rect = Rects[(Defenses, key)];
                Anchors[key] = x >= 0 && x <= rect.Width && y > 0 && y <= rect.Height ? (x, y)
                        : throw Fail(code: ArtCode, detail: key);
            }

            if (part.TryGetProperty(propertyName: "emptyRows", value: out JsonElement rows))
            {
                AddFoot(key: key, rows: ArtInteger(value: rows, detail: key));
            }
        }

        foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
        {
            JsonElement states = ArtField(parent: tier, name: "states");
            AddTier(kind: ArtText(parent: tier, name: "kind"),
                    tier: ArtInteger(value: ArtField(parent: tier, name: "tier"), detail: "tier"),
                    states: new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                    {
                        ["intact"] = ArtText(parent: states, name: "intact"),
                        ["damage-light"] = ArtText(parent: states, name: "damage-light"),
                        ["damage-heavy"] = ArtText(parent: states, name: "damage-heavy"),
                        ["destroyed"] = ArtText(parent: states, name: "destroyed"),
                        ["frame"] = ArtText(parent: tier, name: "frame"),
                        ["frame-damaged"] = ArtText(parent: tier, name: "damagedFrame"),
                    });
        }

        foreach (JsonElement frame in ArtField(parent: root, name: "frames").EnumerateArray())
        {
            string structure = ArtText(parent: frame, name: "structure");
            _frames[structure] = (ArtText(parent: frame, name: "frame"),
                    ArtText(parent: frame, name: "damagedFrame"));
        }

        JsonElement visibility = ArtField(parent: root, name: "visibility");
        _model.IntactAbove = ArtNumber(parent: visibility, name: "intactAbove");
        _model.LightAbove = ArtNumber(parent: visibility, name: "lightDamageAbove");
        _model.FrameDamagedBelow = ArtNumber(parent: visibility, name: "newFrameMaxHealthFraction");
    }

    /// <summary>
    /// Adds the lowest row of wood of a picture with empty rows below it. The layout repeats this row down to the
    /// ground. A marker has no such rows: its anchor already says where its picture meets the ground.
    /// </summary>
    private void AddFoot(string key, int rows)
    {
        Rect rect = Rects[(Defenses, key)];
        if (rows <= 0 || rows >= rect.Height || Anchors.ContainsKey(key: key) || !Rects.TryAdd(
                key: (Defenses, key + CampArtLayout.FootSuffix), value: new Rect(x: rect.X,
                        y: rect.Y + rect.Height - rows - 1, width: rect.Width, height: 1)))
        {
            throw Fail(code: ArtCode, detail: key);
        }

        _model.EmptyRows[key] = rows;
    }

    private void ReadMain(JsonElement root)
    {
        ReadRects(pack: MainBuildings, root: root, rows: "parts", identity: "key");
        foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
        {
            JsonElement states = ArtField(parent: tier, name: "states");
            int level = ArtInteger(value: ArtField(parent: tier, name: "tier"), detail: "tier");
            string key = "main-" + level.ToString(provider: CultureInfo.InvariantCulture);
            (string frame, string damaged) = _frames.TryGetValue(key: key, value: out (string, string) pair)
                    ? pair : throw Fail(code: ArtCode, detail: key);
            AddTier(kind: "main", tier: level, states: new Dictionary<string, string>(
                    comparer: StringComparer.Ordinal)
            {
                ["intact"] = ArtText(parent: states, name: "intact"),
                ["damage-light"] = ArtText(parent: states, name: "damage-light"),
                ["damage-heavy"] = ArtText(parent: states, name: "damage-heavy"),
                ["destroyed"] = ArtText(parent: states, name: "defeated"),
                ["frame"] = frame,
                ["frame-damaged"] = damaged,
                ["scaffold"] = ArtText(parent: tier, name: "upgradeOverlay"),
            });
            CampArtLayout.AddMain(model: _model, tier: tier);
        }
    }

    private void ReadEnvironment(JsonElement root)
    {
        ReadRects(pack: CampArtCatalog.Environment, root: root, rows: "parts", identity: "key");
    }

    private void ReadMap(JsonElement root)
    {
        foreach (JsonElement node in ArtField(parent: ArtField(parent: root, name: "native"), name: "nodes")
                .EnumerateArray())
        {
            string id = ArtText(parent: node, name: "id");
            (int x, int y) = ArtPair(value: ArtField(parent: node, name: "position"), detail: id);
            if (!Nodes.TryAdd(key: id, value: new CampMapNode(part: ArtText(parent: node, name: "part"), x: x, y: y,
                    z: ArtInteger(value: ArtField(parent: node, name: "z"), detail: id),
                    rotation: ArtNumber(parent: node, name: "rotation"))))
            {
                throw Fail(code: ArtCode, detail: id);
            }
        }

        foreach (JsonElement plant in ArtField(parent: root, name: "plants").EnumerateArray())
        {
            int capacity = ArtInteger(value: ArtField(parent: plant, name: "capacity"), detail: "capacity");
            string id = ArtText(parent: plant, name: "id");
            Plants[id] = (ArtField(parent: plant, name: "stockLayers")
                    .GetArrayLength(), capacity > 0 ? capacity : throw Fail(code: ArtCode, detail: "capacity"),
                    ArtReach(parent: plant, name: "interactionRadius", owner: id));
        }

        foreach (JsonElement site in ArtField(parent: root, name: "walls").EnumerateArray()
                .Concat(second: ArtField(parent: root, name: "towers").EnumerateArray()))
        {
            string id = ArtText(parent: site, name: "id");
            StructureReaches[id] = ArtReach(parent: site, name: "interactionRadius", owner: id);
        }

        foreach (JsonElement row in ArtField(parent: root, name: "clearings").EnumerateArray())
        {
            AddClearing(row: row);
        }

        foreach (JsonElement state in ArtField(parent: root, name: "clearingStates").EnumerateArray())
        {
            States[ArtText(parent: state, name: "id")] = (ArtField(parent: state, name: "stump").GetBoolean(),
                    ArtField(parent: state, name: "mark").GetBoolean(), ArtNumber(parent: state, name: "rotation"),
                    ArtNumber(parent: state, name: "duration"));
        }
    }

    /// <summary>Records a clearing's extent, trees (trunk, leaves, side of the fall) and tallest node top.</summary>
    private void AddClearing(JsonElement row)
    {
        string id = ArtText(parent: row, name: "id");
        ImmutableArray<CampArtTree>.Builder trees = ImmutableArray.CreateBuilder<CampArtTree>();
        double[] middles = [.. ArtField(parent: row, name: "trees").EnumerateArray()
                .Select(selector: tree => ArtField(parent: tree, name: "offset"))
                .Select(selector: offset => offset.ValueKind is JsonValueKind.Array && offset.GetArrayLength() == 2
                        && offset[0].TryGetDouble(value: out double middle) ? middle
                        : throw Fail(code: ArtCode, detail: id))];
        int top = 0;
        for (int index = 0; index < middles.Length; index++)
        {
            string suffix = "." + index.ToString(provider: CultureInfo.InvariantCulture);
            string trunk = id + ".trunk" + suffix;
            string leaves = id + ".leaves" + suffix;
            trees.Add(item: new CampArtTree(trunk: trunk, leaves: leaves, fallsLeft: middles[index]
                    < middles.Average()));
            foreach (string node in new[] { trunk, leaves })
            {
                top = Nodes.TryGetValue(key: node, value: out CampMapNode? found) ? Math.Max(val1: top, val2: -found.Y)
                        : throw Fail(code: ArtCode, detail: node);
            }
        }

        Clearings[id] = new CampMapClearing(extent: (long)(ArtNumber(parent: row, name: "extent") * 1000),
                trees: trees.ToImmutable(), top: top);
    }

    private void ReadCorpses(JsonElement root)
    {
        foreach (JsonProperty endpoint in ArtField(parent: root, name: "endpoints").EnumerateObject())
        {
            Endpoints[endpoint.Name] = endpoint.Value.GetString() ?? throw Fail(code: ArtCode,
                    detail: endpoint.Name);
        }

        Living["rabbit"] = "common.r.9243";
        Living["deer"] = "common.r.9140";
        foreach (JsonElement clip in ArtField(parent: root, name: "wildlifeClips").EnumerateArray())
        {
            string name = ArtText(parent: clip, name: "name");
            string? species = name switch
            {
                "bunny_walk" => "rabbit",
                "deer_run" => "deer",
                _ => null,
            };
            if (species is not null)
            {
                Clips[species] = new CampWildlifeClip(name: name, seconds: ArtNumber(parent: clip, name: "stop"),
                        frames: [.. ArtField(parent: clip, name: "layers")[0].GetProperty(propertyName: "keys")
                                .EnumerateArray().Select(selector: key => (ArtNumber(parent: key, name: "time"),
                                        ArtText(parent: key, name: "sprite")))]);
            }
        }
    }

    private void ReadWork(JsonElement root)
    {
        ReadRects(pack: Work, root: root, rows: "components", identity: "key");
        foreach (JsonElement component in ArtField(parent: root, name: "components").EnumerateArray())
        {
            Pivots[ArtText(parent: component, name: "key")] = ArtPair(value: ArtField(parent: component,
                    name: "pivot"), detail: "pivot");
        }

        foreach (JsonElement action in ArtField(parent: root, name: "actions").EnumerateArray())
        {
            string id = ArtText(parent: action, name: "id");
            JsonElement tool = ArtField(parent: action, name: "tool");
            WorkClips[id] = new CampWorkClip(seconds: ArtNumber(parent: action, name: "duration"),
                    tool: tool.ValueKind is JsonValueKind.String ? tool.GetString() : null,
                    samples: [.. ArtField(parent: action, name: "samples").EnumerateArray().Select(
                            selector: sample => (ArtText(parent: sample, name: "pose"),
                                    ArtNumber(parent: sample, name: "duration"),
                                    ArtNumber(parent: sample, name: "angle")))]);
        }
    }

    private void ReadStructures(JsonElement root)
    {
        foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
        {
            JsonElement collision = ArtField(parent: tier, name: "collision");
            if (!collision.TryGetProperty(propertyName: "rect", value: out JsonElement rect))
            {
                continue;
            }

            string id = ArtText(parent: tier, name: "structureId");
            int x = ArtInteger(value: rect[0], detail: id);
            int y = ArtInteger(value: rect[1], detail: id);
            Anchors[id] = (x + (ArtInteger(value: rect[2], detail: id) / 2),
                    y + ArtInteger(value: rect[3], detail: id));
        }
    }

    /// <summary>
    /// Reads every tower tier's guard sockets and firing interval, and the platform the main-building archers stand
    /// on: the mainAttachments attackProfileTier and the y of that tower tier's first socket (Core's GuardGeometry
    /// MainMounts uses the same platform and socket). A missing tier or socket throws CAMP_CUE_ART.
    /// </summary>
    private void ReadTowers(JsonElement root)
    {
        int platform = ArtInteger(value: ArtField(parent: ArtField(parent: root, name: "mainAttachments"),
                name: "attackProfileTier"), detail: "attackProfileTier");
        string structure = "tower-" + platform.ToString(provider: CultureInfo.InvariantCulture);
        foreach (JsonElement profile in ArtField(parent: root, name: "profiles").EnumerateArray())
        {
            _model.GuardIntervals[ArtInteger(value: ArtField(parent: profile, name: "tier"), detail: "tier")] =
                    (long)(ArtNumber(parent: profile, name: "intervalSeconds") * 1000);
        }

        int? first = null;
        foreach (JsonElement tier in ArtField(parent: ArtField(parent: root, name: "resources"), name: "sockets")
                .EnumerateArray())
        {
            string id = ArtText(parent: tier, name: "structureId");
            foreach (JsonElement socket in ArtField(parent: tier, name: "sockets").EnumerateArray())
            {
                (int x, int y) = ArtPair(value: ArtField(parent: socket, name: "position"), detail: id);
                Sockets[(id, ArtText(parent: socket, name: "id"))] = (x, y,
                        ArtInteger(value: ArtField(parent: socket, name: "facing"), detail: id));
                if (first is null && StringComparer.Ordinal.Equals(x: id, y: structure))
                {
                    first = y;
                }
            }
        }

        _model.MainPlatformTier = platform;
        _model.MainPlatformSocketY = first ?? throw Fail(code: ArtCode, detail: structure);
    }

    private void ReadAssemblies(JsonElement root)
    {
        _portalRuinClip = ArtText(parent: ArtField(parent: root, name: "clips"), name: "destroying");
    }

    /// <summary>
    /// Reads the main building's work reach (inventory.json mainBuildingUnits) and the local range (npcUnits), which
    /// is the work reach of a structure that no document authors, both in subunits.
    /// </summary>
    private void ReadInventory(JsonElement root)
    {
        JsonElement ranges = ArtField(parent: root, name: "ranges");
        _model.MainReach = ArtReach(parent: ranges, name: "mainBuildingUnits", owner: "ranges");
        _model.LocalReach = ArtReach(parent: ranges, name: "npcUnits", owner: "ranges");
    }

    private void ReadPortalClips(JsonElement root)
    {
        _ = ArtField(parent: root, name: "portalClips").EnumerateArray().Single(predicate: clip =>
                StringComparer.Ordinal.Equals(x: ArtText(parent: clip, name: "name"),
                        y: "portal_permanent_destroy"));
    }

    /// <summary>
    /// Reads the common resources' rects and registrations, and resolves the destroying portal clip's final
    /// sprite from common.json clips.
    /// </summary>
    private void ReadCommon(JsonElement root)
    {
        ReadRects(pack: Common, root: root, rows: "resources", identity: "id");
        foreach (JsonElement resource in ArtField(parent: root, name: "resources").EnumerateArray())
        {
            if (!resource.TryGetProperty(propertyName: "registration", value: out JsonElement registration)
                    || !registration.TryGetProperty(propertyName: "offsetTopLeftExact",
                            value: out JsonElement offset))
            {
                continue;
            }

            double logical = ArtNumber(parent: ArtField(parent: registration, name: "logicalRect"),
                    name: "height");
            Registrations[ArtText(parent: resource, name: "id")] = (offset[0].GetDouble(),
                    offset[1].GetDouble() - logical);
        }

        if (_portalRuinClip is { } clip)
        {
            JsonElement row = ArtField(parent: root, name: "clips").EnumerateArray().FirstOrDefault(
                    predicate: item => item.TryGetProperty(propertyName: "id", value: out JsonElement id)
                            && StringComparer.Ordinal.Equals(x: id.GetString(), y: clip));
            _model.PortalRuin = row.ValueKind is JsonValueKind.Object ? ArtText(parent: ArtField(parent: row,
                    name: "layers")[0], name: "endpoint") : throw Fail(code: ArtCode, detail: clip);
        }
    }

    private void AddTier(string kind, int tier, Dictionary<string, string> states)
    {
        if (tier is < 1 or > 3 || !Tiers.TryAdd(key: (kind, tier), value: states))
        {
            throw Fail(code: ArtCode, detail: kind + "-" + tier.ToString(provider: CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Reads one parsed art document.</summary>
    private delegate void Reader(JsonElement root);
}
