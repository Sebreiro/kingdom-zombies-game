using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Blows on a wall, a tower, the main building or a portal. The public world shows only that one of them lost health,
/// so the blow is the one of an enemy beside it that strikes at that moment and does not hit a character: of a zombie
/// at a structure, of a survivor at a portal. An arrow has a sound of its own, and a loss without a blow stays silent.
/// A guest can hear of the loss a moment before or after it sees the strike, so a loss waits for its blow. Every strike
/// lands once, on a character or on a structure. A blow that winds up counts from its landing on; before that,
/// or when it is cancelled, it hits nothing.
/// </summary>
internal sealed class SoundWalls
{
    /// <summary>Hears a frame.</summary>
    /// <param name="sheet">The sounds of the frame.</param>
    /// <param name="before">Everybody in the last heard frame by ID; nobody in a first frame.</param>
    /// <param name="primed">Whether the last heard frame is a moment ago.</param>
    internal void Hear(SoundSheet sheet, IReadOnlyDictionary<string, EquipmentProjectionSubject> before, bool primed)
    {
        EquipmentProjectionFrame frame = sheet.Scene.Frame;
        if (!ReferenceEquals(objA: sheet.Scene.Terrain, objB: _terrain))
        {
            _terrain = sheet.Scene.Terrain;
            Compare(primed: primed, elapsed: frame.Elapsed);
        }

        _ = _losses.RemoveAll(match: loss => frame.Elapsed - loss.At > WaitMilliseconds);
        Wound(frame: frame, before: before);
        foreach ((SoundWall wall, double at) in _losses)
        {
            foreach (EquipmentProjectionSubject actor in frame.Actors)
            {
                foreach (SoundLanding landing in Near(actor: actor, wall: wall) ? SoundHands.Landings(actor: actor)
                        : [])
                {
                    if (landing.At > frame.Elapsed || Math.Abs(value: landing.At - at) > WaitMilliseconds)
                    {
                        continue;
                    }

                    if (_landed.GetValueOrDefault(key: (actor.Id, landing.Heavy), defaultValue: double.MinValue)
                            < landing.At)
                    {
                        _landed[(actor.Id, landing.Heavy)] = landing.At;
                        Land(sheet: sheet, actor: actor, wall: wall, landing: landing, first: null);
                    }
                    else if (at == frame.Elapsed && !landing.Heavy && SoundHands.Joined(actor: actor,
                            before: before.GetValueOrDefault(key: actor.Id)) is { } first)
                    {
                        Land(sheet: sheet, actor: actor, wall: wall, landing: landing, first: first);
                    }
                }
            }
        }

        _last = frame.Elapsed;
    }

    internal void Clear()
    {
        _terrain = null;
        _standing.Clear();
        _losses.Clear();
        _landed.Clear();
        _wounds.Clear();
        _last = null;
    }

    /// <summary>How far the news of a loss and the drawn strike may lie apart.</summary>
    private const double WaitMilliseconds = 400;

    /// <summary>How far a character can stand from what it strikes, in subunits. The longest weapon reaches 1.6 u.
    /// </summary>
    private const double ArmReach = 2_000;

    /// <summary>A bare hand on boards is quieter than a club.</summary>
    private const double FistGain = 0.7;
    private const double BladeGain = 0.85;

    private readonly Dictionary<string, SoundWall> _standing = new(comparer: StringComparer.Ordinal);
    private readonly List<(SoundWall Wall, double At)> _losses = [];

    /// <summary>When the last strike and the last heavy blow of each character landed that has met something.</summary>
    private readonly Dictionary<(string Id, bool Heavy), double> _landed = [];

    /// <summary>Everybody who was wounded or killed a moment ago, looked up once for all strikes of a frame.</summary>
    private readonly List<(EquipmentProjectionSubject Victim, double At)> _wounds = [];
    private SoundTerrain? _terrain;

    /// <summary>The run time of the last heard frame.</summary>
    private double? _last;

    /// <summary>
    /// Gets whether a character stands so that its blow can be the one that took the health. Several survivors
    /// stand at a portal at once, so one that looks away from it does not meet it.
    /// </summary>
    private static bool Near(EquipmentProjectionSubject actor, SoundWall wall)
    {
        return actor.Hostile != wall.Portal && (!wall.Portal || (wall.X - actor.At.x) * actor.Facing > 0)
                && Math.Abs(value: actor.At.x - wall.X) <= wall.HalfWidth + ArmReach;
    }

