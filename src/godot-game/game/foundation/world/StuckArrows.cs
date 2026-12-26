using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Remembers the arrows that stick in the ground, in a blocker or in a structure, longer than the host publishes
/// their impacts. Each impact counts once. Arrows that hit a body leave nothing, because the body moves on.
/// </summary>
internal sealed class StuckArrows
{
    /// <summary>The most arrows at a time; the oldest go first.</summary>
    internal const int Capacity = 40;

    /// <summary>Gets the arrows, oldest first.</summary>
    internal IReadOnlyList<StuckArrow> Current => _arrows;

    /// <summary>
    /// Takes the published impacts of a frame. The first frame shows its arrows at rest, because a player who has just
    /// joined did not see them strike. A clock that goes back belongs to another run, which starts without arrows.
    /// </summary>
    internal void Follow(EquipmentProjectionFrame frame, long now)
    {
        if (frame.Elapsed < _elapsed)
        {
            _arrows.Clear();
            _known.Clear();
            _started = false;
        }

        _elapsed = frame.Elapsed;
        _ = _arrows.RemoveAll(match: arrow => arrow.EndsAt <= now);
        foreach (EquipmentProjectionImpact impact in frame.Impacts)
        {
            if (_known.Contains(item: impact.Id) || impact.Type is "Spit"
                    || impact.Kind is not ("Terrain" or "Defense"))
            {
                continue;
            }

            long age = (long)Math.Max(val1: 0, val2: frame.Elapsed - impact.Time);
            _arrows.Add(item: new StuckArrow(impact: impact, endsAt: now + StuckArrow.VisibleMilliseconds - age,
                    strikesAt: _started && age < StuckArrow.QuiverMilliseconds ? now : null));
        }

        _arrows.RemoveRange(index: 0, count: Math.Max(val1: 0, val2: _arrows.Count - Capacity));
        _known.Clear();
        _known.UnionWith(other: frame.Impacts.Select(selector: impact => impact.Id));
        _started = true;
    }

    /// <summary>Lets the arrows go that stick in a structure which no longer stands.</summary>
    internal void Release(JsonElement world)
    {
        if (!_arrows.Exists(match: arrow => arrow.Impact.Kind is "Defense")
                || !world.TryGetProperty(propertyName: "Defenses", value: out JsonElement defenses))
        {
            return;
        }

        var standing = defenses.EnumerateArray().Where(predicate: row => row.GetProperty(propertyName: "Living")
                .GetBoolean()).Select(selector: row => row.GetProperty(propertyName: "Id").GetString())
                .ToHashSet(comparer: StringComparer.Ordinal);
        _ = _arrows.RemoveAll(match: arrow => arrow.Impact.Kind is "Defense"
                && !standing.Contains(item: arrow.Impact.Target));
    }

    private readonly List<StuckArrow> _arrows = [];
    private readonly HashSet<long> _known = [];
    private bool _started;
    private long _elapsed;
}
