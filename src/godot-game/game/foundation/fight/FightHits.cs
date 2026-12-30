using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Finds the hits in the drawn states, each one once. A living character publishes its last hit with a number, and a
/// new number is a new hit. A blow that kills is not published, so a new body tells it. A hit that is long over, as
/// after a join, stays silent. A body without a new hit costs one comparison.
/// </summary>
internal sealed class FightHits
{
    /// <summary>Gets the hits that the last state brought. Their contact may lie a little ahead.</summary>
    internal IReadOnlyList<FightHit> Fresh => _fresh;

    /// <summary>
    /// Gets how long after the host counted a hit the drawn blow touches the body, when the attacker is not known. The
    /// strike of a person and the kick count at their start; the blow of a zombie, a heavy blow, an arrow and a spit
    /// count when they land.
    /// </summary>
    internal static double Lead(EquipmentProjectionHit hit, bool hostile)
    {
        return hit.Kind is RigNames.Kick ? SoundHands.KickMilliseconds
                : hostile && !hit.Heavy && hit.Kind is not (Arrow or Spit) ? SoundHands.LeadMilliseconds : 0;
    }

    /// <summary>Reads a state. A time before the last one is another run.</summary>
    internal void Follow(EquipmentProjectionFrame frame)
    {
        if (frame.Elapsed < _last)
        {
            Clear();
        }

        if (_before is null)
        {
            _unknown.UnionWith(other: frame.Actors.Select(selector: actor => actor.Id));
        }

        _last = frame.Elapsed;
        _fresh.Clear();
        foreach (EquipmentProjectionSubject actor in frame.Actors)
        {
            if (actor.Hit is { } hit && (!_shown.TryGetValue(key: actor.Id, value: out int number)
                    || number != hit.Number))
            {
                Take(frame: frame, victim: actor, hit: hit);
                _shown[actor.Id] = hit.Number;
            }
        }

        foreach (EquipmentProjectionSubject corpse in frame.Corpses)
        {
            if (corpse.DiedAt is { } died && frame.Elapsed - died < LateMilliseconds
                    && _dead.TryAdd(key: corpse.Id, value: died))
            {
                Kill(frame: frame, corpse: corpse, died: died);
            }
        }

        _before = frame;
        _waiting.AddRange(collection: _fresh);
        Forget(frame: frame);
    }

    /// <summary>Takes the hits whose drawn blow touches the body now.</summary>
    internal ImmutableArray<FightHit> Due()
    {
        if (_waiting.Count == 0)
        {
            return [];
        }

        ImmutableArray<FightHit> due = [.. _waiting.Where(predicate: hit => hit.Contact <= _last)];
        _ = _waiting.RemoveAll(match: hit => hit.Contact <= _last);
        return due;
    }

    internal void Clear()
    {
        _fresh.Clear();
        _waiting.Clear();
        _shown.Clear();
        _unknown.Clear();
        _dead.Clear();
        _struck.Clear();
        (_last, _before) = (long.MinValue, null);
    }

    private const string Arrow = "arrow";
    private const string Spit = "spit";

    /// <summary>
    /// A hit that is first seen so long after its contact is over. A guest gets a large world every 50 ms.
    /// </summary>
    private const double LateMilliseconds = 250;

    /// <summary>How long before or after the hit the state can note the end of its arrow.</summary>
    private const double ShotMilliseconds = 150;

    /// <summary>The most hits that one public hit stands for in the picture.</summary>
    private const int MostCount = 3;

    /// <summary>So many more memories than characters are kept before the old ones go.</summary>
    private const int Spare = 64;

    private readonly List<FightHit> _fresh = [];
    private readonly List<FightHit> _waiting = [];

    /// <summary>The number of the last hit that showed, by the ID of the character.</summary>
    private readonly Dictionary<string, int> _shown = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// The characters of the first state. Who joins cannot know how often they were hit before, because a hit is public
    /// for a second only.
    /// </summary>
    private readonly HashSet<string> _unknown = new(comparer: StringComparer.Ordinal);

    /// <summary>The bodies whose death showed in the last moments, and when they died.</summary>
    private readonly Dictionary<string, double> _dead = new(comparer: StringComparer.Ordinal);

    /// <summary>
    /// The start and the hand of the last blow of each attacker that hit. The second hand of the same attack is the
    /// other one.
    /// </summary>
    private readonly Dictionary<string, (double Start, bool Right)> _struck = new(comparer: StringComparer.Ordinal);
    private long _last = long.MinValue;
    private EquipmentProjectionFrame? _before;

