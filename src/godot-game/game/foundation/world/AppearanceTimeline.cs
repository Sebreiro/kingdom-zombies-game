using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Chooses the moment that a guest draws. A host has a new state for every rendered frame, but a guest gets none, one
/// or two of them in a frame, and a large world comes in parts over several frames, so drawing the newest state makes
/// everything stutter. The timeline runs on the guest's own clock, stays just far enough behind the host that a later
/// state is there as a rule, and places the characters, bodies and arrows between the two states around its moment.
/// Everything that is not a place comes from the state before that moment. It never shows a time that no state has
/// reached and never goes back.
/// </summary>
internal sealed class AppearanceTimeline
{
    /// <summary>Gets the state that the last call chose.</summary>
    internal EquipmentProjectionFrame? Drawn { get; private set; }

    /// <summary>
    /// Gets the state to draw after some more real time. A direct state, which is the host's own, passes unchanged.
    /// </summary>
    internal EquipmentProjectionFrame Next(EquipmentProjectionFrame newest, double milliseconds, bool direct)
    {
        if (direct)
        {
            _frames.Clear();
        }

        Drawn = direct ? newest : Choose(newest: newest, milliseconds: milliseconds);
        return Drawn;
    }

    /// <summary>What the first state waits, until the arrivals tell the delay that is really needed.</summary>
    private const double FirstDelayMilliseconds = 20;

    /// <summary>
    /// How long the latest arrival counts, once or twice this time. It is long because the frames of two computers
    /// drift past each other slowly, and the wait grows by a whole state each time they do.
    /// </summary>
    private const double WindowMilliseconds = 12_000;

    /// <summary>How fast the drawn time may lag behind real time to wait longer, and catch up again.</summary>
    private const double SlowerShare = 0.12;
    private const double FasterShare = 0.03;

    /// <summary>
    /// A longer wait than this is a hiccup that costs one visible stop instead of a long delay, unless it lasts: then
    /// the host's clock was held, and the timeline starts anew from there.
    /// </summary>
    private const double HiccupMilliseconds = 100;
    private const double HeldMilliseconds = 1000;

    /// <summary>A place that moves further between two states is a new place, not a movement.</summary>
    private const double LeapSubunits = 3000;

    private readonly List<EquipmentProjectionFrame> _frames = [];
    private double _clock;
    private double _shown;
    private double _offset;
    private double _least;
    private double _lastLeast;
    private double _turnAt;
    private double _late;

    private EquipmentProjectionFrame Choose(EquipmentProjectionFrame newest, double milliseconds)
    {
        _clock += Math.Max(val1: 0, val2: milliseconds);
        if (_frames.Count == 0)
        {
            _frames.Add(item: newest);
            _shown = newest.Elapsed - FirstDelayMilliseconds;
            _offset = _shown - _clock;
            (_least, _lastLeast, _turnAt) = (_offset, _offset, _clock + WindowMilliseconds);
            return newest;
        }

        Take(newest: newest);
        Follow(slack: newest.Elapsed - _clock, milliseconds: milliseconds);
        _shown = Math.Max(val1: _shown, val2: Math.Min(val1: _clock + _offset, val2: newest.Elapsed));
        while (_frames.Count > 1 && _frames[1].Elapsed <= _shown)
        {
            _frames.RemoveAt(index: 0);
        }

        return _frames.Count > 1 && _shown > _frames[0].Elapsed
                ? Between(before: _frames[0], after: _frames[1], time: _shown) : _frames[0];
    }

    private void Take(EquipmentProjectionFrame newest)
    {
        EquipmentProjectionFrame last = _frames[^1];
        if (newest.Elapsed == last.Elapsed)
        {
            _frames[^1] = newest;
        }
        else if (newest.Elapsed > last.Elapsed)
        {
            _frames.Add(item: newest);
        }
    }

