using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using static KingdomZombies.Foundation.Camp.Cues.CampArtJson;
using Frames = System.Collections.Immutable.ImmutableArray<string>;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using States = System.Collections.Generic.IReadOnlyDictionary<string, string>;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Reads the pack camp-buildings.json strictly and, from buildings.json, the presentation block and the work reach
/// of each building site. A wrong document throws an InvalidDataException that starts with CAMP_CUE_ART and names
/// the pack and the wrong field.
/// </summary>
internal static class CampBuildingReader
{
    /// <summary>
    /// Reads the two times of the presentation block of buildings.json, for a caller that draws nothing: the time of
    /// one saw cycle and the time between two workshop sounds, both in whole milliseconds of the world clock Elapsed
    /// and both above 0.
    /// </summary>
    internal static (long SawCycleMilliseconds, long WorkshopSoundMilliseconds) Presentation(
            ReadOnlySpan<byte> buildings)
    {
        return Load(bytes: buildings, read: static root =>
        {
            JsonElement block = ArtField(parent: root, name: "presentation");
            return (Time(block: block, name: "sawCycleMilliseconds"),
                    Time(block: block, name: "workshopSoundMilliseconds"));
        });
    }

    /// <summary>
    /// Reads the pack and the presentation block into a <see cref="CampBuildingArt"/>. Every table is checked first:
    /// the header, the pixel density against the drawn scale of the pack, the sheet path and size, every part once
    /// and inside the sheet, and every key a level, a marker or a working list names. Only then the rectangles and
    /// the sheet path are added to the model under the pack id. A model that already holds the pack is refused.
    /// The work reach of each building site (<see cref="Reaches"/>) is added to the reaches of the model too, so
    /// the client finds a worker in reach of a building site by the same number as the host. A site ID that the
    /// model already has a reach for is refused: a wall or a tower of the map owns it.
    /// </summary>
    internal static CampBuildingArt Parse(ReadOnlySpan<byte> pack, ReadOnlySpan<byte> buildings, CampArtModel model)
    {
        (long saw, long workshop) = Presentation(buildings: buildings);
        Dictionary<string, long> reaches = Load(bytes: buildings, read: Reaches);
        Tables tables = Load(bytes: pack, read: Document);
        if (model.Atlases.ContainsKey(key: CampBuildingArt.Pack))
        {
            throw Wrong(field: "id");
        }

        foreach (string id in reaches.Keys)
        {
            if (model.StructureReaches.ContainsKey(key: id))
            {
                throw Wrong(field: "sites." + id);
            }
        }

        foreach ((string key, Rect rect) in tables.Rects)
        {
            model.Rects.Add(key: (CampBuildingArt.Pack, key), value: rect);
        }

        foreach ((string id, long reach) in reaches)
        {
            model.StructureReaches.Add(key: id, value: reach);
        }

        model.Atlases.Add(key: CampBuildingArt.Pack, value: ResourcePrefix + tables.Path);
        return new CampBuildingArt
        {
            SawCycleMilliseconds = saw,
            WorkshopSoundMilliseconds = workshop,
            Model = model,
            Levels = tables.Levels,
            WorkingFrames = tables.Working,
            Markers = tables.Markers,
            Anchors = tables.Anchors,
        };
    }

    private const int MaximumBytes = 2_097_152;
    private const int MaximumExtent = 16384;
    private const string ResourcePrefix = "res://";
    private const string Named = CampArtCatalog.ArtCode + " " + CampBuildingArt.Pack + " ";
    private static readonly ImmutableArray<string> _states = ["intact", "damage-light", "damage-heavy", "destroyed"];

