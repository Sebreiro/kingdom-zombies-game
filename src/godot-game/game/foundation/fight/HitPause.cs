using System;
using System.Collections.Generic;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Holds the drawn time of single actors for a moment when a blow lands, so that the eye sees the contact. Afterwards
/// the drawn time runs a little faster until it is the real one again, so nobody jumps. It changes only how a figure is
/// drawn: the places and the times of the state stay as they are.
/// </summary>
internal sealed class HitPause
{
    internal HitPause(double length)
    {
        _length = length;
    }

    /// <summary>Gets or sets whether actors are held. Without it every drawn time is the real one at once.</summary>
    internal bool On { get; set; } = true;

    /// <summary>
    /// Holds an actor at a game time, which may lie a little ahead. An actor that is held or still catches up is not
    /// held again: a crowd that beats somebody must not stop that body for good.
    /// </summary>
    internal void Hold(string actor, double at)
    {
        if (!On || _length <= 0 || (_holds.TryGetValue(key: actor, value: out double last) && at >= last
                && at < last + _length + CatchUp))
        {
            return;
        }

        foreach (string old in _holds.Count < MostActors ? [] : Finished(elapsed: at))
        {
            _ = _holds.Remove(key: old);
        }

        if (_holds.Count < MostActors)
        {
            _holds[actor] = at;
        }
    }

    /// <summary>
    /// Holds the body and its attacker from the contact of a hit on, when the hit shakes or kills. A contact that is
    /// over already holds them from the drawn moment, so nobody goes back.
    /// </summary>
    internal void Hold(FightHit hit, double elapsed)
    {
        if (hit.Force is FightForce.Plain)
        {
            return;
        }

        double at = Math.Max(val1: hit.Contact, val2: elapsed);
        Hold(actor: hit.Victim, at: at);
        if (hit.Blow is { } blow)
        {
            Hold(actor: blow.Actor.Id, at: at);
        }
    }

    /// <summary>
    /// Turns the game time of the drawn state into the drawn time of one actor. It never goes back while the game time
    /// goes on, and it is never more than one pause behind.
    /// </summary>
    internal long Drawn(string actor, long elapsed)
    {
        if (!On || _holds.Count == 0 || !_holds.TryGetValue(key: actor, value: out double at) || elapsed <= at)
        {
            return elapsed;
        }

        double age = elapsed - at;
        if (age >= _length + CatchUp)
        {
            _ = _holds.Remove(key: actor);
            return elapsed;
        }

        double behind = age <= _length ? age : _length * (1 - ((age - _length) / CatchUp));
        return (long)Math.Floor(d: elapsed - behind);
    }

    internal void Clear()
    {
        _holds.Clear();
    }

    /// <summary>How many actors can be held at once. More of them only cost time that nobody sees.</summary>
    private const int MostActors = 64;

    private readonly double _length;

    /// <summary>The start of the last pause of each actor.</summary>
    private readonly Dictionary<string, double> _holds = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// Gets the time in which an actor catches up. It runs a third faster meanwhile, which nobody notices.
    /// </summary>
    private double CatchUp => _length * 3;

    private List<string> Finished(double elapsed)
    {
        var finished = new List<string>();
        foreach ((string actor, double at) in _holds)
        {
            if (elapsed < at || elapsed >= at + _length + CatchUp)
            {
                finished.Add(item: actor);
            }
        }

        return finished;
    }
}
