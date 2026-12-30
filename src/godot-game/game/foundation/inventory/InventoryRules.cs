using System;
using System.Collections.Frozen;
using System.IO;
using System.Text.Json;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Reads what the rule files say about the items: their names and their numbers.</summary>
internal static class InventoryRules
{
    /// <summary>Reads the numbers of the items: the damage, the stamina cost, the armor and the food.</summary>
    internal static InventoryItemFacts Facts(RuleSource rules)
    {
        return InventoryItemFacts.Read(combat: Read(rules: rules, path: "content/config/combat.json"),
                food: Read(rules: rules, path: "content/config/food-wildlife.json"));
    }

    /// <summary>Reads the name of each item.</summary>
    internal static FrozenDictionary<string, string> Names(RuleSource rules)
    {
        return Read(rules: rules, path: "content/config/items.json").GetProperty(propertyName: "definitions")
                .EnumerateArray().ToFrozenDictionary(keySelector: item =>
                        item.GetProperty(propertyName: "id").GetString() ?? "", elementSelector: item =>
                                item.GetProperty(propertyName: "name").GetString() ?? "",
                        comparer: StringComparer.Ordinal);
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
