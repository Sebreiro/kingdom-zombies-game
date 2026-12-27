using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Follows the items that lie in the piles of the public world. The host tells only what lies there now, so an item
/// that was not there in the state before has just been dropped, and the picture lets it fall. The first state of a run
/// shows everything at rest, because a player who has just joined did not see it fall.
/// </summary>
internal sealed class LyingItems
{
    /// <summary>Gets everything that lies on the ground now.</summary>
    internal IEnumerable<LyingItem> Current => _piles.Values.SelectMany(selector: pile => pile.Items);

    /// <summary>
    /// Takes a state of the world and gets whether something is new or gone. A clock that goes back belongs to another
    /// run.
    /// </summary>
    internal bool Follow(JsonElement world, long elapsed)
    {
        bool changed = !_started || elapsed < _elapsed;
        if (changed)
        {
            _piles.Clear();
            _started = false;
        }

        _elapsed = elapsed;
        var there = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in world.GetProperty(propertyName: "Loot").EnumerateArray().Where(predicate: row =>
                row.GetProperty(propertyName: "Items").GetArrayLength() > 0))
        {
            string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
            _ = there.Add(item: id);
            Pile? before = _piles.GetValueOrDefault(key: id);
            if (before is null || !Same(row: row, pile: before))
            {
                _piles[id] = Renew(id: id, row: row, before: before);
                changed = true;
            }
        }

        foreach (string id in _piles.Keys.Where(predicate: id => !there.Contains(item: id)).ToArray())
        {
            _ = _piles.Remove(key: id);
            changed = true;
        }

        _started = true;
        return changed;
    }

    private readonly Dictionary<string, Pile> _piles = new(comparer: StringComparer.Ordinal);
    private bool _started;
    private long _elapsed;

    private static (double x, double y) At(JsonElement row)
    {
        return (row.GetProperty(propertyName: "X").GetDouble(), row.GetProperty(propertyName: "Y").GetDouble());
    }

    /// <summary>
    /// Gets whether a pile is as it was. The host sends its state often, and most piles never change.
    /// </summary>
    private static bool Same(JsonElement row, Pile pile)
    {
        JsonElement items = row.GetProperty(propertyName: "Items");
        if (items.GetArrayLength() != pile.Items.Length || At(row: row) != pile.Items[0].At)
        {
            return false;
        }

        int index = 0;
        foreach (JsonElement kind in items.EnumerateArray())
        {
            if (!kind.ValueEquals(text: pile.Items[index++].Definition))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Gets the items of a pile that has changed. Those that were there stay the same. The state names only the first
    /// items of a large pile, so when it was full before, a new name can be of an item that has long been there, and
    /// it does not fall.
    /// </summary>
    private Pile Renew(string id, JsonElement row, Pile? before)
    {
        (double x, double y) at = At(row: row);
        long? dropped = !_started || before?.Items.Length >= FoundationProtocol.MaximumLyingItems ? null : _elapsed;
        Dictionary<string, LyingItem>? known = before?.Items.ToDictionary(keySelector: item => item.Key,
                comparer: StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(comparer: StringComparer.Ordinal);
        return new Pile(items: [.. row.GetProperty(propertyName: "Items").EnumerateArray().Select(selector: name =>
        {
            string kind = name.GetString() ?? "";
            int ordinal = counts.GetValueOrDefault(key: kind);
            counts[kind] = ordinal + 1;
            string key = FormattableString.Invariant(formattable: $"{id}/{kind}/{ordinal}");
            return known?.GetValueOrDefault(key: key) is { } old && old.At == at ? old : new LyingItem
            {
                Key = key,
                Definition = kind,
                At = at,
                DroppedAt = dropped,
            };
        })]);
    }

    /// <summary>The items of one pile in the order in which the state names them; there is at least one.</summary>
    private sealed class Pile
    {
        internal Pile(LyingItem[] items)
        {
            Items = items;
        }

        internal LyingItem[] Items { get; }
    }
}