    private static T Load<T>(ReadOnlySpan<byte> bytes, Read<T> read)
    {
        if (bytes.IsEmpty || bytes.Length > MaximumBytes)
        {
            throw Wrong(field: "size");
        }

        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes.ToArray(), options: new JsonDocumentOptions
            {
                AllowDuplicateProperties = false,
                MaxDepth = 64,
            });
            return read(root: document.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or FormatException or IndexOutOfRangeException)
        {
            throw new InvalidDataException(message: Named + error.Message, innerException: error);
        }
        catch (InvalidDataException error) when (!error.Message.StartsWith(value: Named,
                comparisonType: StringComparison.Ordinal))
        {
            string field = error.Message.StartsWith(value: CampArtCatalog.ArtCode,
                    comparisonType: StringComparison.Ordinal)
                    ? error.Message[CampArtCatalog.ArtCode.Length..].TrimStart() : error.Message;
            throw new InvalidDataException(message: Named + field, innerException: error);
        }
    }

    /// <summary>
    /// Reads the work reach of each site of buildings.json in subunits, by site ID: the interactionRadius, a whole
    /// number of units from 1 to 1000 as the host reads it. The host counts a worker within this distance of the
    /// site (RunCampSites.ReachSubunits). A site listed twice is refused. A refusal names the site, like
    /// <c>sites.right.sawmill.1.interactionRadius</c>; only buildings.json has sites, the pack has none.
    /// </summary>
    private static Dictionary<string, long> Reaches(JsonElement root)
    {
        var reaches = new Dictionary<string, long>(comparer: StringComparer.Ordinal);
        foreach (JsonElement site in List(parent: root, name: "sites"))
        {
            string id = ArtText(parent: site, name: "id");
            string owner = "sites." + id;
            if (!reaches.TryAdd(key: id, value: ArtReach(parent: site, name: "interactionRadius", owner: owner)))
            {
                throw Wrong(field: owner);
            }
        }

        return reaches;
    }

    private static Tables Document(JsonElement root)
    {
        if (ArtText(parent: root, name: "id") is not CampBuildingArt.Pack)
        {
            throw Wrong(field: "id");
        }

        _ = Whole(parent: root, name: "schemaVersion", lowest: 1, highest: 1);
        _ = Whole(parent: root, name: "version", lowest: 1, highest: 1);
        double drawn = Whole(parent: root, name: "pixelsPerUnit", lowest: 1, highest: MaximumExtent)
                * CampArtScale.Pixels(factor: CampArtScale.Of(pack: CampBuildingArt.Pack, key: ""));
        if (Math.Abs(value: drawn - FoundationSpectator.PixelsPerUnit) > 0.0001)
        {
            throw Wrong(field: "pixelsPerUnit");
        }

        JsonElement atlas = ArtField(parent: root, name: "atlas");
        string path = ArtText(parent: atlas, name: "path");
        if (!path.StartsWith(value: "assets/", comparisonType: StringComparison.Ordinal)
                || !path.EndsWith(value: ".svg", comparisonType: StringComparison.Ordinal)
                || path.Contains(value: "..", comparisonType: StringComparison.Ordinal))
        {
            throw Wrong(field: "atlas.path");
        }

        var tables = new Tables(path: path);
        int width = Whole(parent: atlas, name: "width", lowest: 1, highest: MaximumExtent);
        int height = Whole(parent: atlas, name: "height", lowest: 1, highest: MaximumExtent);
        Parts(root: root, tables: tables, width: width, height: height);
        Levels(root: root, tables: tables);
        foreach (JsonElement marker in List(parent: root, name: "markers"))
        {
            if (!tables.Markers.TryAdd(key: ArtText(parent: marker, name: "kind"),
                    value: Part(tables: tables, key: ArtText(parent: marker, name: "part"))))
            {
                throw Wrong(field: "markers");
            }
        }

        return tables;
    }

    private static void Parts(JsonElement root, Tables tables, int width, int height)
    {
        foreach (JsonElement part in List(parent: root, name: "parts"))
        {
            string key = ArtText(parent: part, name: "key");
            JsonElement box = ArtField(parent: part, name: "atlasRect");
            if (box.ValueKind is not JsonValueKind.Array || box.GetArrayLength() != 4)
            {
                throw Wrong(field: key);
            }

            var rect = new Rect(x: ArtInteger(value: box[0], detail: key), y: ArtInteger(value: box[1], detail: key),
                    width: ArtInteger(value: box[2], detail: key), height: ArtInteger(value: box[3], detail: key));
            if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X > width - rect.Width
                    || rect.Y > height - rect.Height || !tables.Rects.TryAdd(key: key, value: rect))
            {
                throw Wrong(field: key);
            }

            tables.Anchors.Add(key: key, value: ArtPair(value: ArtField(parent: part, name: "anchor"), detail: key));
        }
    }

    private static void Levels(JsonElement root, Tables tables)
    {
        foreach (JsonElement tier in List(parent: root, name: "tiers"))
        {
            (string Kind, int Level) level = (ArtText(parent: tier, name: "kind"),
                    Whole(parent: tier, name: "tier", lowest: 1, highest: MaximumExtent));
            JsonElement states = ArtField(parent: tier, name: "states");
            var keys = new Dictionary<string, string>(comparer: StringComparer.Ordinal)
            {
                ["frame"] = Part(tables: tables, key: ArtText(parent: tier, name: "frame")),
                ["frame-damaged"] = Part(tables: tables, key: ArtText(parent: tier, name: "damagedFrame")),
            };
            foreach (string state in _states)
            {
                keys.Add(key: state, value: Part(tables: tables, key: ArtText(parent: states, name: state)));
            }

            Frames.Builder working = ImmutableArray.CreateBuilder<string>();
            foreach (JsonElement frame in List(parent: tier, name: "working"))
            {
                working.Add(item: Part(tables: tables, key: frame.ValueKind is JsonValueKind.String
                        ? frame.GetString() ?? "" : throw Wrong(field: "working")));
            }

            if (!tables.Levels.TryAdd(key: level, value: keys))
            {
                throw Wrong(field: "tiers");
            }

            tables.Working.Add(key: level, value: working.ToImmutable());
        }
    }

    /// <summary>Gets a key back when the pack has a part with it: a level or a marker may name parts only.</summary>
    private static string Part(Tables tables, string key)
    {
        return tables.Rects.ContainsKey(key: key) ? key : throw Wrong(field: key);
    }

    private static JsonElement.ArrayEnumerator List(JsonElement parent, string name)
    {
        JsonElement list = ArtField(parent: parent, name: name);
        return list.ValueKind is JsonValueKind.Array ? list.EnumerateArray() : throw Wrong(field: name);
    }

    private static int Whole(JsonElement parent, string name, int lowest, int highest)
    {
        int number = ArtInteger(value: ArtField(parent: parent, name: name), detail: name);
        return number >= lowest && number <= highest ? number : throw Wrong(field: name);
    }

    private static long Time(JsonElement block, string name)
    {
        JsonElement value = ArtField(parent: block, name: name);
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long time) && time > 0 ? time
                : throw Wrong(field: name);
    }

    private static InvalidDataException Wrong(string field)
    {
        return new InvalidDataException(message: Named + field);
    }

    private delegate T Read<out T>(JsonElement root);

    /// <summary>The tables of one pack, filled before anything is added to the model.</summary>
    private sealed class Tables
    {
        internal Tables(string path)
        {
            Path = path;
        }

        internal string Path { get; }
        internal Dictionary<string, Rect> Rects { get; } = new(comparer: StringComparer.Ordinal);
        internal Dictionary<string, (int X, int Y)> Anchors { get; } = new(comparer: StringComparer.Ordinal);
        internal Dictionary<(string Kind, int Level), States> Levels { get; } = [];
        internal Dictionary<(string Kind, int Level), Frames> Working { get; } = [];
        internal Dictionary<string, string> Markers { get; } = new(comparer: StringComparer.Ordinal);
    }
}
