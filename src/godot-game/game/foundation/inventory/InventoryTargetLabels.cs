using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Names the nearby targets for the player: the one camp stash by its kind alone, a survivor with the number of the
/// People tab, a corpse or loot pile with a number in the order this player first saw it. A target keeps its name while
/// the list around it changes, and no two targets of a session share one.
/// </summary>
internal sealed class InventoryTargetLabels
{
    internal InventoryTargetLabels(InventoryTexts texts)
    {
        _texts = texts;
    }

    internal string Label((string kind, string id) target, FoundationRunReadback? readback)
    {
        if (target.kind is "Stash")
        {
            return _texts.Text(id: "inventory.target.stash");
        }

        if (readback is not null && !StringComparer.Ordinal.Equals(x: readback.Roster.SessionId, y: _session))
        {
            _session = readback.Roster.SessionId;
            _numbers.Clear();
        }

        if (!_numbers.TryGetValue(key: target, value: out long number))
        {
            number = Free(kind: target.kind, wanted: target.kind is "Npc"
                    ? Ordinal(id: target.id, world: readback?.World) : null);
            _numbers.Add(key: target, value: number);
        }

        string name = target.kind switch
        {
            "Npc" => _texts.Text(id: "inventory.target.survivor"),
            "Pile" => _texts.Text(id: "inventory.target.pile"),
            _ => _texts.Text(id: "inventory.target.corpse"),
        };
        return _texts.Format(id: "inventory.target.numbered", arguments: [CampCopyArgument.Label(name: "name",
                value: name), CampCopyArgument.Integer(name: "number", value: number)]);
    }

    /// <summary>
    /// Reads the number the People tab shows for a survivor. A new survivor can be in the nearby list before the world
    /// has its row; the number is then read from the end of its id, which holds the same one.
    /// </summary>
    internal static long? Ordinal(string id, JsonElement? world)
    {
        if (world is { ValueKind: JsonValueKind.Object } data && data.TryGetProperty(propertyName: "People",
                value: out JsonElement people) && people.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement row in people.EnumerateArray().Where(predicate: row => StringComparer.Ordinal.Equals(
                    x: row.GetProperty(propertyName: "Id").GetString(), y: id)))
            {
                return row.GetProperty(propertyName: "Ordinal").GetInt64();
            }
        }

        return long.TryParse(s: id.AsSpan(start: id.LastIndexOf(value: '-') + 1), style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture, result: out long number) && number > 0 ? number : null;
    }

    private readonly InventoryTexts _texts;
    private readonly Dictionary<(string kind, string id), long> _numbers = [];
    private string _session = "";

    /// <summary>Gets the wanted number of a kind, or its lowest number that no target has.</summary>
    private long Free(string kind, long? wanted)
    {
        HashSet<long> taken = [.. _numbers.Where(predicate: pair => StringComparer.Ordinal.Equals(x: pair.Key.kind,
                y: kind)).Select(selector: pair => pair.Value)];
        if (wanted is { } own && !taken.Contains(item: own))
        {
            return own;
        }

        long number = 1;
        while (taken.Contains(item: number))
        {
            number++;
        }

        return number;
    }
}
