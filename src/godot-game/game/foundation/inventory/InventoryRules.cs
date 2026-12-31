using System.IO;
using System.Text.Json;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Reads what the rule files say about the numbers of the items.</summary>
internal static class InventoryRules
{
    /// <summary>Reads the numbers of the items: the damage, the stamina cost, the armor and the food.</summary>
    internal static InventoryItemFacts Facts(RuleSource rules)
    {
        return InventoryItemFacts.Read(combat: Read(rules: rules, path: "content/config/combat.json"),
                food: Read(rules: rules, path: "content/config/food-wildlife.json"));
    }

    /// <summary>Gets the bytes of a document and refuses one that is missing, empty or too large.</summary>
    internal static byte[] Bytes(RuleSource rules, string path)
    {
        return rules.Read(path: path) is { Length: > 0 and <= 1048576 } bytes ? bytes
                : throw new InvalidDataException(message: "INVENTORY_METADATA " + path);
    }

    private static JsonElement Read(RuleSource rules, string path)
    {
        return JsonSerializer.Deserialize<JsonElement>(utf8Json: Bytes(rules: rules, path: path));
    }
}