    /// <summary>
    /// Moves the offset between the clocks toward the least lead that the states had in the last moments.
    /// </summary>
    private void Follow(double slack, double milliseconds)
    {
        _late = slack < _offset - HiccupMilliseconds ? _late + milliseconds : 0;
        if (_late > HeldMilliseconds)
        {
            (_least, _lastLeast, _offset, _late) = (slack, slack, slack, 0);
        }
        else if (_late > 0)
        {
            return;
        }

        if (_clock >= _turnAt)
        {
            (_least, _lastLeast, _turnAt) = (slack, _least, _clock + WindowMilliseconds);
        }

        _least = Math.Min(val1: _least, val2: slack);
        _offset += Math.Clamp(value: Math.Min(val1: _least, val2: _lastLeast) - _offset,
                min: -milliseconds * SlowerShare, max: milliseconds * FasterShare);
    }

    private static EquipmentProjectionFrame Between(EquipmentProjectionFrame before, EquipmentProjectionFrame after,
            double time)
    {
        double share = (time - before.Elapsed) / (after.Elapsed - before.Elapsed);
        return new EquipmentProjectionFrame(revision: before.Revision, elapsed: (long)time, origin: before.Origin,
                ground: before.Ground, actors: Subjects(before: before.Actors, after: after.Actors, share: share),
                corpses: Subjects(before: before.Corpses, after: after.Corpses, share: share),
                arrows: [.. before.Arrows.Select(selector: arrow => Arrow(arrow: arrow, before: before, after: after,
                        time: time))], impacts: before.Impacts);
    }

    private static ImmutableArray<EquipmentProjectionSubject> Subjects(
            ImmutableArray<EquipmentProjectionSubject> before, ImmutableArray<EquipmentProjectionSubject> after,
            double share)
    {
        ImmutableArray<EquipmentProjectionSubject>.Builder subjects =
                ImmutableArray.CreateBuilder<EquipmentProjectionSubject>(initialCapacity: before.Length);
        for (int index = 0; index < before.Length; index++)
        {
            EquipmentProjectionSubject subject = before[index];
            EquipmentProjectionSubject? later = index < after.Length && Same(first: after[index], second: subject)
                    ? after[index] : after.FirstOrDefault(predicate: item => Same(first: item, second: subject));
            subjects.Add(item: later is null || later.At == subject.At ? subject
                    : subject.Moved(at: Place(from: subject.At, to: later.At, share: share)));
        }

        return subjects.MoveToImmutable();
    }

    private static bool Same(EquipmentProjectionSubject first, EquipmentProjectionSubject second)
    {
        return StringComparer.Ordinal.Equals(x: first.Id, y: second.Id);
    }

    /// <summary>An arrow flies on to its next place, or to the place where it ended meanwhile.</summary>
    private static EquipmentProjectionArrow Arrow(EquipmentProjectionArrow arrow, EquipmentProjectionFrame before,
            EquipmentProjectionFrame after, double time)
    {
        if (after.Arrows.FirstOrDefault(predicate: item => item.Id == arrow.Id) is { } later)
        {
            double share = (time - before.Elapsed) / (after.Elapsed - before.Elapsed);
            return new EquipmentProjectionArrow(id: arrow.Id, at: Place(from: arrow.At, to: later.At, share: share),
                    velocity: Place(from: arrow.Velocity, to: later.Velocity, share: share));
        }

        return after.Impacts.FirstOrDefault(predicate: item => item.Id == arrow.Id) is { } end
                && end.Time > before.Elapsed ? new EquipmentProjectionArrow(id: arrow.Id,
                        at: Place(from: arrow.At, to: end.At, share: Math.Min(val1: 1, val2: (time - before.Elapsed)
                                / (end.Time - before.Elapsed))), velocity: arrow.Velocity) : arrow;
    }

    private static (double x, double y) Place((double x, double y) from, (double x, double y) to, double share)
    {
        (double x, double y) = (to.x - from.x, to.y - from.y);
        return Math.Abs(value: x) + Math.Abs(value: y) > LeapSubunits ? from
                : (from.x + (x * share), from.y + (y * share));
    }
}
