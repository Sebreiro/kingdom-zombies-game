using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Draws the push of a blow. The host moves a pushed body at once, and this lets the drawn body follow in about a
/// tenth of a second, from the moment in which the drawn blow meets it. Everything that belongs to the body goes with
/// it: its figure, its name, its sounds and the arrows in it. A body that is pushed again on its way, or that dies on
/// it, goes on from where it is, and a hit without a push does not end the way. A state without a push passes
/// unchanged.
/// </summary>
internal sealed class BodyPush
{
    /// <summary>
    /// The drawn time of an actor is the time of the state, or earlier while a hit holds it: then the push waits too.
    /// </summary>
    internal BodyPush(Func<string, long, long>? drawn = null)
    {
        _drawn = drawn ?? ((_, elapsed) => elapsed);
    }

    /// <summary>Gets the state with every pushed body on its way.</summary>
    internal EquipmentProjectionFrame Follow(EquipmentProjectionFrame frame)
    {
        if (_ways.Count == 0 && !frame.Actors.Any(predicate: Pushed))
        {
            return frame;
        }

        _next.Clear();
        ImmutableArray<EquipmentProjectionSubject> actors = [.. frame.Actors.Select(selector: actor =>
                Pushed(actor: actor) || _ways.GetValueOrDefault(key: actor.Id) is { Last: not 0 }
                        ? Drive(actor: actor, elapsed: frame.Elapsed) : actor)];
        ImmutableArray<EquipmentProjectionSubject> corpses = _ways.Count == 0 ? frame.Corpses
                : [.. frame.Corpses.Select(selector: corpse => Carry(corpse: corpse, elapsed: frame.Elapsed))];
        (_ways, _next) = (_next, _ways);
        return new EquipmentProjectionFrame(revision: frame.Revision, elapsed: frame.Elapsed, origin: frame.Origin,
                ground: frame.Ground, actors: actors, corpses: corpses, arrows: frame.Arrows, impacts: frame.Impacts);
    }

    /// <summary>
    /// Gets the way of a push in subunits, below zero for the left; 0 without one.
    /// </summary>
    internal static double Way(EquipmentProjectionHit? hit)
    {
        return hit is null ? 0 : -hit.Side * hit.Push * SubunitsPerTenth;
    }

    /// <summary>Gets which part of its way a body still has before it, 1 at the blow and 0 at the end.</summary>
    internal static double Left(double age)
    {
        double share = Math.Clamp(value: (age - DelayMilliseconds) / WayMilliseconds, min: 0, max: 1);
        return (1 - share) * (1 - share);
    }

    private const double SubunitsPerTenth = 100;

    /// <summary>The body gives way a moment after the blow. The blow of a person lands later than that.</summary>
    private const double DelayMilliseconds = 25;
    private const double WayMilliseconds = 115;
    private readonly Func<string, long, long> _drawn;

    /// <summary>The pushed bodies by the ID of the character.</summary>
    private Dictionary<string, PushWay> _ways =
            new(comparer: StringComparer.Ordinal);
    private Dictionary<string, PushWay> _next =
            new(comparer: StringComparer.Ordinal);

    private static bool Pushed(EquipmentProjectionSubject actor)
    {
        return actor.Hit is { Push: > 0 };
    }

    private EquipmentProjectionSubject Drive(EquipmentProjectionSubject actor, long elapsed)
    {
        if (actor.Hit is not { } hit)
        {
            return actor;
        }

        PushWay? way = _ways.GetValueOrDefault(key: actor.Id);
        double before = way?.Last ?? 0;
        if (way is null || (hit.Push > 0 && way.Number != hit.Number))
        {
            before -= Way(hit: hit);
            double contact = FightHits.Lead(hit: hit, hostile: actor.Hostile);
            way = new PushWay(number: hit.Number, at: hit.At + Math.Max(val1: 0, val2: contact - DelayMilliseconds),
                    start: before)
            {
                Last = before,
            };
        }

        double now = way.Start * Left(age: _drawn(arg1: actor.Id, arg2: elapsed) - way.At);
        _next[actor.Id] = way with { Last = now };
        return now == 0 && before == 0 ? actor : Placed(subject: actor, away: now, driven: now - before);
    }

    private EquipmentProjectionSubject Carry(EquipmentProjectionSubject corpse, long elapsed)
    {
        if (corpse.Survivor is not { } id
                || !_ways.TryGetValue(key: id, value: out PushWay? way)
                || Left(age: _drawn(arg1: id, arg2: elapsed) - way.At) is not (> 0 and var left))
        {
            return corpse;
        }

        _next[id] = way with { Last = way.Start * left };
        return Placed(subject: corpse, away: way.Start * left, driven: 0);
    }

    private static EquipmentProjectionSubject Placed(EquipmentProjectionSubject subject, double away, double driven)
    {
        return subject.Moved(at: (subject.At.x + away, subject.At.y), driven: driven);
    }
}