    /// <summary>
    /// Gets whether a blow met an enemy in its reach. A blow that winds up hits in the first step of the host after
    /// its landing time. In the frame that brings the landing, a later wound counts as well: a guest can miss the
    /// state that showed the first one.
    /// </summary>
    private static bool Wounds(List<(EquipmentProjectionSubject Victim, double At)> wounds,
            EquipmentProjectionSubject striker, SoundLanding landing, bool fresh)
    {
        double latest = fresh ? double.MaxValue : landing.At > landing.Start
                ? landing.At + SoundHands.StepMilliseconds : landing.At;
        foreach ((EquipmentProjectionSubject victim, double at) in wounds)
        {
            if (victim.Hostile != striker.Hostile && at >= landing.At && at <= latest
                    && Math.Abs(value: victim.At.x - striker.At.x) <= ArmReach)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Plays the blows of a strike on a structure. With a hand that struck first and was heard already, only the blow
    /// of the other hand, which joined it and took health in this frame, sounds.
    /// </summary>
    private static void Land(SoundSheet sheet, EquipmentProjectionSubject actor, SoundWall wall,
            SoundLanding landing, string? first)
    {
        double face = Math.Clamp(value: actor.At.x, min: wall.X - wall.HalfWidth,
                max: wall.X + wall.HalfWidth);
        foreach (SoundBlow blow in SoundHands.Blows(actor: actor, landing: landing).Where(predicate: blow =>
                first is null || blow.Right != (first is "right")))
        {
            sheet.Put(source: wall.Id, at: (face, actor.At.y), cue: "hit.wall." + wall.Surface,
                    delay: Math.Max(val1: 0, val2: landing.Start + blow.Contact - sheet.Scene.Frame.Elapsed),
                    gain: blow.Weapon is "fist" ? FistGain : blow.Weapon is "knife" or "machete" ? BladeGain : 1);
        }
    }

    /// <summary>
    /// Notes the strikes that met a character, in the frame that shows it: the next wound of the same one hides it.
    /// Forgets the strikes that are too old for any loss.
    /// </summary>
    private void Wound(EquipmentProjectionFrame frame, IReadOnlyDictionary<string, EquipmentProjectionSubject> before)
    {
        foreach (((string, bool) key, double landed) in _landed)
        {
            if (frame.Elapsed - landed > 2 * WaitMilliseconds)
            {
                _ = _landed.Remove(key: key);
            }
        }

        _wounds.Clear();
        _wounds.AddRange(collection: Fresh(everybody: frame.Actors, time: Struck));
        _wounds.AddRange(collection: Fresh(everybody: frame.Corpses, time: corpse => corpse.DiedAt));
        foreach (EquipmentProjectionSubject actor in frame.Actors)
        {
            foreach (SoundLanding landing in SoundHands.Landings(actor: actor))
            {
                if (landing.At <= frame.Elapsed && frame.Elapsed - landing.At <= 2 * WaitMilliseconds
                        && Wounds(wounds: _wounds, striker: actor, landing: landing,
                                fresh: New(id: actor.Id, landing: landing)))
                {
                    _landed[(actor.Id, landing.Heavy)] = landing.At;
                }
            }
        }

        bool New(string id, SoundLanding landing)
        {
            return before.TryGetValue(key: id, value: out EquipmentProjectionSubject? last)
                    && (landing.At > _last || !SoundHands.Landings(actor: last).Contains(value: landing));
        }

        IEnumerable<(EquipmentProjectionSubject, double)> Fresh(IEnumerable<EquipmentProjectionSubject> everybody,
                Func<EquipmentProjectionSubject, double?> time)
        {
            return everybody.Where(predicate: victim => frame.Elapsed - time(arg: victim) <= 2 * WaitMilliseconds)
                    .Select(selector: victim => (victim, time(arg: victim) ?? 0));
        }
    }

    /// <summary>Gets when a character was wounded last, unless an arrow or a spit did it.</summary>
    private static double? Struck(EquipmentProjectionSubject victim)
    {
        return victim.Hit is { Kind: "arrow" or "spit" } shot && shot.At == victim.FlinchAt ? null : victim.FlinchAt;
    }

    /// <summary>Notes every structure that lost health since the last world; one that fell lost the rest.</summary>
    private void Compare(bool primed, double elapsed)
    {
        Dictionary<string, SoundWall> now = _terrain?.Walls.ToDictionary(keySelector: wall => wall.Id,
                comparer: StringComparer.Ordinal) ?? [];
        if (primed)
        {
            _losses.AddRange(collection: _standing.Values.Where(predicate: wall =>
                    (now.GetValueOrDefault(key: wall.Id)?.Health ?? 0) < wall.Health)
                    .Select(selector: wall => (wall, elapsed)));
        }

        _standing.Clear();
        foreach (SoundWall wall in now.Values)
        {
            _standing.Add(key: wall.Id, value: wall);
        }
    }
}