    private void Take(EquipmentProjectionFrame frame, EquipmentProjectionSubject victim, EquipmentProjectionHit hit)
    {
        if (frame.Elapsed - hit.At > LateMilliseconds)
        {
            return;
        }

        int count = hit.After(shown: Shown(id: victim.Id));
        bool flies = hit.Kind is Arrow or Spit;
        ImmutableArray<FightBlow> blows = flies ? [] : Choose(kind: hit.Kind, count: count, blows: FightStriker.Find(
                frame: frame, victim: victim, at: hit.At, hit: hit));
        FightForce force = hit.Effect switch
        {
            "down" => FightForce.Down,
            "stagger" => FightForce.Stagger,
            _ => FightForce.Plain,
        };
        var first = new FightHit
        {
            Victim = victim.Id,
            Contact = blows.IsEmpty ? hit.At + Lead(hit: hit, hostile: victim.Hostile) : blows[0].Contact,
            Kind = hit.Kind,
            Side = hit.Side,
            Force = force,
            Place = FightPlaces.Of(kind: hit.Kind, number: hit.Number),
            Heavy = hit.Heavy,
            Count = Math.Clamp(value: count - Math.Max(val1: 0, val2: blows.Length - 1), min: 1, max: MostCount),
            Blow = blows.FirstOrDefault(),
            Shot = flies ? Shot(frame: frame, victim: victim.Id, at: hit.At) : null,
        };
        _fresh.Add(item: first);
        foreach (FightBlow second in blows.Skip(count: 1))
        {
            string kind = FightStriker.Kind(blow: second);
            _fresh.Add(item: first with
            {
                Contact = second.Contact,
                Kind = kind,
                Force = FightForce.Plain,
                Place = FightPlaces.Of(kind: kind, number: hit.Number + 1),
                Count = 1,
                Blow = second,
            });
        }
    }

    /// <summary>
    /// Gets the number of the last hit that showed: 0 for a character that came later than the first state and had none
    /// yet, and null when nobody here knows it.
    /// </summary>
    private int? Shown(string id)
    {
        return _shown.TryGetValue(key: id, value: out int number) ? number
                : !_unknown.Contains(item: id) && _before?.Actors.Any(predicate: actor =>
                        StringComparer.Ordinal.Equals(x: actor.Id, y: id)) is true ? 0 : null;
    }

    /// <summary>
    /// Chooses which blows of an attack hit. One new hit is one blow: the one that fits, and not the hand whose hit
    /// showed already. Two new hits of an attack with both hands are both.
    /// </summary>
    private ImmutableArray<FightBlow> Choose(string kind, int count, ImmutableArray<FightBlow> blows)
    {
        if (blows.IsEmpty)
        {
            return blows;
        }

        string id = blows[0].Actor.Id;
        bool? before = _struck.TryGetValue(key: id, value: out (double Start, bool Right) last)
                && last.Start == blows[0].Start ? last.Right : null;
        FightBlow chosen = blows.OrderBy(keySelector: blow => (blow.Right == before ? 2 : 0)
                + (FightStriker.Fits(blow: blow, kind: kind) ? 0 : 1)).First();
        _struck[id] = (chosen.Start, chosen.Right);
        return count > 1 && blows.Length > 1 && before is null
                ? [chosen, .. blows.Where(predicate: blow => blow != chosen)] : [chosen];
    }

    /// <summary>
    /// Takes a death. One without a blow or an arrow at that moment came from hunger or an illness and shows nothing.
    /// </summary>
    private void Kill(EquipmentProjectionFrame frame, EquipmentProjectionSubject corpse, double died)
    {
        string victim = corpse.Survivor ?? corpse.Id;
        ((double x, double y) at, (double x, double y) way)? shot = Shot(frame: frame, victim: victim, at: died);
        FightBlow? blow = shot is null ? FightStriker.Find(frame: frame, victim: corpse, at: died, hit: null)
                .FirstOrDefault() : null;
        if (shot is null && blow is null)
        {
            return;
        }

        string kind = blow is null ? Arrow : FightStriker.Kind(blow: blow);
        int side = shot is { } arrow ? -Math.Sign(value: arrow.way.x)
                : blow is null ? 0 : Math.Sign(value: blow.Actor.At.x - corpse.At.x);
        _fresh.Add(item: new FightHit
        {
            Victim = victim,
            Contact = blow?.Contact ?? died,
            Kind = kind,
            Side = side == 0 && blow is not null ? -blow.Actor.Facing : side,
            Force = FightForce.Kill,
            Place = FightPlaces.Of(kind: kind, number: 1),
            Heavy = blow is not null && blow.Actor.WindUp is { Hand: not null } heavy && heavy.At == blow.Start,
            Blow = blow,
            Shot = shot,
        });
    }

    private static ((double x, double y) at, (double x, double y) way)? Shot(EquipmentProjectionFrame frame,
            string victim, double at)
    {
        return frame.Impacts.LastOrDefault(predicate: impact => StringComparer.Ordinal.Equals(x: impact.Target,
                y: victim) && Math.Abs(value: impact.Time - at) <= ShotMilliseconds) is { } end
                ? (end.At, end.Velocity) : null;
    }

    /// <summary>Drops the memories of characters that are gone, when there are many of them.</summary>
    private void Forget(EquipmentProjectionFrame frame)
    {
        if (_dead.Count > Spare)
        {
            foreach (string id in _dead.Where(predicate: row => frame.Elapsed - row.Value >= LateMilliseconds).Select(
                    selector: row => row.Key).ToArray())
            {
                _ = _dead.Remove(key: id);
            }
        }

        if (_shown.Count + _struck.Count <= (2 * frame.Actors.Length) + Spare)
        {
            return;
        }

        var there = frame.Actors.Select(selector: actor => actor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        foreach (string id in _shown.Keys.Concat(second: _struck.Keys).Where(predicate: id => !there.Contains(item: id))
                .ToArray())
        {
            _ = _shown.Remove(key: id);
            _ = _struck.Remove(key: id);
        }
    }
}
