using System;
using System.Collections.Frozen;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Knows which items are shields: the items of the shield table of the combat document. The button of a hand that
/// holds one raises it and does not strike.
/// </summary>
internal static class ShieldKinds
{
    /// <summary>
    /// Gets the check that is true for the ID of an item with a row in the shield table. A document without the table
    /// names no shield.
    /// </summary>
    internal static Func<string, bool> Read(JsonElement combat)
    {
        FrozenSet<string> kinds = combat.ValueKind == JsonValueKind.Object
                && combat.TryGetProperty(propertyName: "shields", value: out JsonElement rows)
                && rows.ValueKind == JsonValueKind.Array
                ? rows.EnumerateArray().Select(selector: row => row.GetProperty(propertyName: "itemRef").GetString()
                        ?? "").ToFrozenSet(comparer: StringComparer.Ordinal)
                : [];
        return kinds.Contains;
    }
}
