using System;
using System.Collections.Generic;
using static KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>The catalog's presentation-only memory: falling clearings, moving animals and seen arrows.</summary>
internal sealed class CampArtMemory
{
    internal Dictionary<string, (decimal X, long? Moved)> Animals { get; } = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// Remembers each clearing's last observed state in this instance only: true exactly when an ordered,
    /// uncleared clearing is now seen Completed. A first observation is never falling.
    /// </summary>
    internal bool Falling(CampCueSite site)
    {
        bool ordered = _ordered.TryGetValue(key: site.Id, value: out bool before) && before;
        _ordered[site.Id] = site.State is not "Completed" && site.Order is not null;
        return ordered && site.State is "Completed";
    }

    /// <summary>
    /// Starts a release once per new Arrows ID first seen within 2 000 subunits of the post's release point, both
    /// across and in height above the ground, so a shot from below the post starts none; known IDs start none. The
    /// seen set is bounded by <see cref="FoundationCampCueState.HandledLimit"/>.
    /// </summary>
    internal bool Released(CampGuardPost post, IEnumerable<(long Id, decimal X, decimal Height)> arrows)
    {
        bool released = false;
        foreach ((long id, decimal x, decimal height) in arrows)
        {
            if (!_arrows.Add(item: (post.Slot, id)))
            {
                continue;
            }

            _arrowOrder.Enqueue(item: (post.Slot, id));
            while (_arrowOrder.Count > FoundationCampCueState.HandledLimit)
            {
                _ = _arrows.Remove(item: _arrowOrder.Dequeue());
            }

            released |= Math.Abs(value: x - post.X) <= ReleaseSubunits
                    && Math.Abs(value: height - post.ReleaseSubunits) <= ReleaseSubunits;
        }

        return released;
    }

    internal static void Bound<T>(Dictionary<string, T> memory)
    {
        if (memory.Count > FoundationCampCueState.HandledLimit)
        {
            memory.Clear();
        }
    }

    private readonly Dictionary<string, bool> _ordered = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<(string Slot, long Id)> _arrows = [];
    private readonly Queue<(string Slot, long Id)> _arrowOrder = new();
}
