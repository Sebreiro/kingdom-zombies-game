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
    /// <summary>The drawn time of an actor holds the push of a blow, see <see cref="BodyPush"/>.</summary>
    internal AppearanceTimeline(Func<string, long, long>? drawn = null)
    {
        _push = new BodyPush(drawn: drawn);
    }

    /// <summary>Gets the state that the last call chose.</summary>
    internal EquipmentProjectionFrame? Drawn { get; private set; }

    /// <summary>
    /// Gets the state to draw at a moment of the guest's real time in milliseconds. A direct state, which is the
    /// host's own, passes unchanged but for the bodies that a blow pushes.
    /// </summary>
    internal EquipmentProjectionFrame Next(EquipmentProjectionFrame newest, double now, bool direct)
    {
        if (direct)
        {
            _frames.Clear();
        }

        Drawn = _push.Follow(frame: direct ? newest : Choose(newest: newest, now: now));
        return Drawn;
    }

    /// <summary>What the first state waits, until the arrivals tell the delay that is really needed.</summary>
    private const double FirstDelayMilliseconds = 20;

    /// <summary>
    /// How many of the last frames count for the wait. They are many because the frames of two computers drift past
    /// each other slowly, and the wait grows by a whole state each time they do.
    /// </summary>
    private const int Window = 1024;

    /// <summary>
    /// One frame in this many may be much later than the wait: a rare late state costs one short stop instead of a
    /// long delay.
    /// </summary>
    private const int Rare = 64;
    private const double MuchMilliseconds = 25;

    /// <summary>
    /// A guest builds its world in long frames at the start, and so does the host for it: the waits of that time are
    /// forgotten.
    /// </summary>
    private const double SettleMilliseconds = 2000;

    /// <summary>How fast the drawn time may lag behind real time to wait longer, and catch up again.</summary>
    private const double SlowerShare = 0.12;
    private const double LeastFasterShare = 0.03;
    private const double MostFasterShare = 0.25;

    /// <summary>The time in which a needless wait goes away, within the limits of the catching up.</summary>
    private const double CatchUpMilliseconds = 700;

    /// <summary>
    /// A needless wait this long goes away in one jump: catching up would take many seconds. It is needless as soon as
    /// no state of the last <see cref="HeldMilliseconds"/> needed it, because the window keeps the late states of a
    /// slow network much longer.
    /// </summary>
    private const double FarMilliseconds = 500;

    /// <summary>
    /// When every state has come this late for so long, the host's clock was held, and the timeline starts anew.
    /// </summary>
    private const double LateMilliseconds = 100;
    private const double HeldMilliseconds = 1000;

    /// <summary>
    /// A longer frame, or a longer time without a state, is a stall. After it the time to find a held clock is shorter,
    /// because the states cannot be interpolated until then.
    /// </summary>
    private const double StallMilliseconds = 250;
    private const double HeldAfterStallMilliseconds = 500;

    /// <summary>A place that moves further between two states is a new place, not a movement.</summary>
    private const double LeapSubunits = 3000;

    private readonly BodyPush _push;
    private readonly List<EquipmentProjectionFrame> _frames = [];
    private readonly double[] _leads = new double[Window];
    private readonly double[] _sorted = new double[Window];
    private int _count;
    private double _needed;
    private double _now;
    private double _shown;
    private double _offset;
    private double _late;
    private double _early;
    private double _settledAt;
    private double _silence;
    private (double Since, double Lead)? _stall;

    private EquipmentProjectionFrame Choose(EquipmentProjectionFrame newest, double now)
    {
        double passed = Math.Max(val1: 0, val2: now - _now);
        _now = now;
        if (_frames.Count == 0)
        {
            _frames.Add(item: newest);
            _shown = newest.Elapsed - FirstDelayMilliseconds;
            _offset = _shown - now;
            (_count, _settledAt, _silence, _stall) = (0, now + SettleMilliseconds, 0, null);
            return newest;
        }

        _silence = Take(newest: newest) ? 0 : _silence + passed;
        double lead = newest.Elapsed - now;
        if (!Stalls(lead: lead, gap: Math.Max(val1: passed, val2: _silence)))
        {
            Follow(lead: lead, passed: passed);
        }

        _shown = Math.Max(val1: _shown, val2: Math.Min(val1: now + _offset, val2: newest.Elapsed));
        while (_frames.Count > 1 && _frames[1].Elapsed <= _shown)
        {
            _frames.RemoveAt(index: 0);
        }

        return _frames.Count > 1 && _shown > _frames[0].Elapsed
                ? Between(before: _frames[0], after: _frames[1], time: _shown) : _frames[0];
    }

    /// <summary>Keeps the newest state and gets whether its time is new.</summary>
    private bool Take(EquipmentProjectionFrame newest)
    {
        EquipmentProjectionFrame last = _frames[^1];
        if (newest.Elapsed > last.Elapsed)
        {
            _frames.Add(item: newest);
            return true;
        }

        if (newest.Elapsed == last.Elapsed)
        {
            _frames[^1] = newest;
        }

        return false;
    }

    /// <summary>
    /// Gets whether a stall of this computer or of the network goes on. The states of that time wait somewhere and then
    /// come many at once. Until they are read the newest one shows, and their lateness says nothing about the usual
    /// wait. States that come but do not catch up tell that the host's clock was held instead.
    /// </summary>
    private bool Stalls(double lead, double gap)
    {
        if (gap > StallMilliseconds)
        {
            _stall = (_now, lead);
        }

        if (_stall is not { } stall)
        {
            return false;
        }

        if (lead >= _offset - LateMilliseconds)
        {
            _stall = null;
            return false;
        }

        if (lead > stall.Lead + LateMilliseconds)
        {
            _stall = (_now, lead);
        }
        else if (_now - stall.Since > HeldAfterStallMilliseconds)
        {
            Restart(lead: lead);
        }

        return true;
    }

    /// <summary>Measures the wait anew from a state of the present moment.</summary>
    private void Restart(double lead)
    {
        (_offset, _count, _late, _early, _settledAt, _stall) = (lead, 0, 0, 0, _now + SettleMilliseconds, null);
    }

    /// <summary>
    /// Moves the offset between the clocks toward the least lead that the states had in the last frames, without the
    /// few latest of them.
    /// </summary>
    private void Follow(double lead, double passed)
    {
        _late = lead < _offset - LateMilliseconds ? _late + passed : 0;
        _early = lead > _offset + FarMilliseconds ? _early + passed : 0;
        if (_late > HeldMilliseconds || _early > HeldMilliseconds)
        {
            Restart(lead: lead);
        }
        else if (_now >= _settledAt)
        {
            (_count, _settledAt) = (0, double.PositiveInfinity);
        }

        _leads[_count % Window] = lead;
        _count++;
        if (_count <= Rare || _count % 8 == 0)
        {
            int size = Math.Min(val1: _count, val2: Window);
            Array.Copy(sourceArray: _leads, destinationArray: _sorted, length: size);
            Array.Sort(array: _sorted, index: 0, length: size);
            _needed = Needed(size: size);
        }

        double wrong = _needed - _offset;
        if (wrong > FarMilliseconds)
        {
            _offset = _needed;
            return;
        }

        double faster = Math.Clamp(value: wrong / CatchUpMilliseconds, min: LeastFasterShare, max: MostFasterShare);
        _offset += Math.Clamp(value: wrong, min: -passed * SlowerShare, max: passed * faster);
    }

    private double Needed(int size)
    {
        double usual = _sorted[size / Rare];
        int index = 0;
        while (_sorted[index] < usual - MuchMilliseconds)
        {
            index++;
        }

        return _sorted[index];
    }

    private static EquipmentProjectionFrame Between(EquipmentProjectionFrame before, EquipmentProjectionFrame after,
            double time)
    {
        double share = (time - before.Elapsed) / (after.Elapsed - before.Elapsed);
        return new EquipmentProjectionFrame(revision: before.Revision, elapsed: (long)time, origin: before.Origin,
                ground: before.Ground, actors: Subjects(before: before.Actors, after: after.Actors,
                        time: before.Elapsed, share: share),
                corpses: Subjects(before: before.Corpses, after: after.Corpses, time: before.Elapsed,
                        share: share),
                arrows: [.. before.Arrows.Select(selector: arrow => Arrow(arrow: arrow, before: before, after: after,
                        time: time))], impacts: before.Impacts);
    }

    /// <summary>
    /// Finds every character in the later state, as a rule at the same index. The first one that is not there means
    /// that rows came or went, and from then on a table answers, so many deaths in one state do not cost the square of
    /// the crowd.
    /// </summary>
    private static ImmutableArray<EquipmentProjectionSubject> Subjects(
            ImmutableArray<EquipmentProjectionSubject> before, ImmutableArray<EquipmentProjectionSubject> after,
            double time, double share)
    {
        ImmutableArray<EquipmentProjectionSubject>.Builder subjects =
                ImmutableArray.CreateBuilder<EquipmentProjectionSubject>(initialCapacity: before.Length);
        Dictionary<string, EquipmentProjectionSubject>? found = null;
        for (int index = 0; index < before.Length; index++)
        {
            EquipmentProjectionSubject subject = before[index];
            EquipmentProjectionSubject? later = null;
            if (found is null && index < after.Length && Same(first: after[index], second: subject))
            {
                later = after[index];
            }
            else
            {
                found ??= after.DistinctBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .ToDictionary(keySelector: item => item.Id, comparer: StringComparer.Ordinal);
                later = found.GetValueOrDefault(key: subject.Id);
            }

            subjects.Add(item: later is null || later.At == subject.At ? subject
                    : subject.Moved(at: Place(from: subject.At, to: Unpushed(later: later, since: time),
                            share: share)));
        }

        return subjects.MoveToImmutable();
    }

    /// <summary>
    /// Gets where a character would be without a push that comes after a moment. The state with the hit draws that
    /// push, see <see cref="BodyPush"/>, and the way there must not begin before the blow.
    /// </summary>
    private static (double x, double y) Unpushed(EquipmentProjectionSubject later, double since)
    {
        return later.Hit is { Push: > 0 } hit && hit.At > since
                ? (later.At.x - BodyPush.Way(hit: hit), later.At.y) : later.At;
    }

    private static bool Same(EquipmentProjectionSubject first, EquipmentProjectionSubject second)
    {
        return StringComparer.Ordinal.Equals(x: first.Id, y: second.Id);
    }

    /// <summary>An arrow or a spit flies on to its next place, or to the place where it ended meanwhile.</summary>
    private static EquipmentProjectionArrow Arrow(EquipmentProjectionArrow arrow, EquipmentProjectionFrame before,
            EquipmentProjectionFrame after, double time)
    {
        if (after.Arrows.FirstOrDefault(predicate: item => item.Id == arrow.Id) is { } later)
        {
            double share = (time - before.Elapsed) / (after.Elapsed - before.Elapsed);
            return new EquipmentProjectionArrow(id: arrow.Id, at: Place(from: arrow.At, to: later.At, share: share),
                    velocity: Place(from: arrow.Velocity, to: later.Velocity, share: share))
            {
                Type = arrow.Type,
            };
        }

        return after.Impacts.FirstOrDefault(predicate: item => item.Id == arrow.Id) is { } end
                && end.Time > before.Elapsed ? new EquipmentProjectionArrow(id: arrow.Id,
                        at: Place(from: arrow.At, to: end.At, share: Math.Min(val1: 1, val2: (time - before.Elapsed)
                                / (end.Time - before.Elapsed))), velocity: arrow.Velocity)
                {
                    Type = arrow.Type,
                } : arrow;
    }

    private static (double x, double y) Place((double x, double y) from, (double x, double y) to, double share)
    {
        (double x, double y) = (to.x - from.x, to.y - from.y);
        return Math.Abs(value: x) + Math.Abs(value: y) > LeapSubunits ? from
                : (from.x + (x * share), from.y + (y * share));
    }
}
