using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Knows which figure shows which character or body of the drawn state. A character that dies hands its figure to its
/// body, so the body falls out of the character's last pose. Only the drawn state counts: a guest draws a little behind
/// the newest state, and its own character stands there until the drawn state has the body. At most one new figure is
/// made in a frame, which leaves a network poll between two of them.
/// </summary>
internal sealed class AppearanceCast<TFigure>
        where TFigure : class, IDisposable
{
    internal AppearanceCast(Func<EquipmentProjectionSubject, TFigure> create,
            Action<TFigure, EquipmentProjectionSubject> fall)
    {
        _create = create;
        _fall = fall;
    }

    /// <summary>
    /// Brings the figures in line with a state: hands over those of the dead, makes one that is missing, and drops the
    /// ones that are gone.
    /// </summary>
    internal void Follow(EquipmentProjectionFrame frame)
    {
        foreach (EquipmentProjectionSubject corpse in frame.Corpses)
        {
            if (corpse.Survivor is { } survivor && !_bodies.ContainsKey(key: corpse.Id)
                    && _living.Remove(key: survivor, value: out TFigure? figure))
            {
                _fall(arg1: figure, arg2: corpse);
                _bodies.Add(key: corpse.Id, value: figure);
            }
        }

        bool made = Keep(figures: _living, shown: frame.Actors, make: true);
        _ = Keep(figures: _bodies, shown: frame.Corpses, make: !made);
    }

    /// <summary>Gets the figure of a character or a body, or null while it still waits to be made.</summary>
    internal TFigure? Find(EquipmentProjectionSubject subject)
    {
        return (subject.DiedAt.HasValue ? _bodies : _living).GetValueOrDefault(key: subject.Id);
    }

    /// <summary>Gets whether every character and body of a state has its figure.</summary>
    internal bool Complete(EquipmentProjectionFrame frame)
    {
        return _living.Count == frame.Actors.Length && _bodies.Count == frame.Corpses.Length;
    }

    internal void Clear()
    {
        foreach (TFigure figure in _living.Values.Concat(second: _bodies.Values))
        {
            figure.Dispose();
        }

        _living.Clear();
        _bodies.Clear();
    }

    private readonly Func<EquipmentProjectionSubject, TFigure> _create;
    private readonly Action<TFigure, EquipmentProjectionSubject> _fall;
    private readonly Dictionary<string, TFigure> _living = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, TFigure> _bodies = new(comparer: StringComparer.Ordinal);

    /// <summary>Gets whether a figure was made.</summary>
    private bool Keep(Dictionary<string, TFigure> figures, ImmutableArray<EquipmentProjectionSubject> shown, bool make)
    {
        EquipmentProjectionSubject? missing = make ? shown.FirstOrDefault(predicate: subject =>
                !figures.ContainsKey(key: subject.Id)) : null;
        if (missing is not null)
        {
            figures.Add(key: missing.Id, value: _create(arg: missing));
        }

        if (figures.Count > 0)
        {
            var present = shown.Select(selector: subject => subject.Id).ToHashSet(comparer: StringComparer.Ordinal);
            foreach (string id in figures.Keys.Where(predicate: id => !present.Contains(item: id)).ToArray())
            {
                figures[id].Dispose();
                _ = figures.Remove(key: id);
            }
        }

        return missing is not null;
    }
}
