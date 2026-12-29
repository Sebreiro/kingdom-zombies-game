using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// Reads <c>content/world/ground.json</c> strictly. A wrong document throws an InvalidDataException that starts with
/// WORLD_GROUND and names the wrong field.
/// </summary>
internal static class GroundReader
{
    /// <summary>The path of the document inside the game.</summary>
    internal const string DocumentPath = "content/world/ground.json";

    internal const int MaximumBytes = 1_048_576;

    /// <summary>
    /// Reads the document and lays the pictures out. Every picture must lie on the sheet in the size of its table, the
    /// stretches must cover the map from edge to edge, and every two that meet need a joint.
    /// </summary>
    internal static GroundMap Parse(ReadOnlySpan<byte> bytes)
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
            return Map(root: document.RootElement);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: Code + " " + error.Message, innerException: error);
        }
    }

    private const string Code = "WORLD_GROUND";
    private const string ResourcePrefix = "res://";
    private const int MaximumExtent = 16384;
    private const int MapEdge = (int)(FoundationSpectator.TravelLimitSubunits / 1000);

    private static GroundMap Map(JsonElement root)
    {
        if (Text(parent: root, name: "id") is not "world-ground")
        {
            throw Wrong(field: "id");
        }

        _ = Whole(parent: root, name: "schemaVersion", lowest: 1, highest: 1);
        _ = Whole(parent: root, name: "version", lowest: 1, highest: 1);
        _ = Whole(parent: root, name: "pixelsPerUnit", lowest: GroundLayout.SheetPixelsPerUnit,
                highest: GroundLayout.SheetPixelsPerUnit);
        JsonElement atlas = Field(parent: root, name: "atlas");
        string path = Text(parent: atlas, name: "path");
        if (!path.StartsWith(value: "assets/", comparisonType: StringComparison.Ordinal)
                || !path.EndsWith(value: ".svg", comparisonType: StringComparison.Ordinal)
                || path.Contains(value: "..", comparisonType: StringComparison.Ordinal))
        {
            throw Wrong(field: "atlas.path");
        }

        (int width, int height) sheet = (Whole(parent: atlas, name: "width", lowest: 1, highest: MaximumExtent),
                Whole(parent: atlas, name: "height", lowest: 1, highest: MaximumExtent));
        GroundTile tile = Tile(table: Field(parent: root, name: "tile"));
        Dictionary<string, GroundKind> kinds = Kinds(root: root, tile: tile, sheet: sheet);
        Dictionary<(string Left, string Right), Rect> joints = Joints(root: root, tile: tile, sheet: sheet,
                kinds: kinds);
        ImmutableArray<GroundStretch> stretches = Stretches(root: root, tile: tile, kinds: kinds, joints: joints);
        return new GroundMap
        {
            Atlas = ResourcePrefix + path,
            Deep = Colour(parent: root, name: "deep"),
            Stretches = stretches,
            Pieces = GroundLayout.Pieces(tile: tile, stretches: stretches, joints: joints),
            Margins = GroundLayout.Margins(tile: tile, stretches: stretches),
        };
    }

    private static GroundTile Tile(JsonElement table)
    {
        var tile = new GroundTile
        {
            Width = Whole(parent: table, name: "width", lowest: 1, highest: MaximumExtent),
            Above = Whole(parent: table, name: "above", lowest: 0, highest: MaximumExtent),
            Below = Whole(parent: table, name: "below", lowest: 1, highest: MaximumExtent),
            Joint = Whole(parent: table, name: "joint", lowest: 2, highest: MaximumExtent),
        };
        return tile.Joint % 2 == 0 ? tile : throw Wrong(field: "joint");
    }

    private static Dictionary<string, GroundKind> Kinds(JsonElement root, GroundTile tile,
            (int width, int height) sheet)
    {
        var kinds = new Dictionary<string, GroundKind>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in List(parent: root, name: "kinds"))
        {
            var kind = new GroundKind
            {
                Id = Text(parent: row, name: "id"),
                Step = Text(parent: row, name: "step"),
                Tiles = [.. List(parent: row, name: "tiles").Select(selector: box => Box(value: box, name: "tiles",
                        width: tile.Width, height: tile.Height, sheet: sheet))],
            };
            if (kind.Tiles.Length != GroundLayout.Variants)
            {
                throw Wrong(field: "tiles");
            }

            if (!kinds.TryAdd(key: kind.Id, value: kind))
            {
                throw Wrong(field: "kinds." + kind.Id);
            }
        }

        return kinds;
    }

    private static Dictionary<(string Left, string Right), Rect> Joints(JsonElement root, GroundTile tile,
            (int width, int height) sheet, Dictionary<string, GroundKind> kinds)
    {
        var joints = new Dictionary<(string Left, string Right), Rect>();
        foreach (JsonElement row in List(parent: root, name: "joints"))
        {
            (string left, string right) = (Text(parent: row, name: "left"), Text(parent: row, name: "right"));
            Rect box = Box(value: Field(parent: row, name: "atlasRect"), name: "atlasRect", width: tile.Joint,
                    height: tile.Height, sheet: sheet);
            if (!kinds.ContainsKey(key: left) || !kinds.ContainsKey(key: right)
                    || !joints.TryAdd(key: (left, right), value: box))
            {
                throw Wrong(field: "joints." + left + "." + right);
            }
        }

        return joints;
    }

    /// <summary>
    /// Reads the stretches. Each begins where the one before ends and is wide enough for the halves of two joints.
    /// </summary>
    private static ImmutableArray<GroundStretch> Stretches(JsonElement root, GroundTile tile,
            Dictionary<string, GroundKind> kinds, Dictionary<(string Left, string Right), Rect> joints)
    {
        if (!List(parent: root, name: "edges").Select(selector: edge => Number(value: edge, name: "edges"))
                .SequenceEqual(second: [-MapEdge, MapEdge]))
        {
            throw Wrong(field: "edges");
        }

        ImmutableArray<GroundStretch>.Builder stretches = ImmutableArray.CreateBuilder<GroundStretch>();
        int next = -MapEdge;
        foreach (JsonElement row in List(parent: root, name: "stretches"))
        {
            string kind = Text(parent: row, name: "kind");
            var stretch = new GroundStretch
            {
                From = Whole(parent: row, name: "from", lowest: next, highest: next),
                To = Whole(parent: row, name: "to", lowest: -MapEdge, highest: MapEdge),
                Kind = kinds.GetValueOrDefault(key: kind) ?? throw Wrong(field: "stretches." + kind),
            };
            if ((stretch.To - stretch.From) * GroundLayout.SheetPixelsPerUnit < tile.Joint)
            {
                throw Wrong(field: "to");
            }

            if (stretches.Count > 0 && !joints.ContainsKey(key: (stretches[^1].Kind.Id, kind)))
            {
                throw Wrong(field: "joints." + stretches[^1].Kind.Id + "." + kind);
            }

            stretches.Add(item: stretch);
            next = stretch.To;
        }

        return next == MapEdge ? stretches.ToImmutable() : throw Wrong(field: "stretches");
    }

    /// <summary>Reads a rectangle that has the given size and lies on the sheet.</summary>
    private static Rect Box(JsonElement value, string name, int width, int height, (int width, int height) sheet)
    {
        if (value.ValueKind is not JsonValueKind.Array || value.GetArrayLength() != 4)
        {
            throw Wrong(field: name);
        }

        var box = new Rect(x: Number(value: value[0], name: name), y: Number(value: value[1], name: name),
                width: Number(value: value[2], name: name), height: Number(value: value[3], name: name));
        return box.X >= 0 && box.Y >= 0 && box.Width == width && box.Height == height
                && box.X <= sheet.width - width && box.Y <= sheet.height - height ? box : throw Wrong(field: name);
    }

    /// <summary>Reads a colour of six hexadecimal digits after a number sign.</summary>
    private static string Colour(JsonElement parent, string name)
    {
        string text = Text(parent: parent, name: name);
        return text.Length == 7 && text[0] == '#' && text.Skip(count: 1).All(predicate: char.IsAsciiHexDigit) ? text
                : throw Wrong(field: name);
    }

    private static JsonElement Field(JsonElement parent, string name)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Wrong(field: name);
    }

    private static string Text(JsonElement parent, string name)
    {
        JsonElement value = Field(parent: parent, name: name);
        return value.ValueKind is JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text
                : throw Wrong(field: name);
    }

    private static JsonElement.ArrayEnumerator List(JsonElement parent, string name)
    {
        JsonElement list = Field(parent: parent, name: name);
        return list.ValueKind is JsonValueKind.Array ? list.EnumerateArray() : throw Wrong(field: name);
    }

    private static int Number(JsonElement value, string name)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out int number) ? number
                : throw Wrong(field: name);
    }

    private static int Whole(JsonElement parent, string name, int lowest, int highest)
    {
        int number = Number(value: Field(parent: parent, name: name), name: name);
        return number >= lowest && number <= highest ? number : throw Wrong(field: name);
    }

    private static InvalidDataException Wrong(string field)
    {
        return new InvalidDataException(message: Code + " " + field);
    }
}
