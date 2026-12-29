using System.IO;
using System.Text.Json;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Reads the packaged documents that say how items look and what they do. The inventory and the items on the ground
/// use the same ones.
/// </summary>
internal static class InventoryDocuments
{
    internal const string Items = "content/config/items.json";
    internal const string Combat = "content/config/combat.json";
    internal const string Food = "content/config/food-wildlife.json";

    /// <summary>Gets the table that says where the icon of each item is on the icon sheet.</summary>
    internal static JsonElement Icons(MainThreadGateway gateway)
    {
        return Read(gateway: gateway, path: "content/animation/fits-a.json").GetProperty(propertyName: "icons");
    }

    /// <summary>Reads a document and refuses one that is missing, empty or too large.</summary>
    internal static JsonElement Read(MainThreadGateway gateway, string path)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + path,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > 1048576)
        {
            throw new InvalidDataException(message: "INVENTORY_METADATA " + path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length)
        {
            throw new InvalidDataException(message: "INVENTORY_METADATA_READ " + path);
        }

        return path is Items or Combat or Food ? JsonSerializer.Deserialize<JsonElement>(utf8Json: bytes)
                : DefinitionReader.Read(bytes: bytes, expectedId: Path.GetFileNameWithoutExtension(path: path));
    }
}
