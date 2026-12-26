using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Knows which figure shows which character or body of the drawn state. A character that dies hands its figure to its
/// body, so the body falls out of the character's last pose. Only the drawn state counts: a guest draws a little behind
/// the newest state, and its own character stands there until the drawn state has the body. The caller says how many
/// new figures a frame makes and in which order, and which figures stay.
/// </summary>
internal sealed class AppearanceCast<TFigure>
        where TFigure : class, IDisposable
{
    /// <summary>A figure that goes away is disposed, or given to the retire action if there is one.</summary>
    internal AppearanceCast(Func<EquipmentProjectionSubject, TFigure> create,
            Action<TFigure, EquipmentProjectionSubject> fall, Action<TFigure>? retire = null)
    {
        _create = create;
        _fall = fall;
        _retire = retire ?? (figure => figure.Dispose());
    }

    /// <summary>
    /// Brings the figures in line with a state and makes at most one that is missing, the player's own character first.
    /// </summary>
    internal void Follow(EquipmentProjectionFrame frame, string? own = null)
    {
        Follow(frame: frame, order: frame.Actors.OrderBy(keySelector: subject =>
                StringComparer.Ordinal.Equals(x: subject.Id, y: own) ? 0 : 1).Concat(second: frame.Corpses),
                may: made => made == 0, stays: _ => true);
    }

    /// <summary>
    /// Brings the figures in line with a state: hands over those of the dead, retires the ones that are gone or do not
    /// stay, and makes the missing ones in the given order. Before each one it asks whether a frame that made so many
    /// may make another.
    /// </summary>
    internal void Follow(EquipmentProjectionFrame frame, IEnumerable<EquipmentProjectionSubject> order,
            Func<int, bool> may, Func<EquipmentProjectionSubject, bool> stays)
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

        Retire(figures: _living, shown: frame.Actors, stays: stays);
        Retire(figures: _bodies, shown: frame.Corpses, stays: stays);
        int made = 0;
        foreach (EquipmentProjectionSubject subject in order.Where(predicate: item => Find(subject: item) is null))
        {
            if (!may(arg: made))
            {
                break;
            }

            Figures(subject: subject).Add(key: subject.Id, value: _create(arg: subject));
            made++;
        }
    }

    /// <summary>Gets the figure of a character or a body, or null while it still waits to be made.</summary>
    internal TFigure? Find(EquipmentProjectionSubject subject)
    {
        return Figures(subject: subject).GetValueOrDefault(key: subject.Id);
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
    private readonly Action<TFigure> _retire;
    private readonly Dictionary<string, TFigure> _living = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, TFigure> _bodies = new(comparer: StringComparer.Ordinal);

    private Dictionary<string, TFigure> Figures(EquipmentProjectionSubject subject)
    {
        return subject.DiedAt.HasValue ? _bodies : _living;
    }

    private void Retire(Dictionary<string, TFigure> figures, ImmutableArray<EquipmentProjectionSubject> shown,
            Func<EquipmentProjectionSubject, bool> stays)
    {
        if (figures.Count == 0)
        {
            return;
        }

        var staying = shown.Where(predicate: stays).Select(selector: subject => subject.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        foreach (string id in figures.Keys.Where(predicate: id => !staying.Contains(item: id)).ToArray())
        {
            if (figures.Remove(key: id, value: out TFigure? figure))
            {
                _retire(obj: figure);
            }
        }
    }
}
