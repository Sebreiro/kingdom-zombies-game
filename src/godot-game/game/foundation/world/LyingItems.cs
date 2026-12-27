using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Follows the items that lie in the piles of the public world. The host tells only what lies there now, so an item
/// that was not there in the state before has just been dropped, and the picture lets it fall. The first state of a run
/// shows everything at rest, because a player who has just joined did not see it fall.
/// </summary>
internal sealed class LyingItems
{
    /// <summary>Gets everything that lies on the ground now.</summary>
    internal IReadOnlyCollection<LyingItem> Current => _items.Values;

    /// <summary>Takes a state of the world. A clock that goes back belongs to another run.</summary>
    internal void Follow(JsonElement world, long elapsed)
    {
        if (elapsed < _elapsed)
        {
            _items.Clear();
            _carcasses.Clear();
            _started = false;
        }

        _elapsed = elapsed;
        var there = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in world.GetProperty(propertyName: "Loot").EnumerateArray().Where(predicate: row =>
                row.GetProperty(propertyName: "Items").GetArrayLength() > 0))
        {
            Pile(row: row, there: there);
        }

        foreach (string key in _items.Keys.Where(predicate: key => !there.Contains(item: key)).ToArray())
        {
            _ = _items.Remove(key: key);
        }

        _started = true;
    }

    private const string CarcassPrefix = "carcass.";

    private readonly Dictionary<string, LyingItem> _items = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// What each dead animal had in its pile when it was first seen. The drawing of the animal stands for it, so it
    /// does not lie there a second time.
    /// </summary>
    private readonly Dictionary<string, HashSet<string>> _carcasses = new(comparer: StringComparer.Ordinal);
    private bool _started;
    private long _elapsed;

    /// <summary>Adds the new items of a pile and notes the keys of all that lie in it.</summary>
    private void Pile(JsonElement row, HashSet<string> there)
    {
        string pile = row.GetProperty(propertyName: "Id").GetString() ?? "";
        (double x, double y) at = (row.GetProperty(propertyName: "X").GetDouble(),
                row.GetProperty(propertyName: "Y").GetDouble());
        LyingItem[] lying = [.. row.GetProperty(propertyName: "Items").EnumerateArray()
                .Select(selector: kind => kind.GetString() ?? "").GroupBy(keySelector: kind => kind,
                        comparer: StringComparer.Ordinal).SelectMany(selector: kinds => kinds.Select(
                                selector: (kind, ordinal) => new LyingItem
                                {
                                    Key = FormattableString.Invariant(formattable: $"{pile}/{kind}/{ordinal}"),
                                    Definition = kind,
                                    At = at,
                                    DroppedAt = _started ? _elapsed : null,
                                }))];
        if (pile.StartsWith(value: CarcassPrefix, comparisonType: StringComparison.Ordinal))
        {
            if (!_carcasses.TryGetValue(key: pile, value: out HashSet<string>? inside))
            {
                inside = lying.Select(selector: item => item.Key).ToHashSet(comparer: StringComparer.Ordinal);
                _carcasses.Add(key: pile, value: inside);
            }

            lying = [.. lying.Where(predicate: item => !inside.Contains(item: item.Key))];
        }

        foreach (LyingItem item in lying)
        {
            _ = there.Add(item: item.Key);
            _ = _items.TryAdd(key: item.Key, value: item);
        }
    }
}
