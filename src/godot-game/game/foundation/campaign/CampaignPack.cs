using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// A checked picture pack of the campaign views: its fields are there, and every part lies inside the atlas and stands
/// once. The checks need no engine; only the size of the atlas comes from outside.
/// </summary>
internal sealed class CampaignPack
{
    /// <summary>Names the pack of the player shapes and colours, whose parts have an ID in place of a key.</summary>
    internal const string Identities = "player-identities";

    /// <summary>Gets the parsed pack for its shapes, colours and clips.</summary>
    internal JsonElement Root { get; }

    /// <summary>Gets the resource path of the atlas.</summary>
    internal string AtlasPath { get; }

    /// <summary>Gets the row of each part by its key.</summary>
    internal IReadOnlyDictionary<string, JsonElement> Rows => _rows;

    /// <summary>
    /// Reads and checks a pack. Every error is an <see cref="InvalidDataException"/> that names the pack, and the part
    /// if one is wrong.
    /// </summary>
    /// <param name="pack">The name of the pack.</param>
    /// <param name="data">The bytes of its file.</param>
    /// <param name="size">Gives the size of the atlas at a resource path.</param>
    internal static CampaignPack Read(string pack, ReadOnlyMemory<byte> data,
            Func<string, (int width, int height)> size)
    {
        try
        {
            return new CampaignPack(pack: pack, data: data, size: size);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or FormatException or IndexOutOfRangeException)
        {
            throw new InvalidDataException(message: "CAMPAIGN_ART " + pack + " " + error.Message,
                    innerException: error);
        }
    }

    /// <summary>Gets the place of a part in the atlas.</summary>
    internal static InventoryModelRect Region(JsonElement row)
    {
        JsonElement rect = row.GetProperty(propertyName: "atlasRect");
        return new InventoryModelRect(x: rect[index: 0].GetInt32(), y: rect[index: 1].GetInt32(),
                width: rect[index: 2].GetInt32(), height: rect[index: 3].GetInt32());
    }

    private readonly Dictionary<string, JsonElement> _rows = new(comparer: StringComparer.Ordinal);

    private CampaignPack(string pack, ReadOnlyMemory<byte> data, Func<string, (int width, int height)> size)
    {
        using var document = JsonDocument.Parse(utf8Json: data, options: new JsonDocumentOptions
        {
            AllowDuplicateProperties = false,
            MaxDepth = 64,
        });
        Root = document.RootElement.Clone();
        string path = Root.GetProperty(propertyName: "atlas").GetProperty(propertyName: "path").GetString() ?? "";
        AtlasPath = path.StartsWith(value: "res://", comparisonType: StringComparison.Ordinal) ? path : "res://" + path;
        (int width, int height) = size(arg: AtlasPath);
        foreach (JsonElement row in Root.GetProperty(propertyName: "parts").EnumerateArray())
        {
            string key = row.GetProperty(propertyName: pack is Identities ? "id" : "key").GetString() ?? "";
            InventoryModelRect region = Region(row: row);
            if (region.X < 0 || region.Y < 0 || region.Width <= 0 || region.Height <= 0
                    || region.Width > width - region.X || region.Height > height - region.Y
                    || !_rows.TryAdd(key: key, value: row))
            {
                throw new InvalidDataException(message: "CAMPAIGN_ART_PART " + pack + " " + key);
            }
        }
    }
}
