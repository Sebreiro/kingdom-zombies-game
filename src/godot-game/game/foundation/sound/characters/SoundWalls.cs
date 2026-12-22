using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Blows on a wall, a tower or the main building. The public world shows only that a structure lost health, so the
/// blow is the one of a zombie beside it that strikes at that moment and does not hit a character. An arrow has a
/// sound of its own, and a loss without a blow stays silent. A guest can hear of the loss a moment before or after it
/// sees the strike, so a loss waits for its blow.
/// </summary>
internal sealed class SoundWalls
{
    internal void Hear(SoundSheet sheet, bool primed)
    {
        EquipmentProjectionFrame frame = sheet.Scene.Frame;
        if (!ReferenceEquals(objA: sheet.Scene.Terrain, objB: _terrain))
        {
            _terrain = sheet.Scene.Terrain;
            Compare(primed: primed, elapsed: frame.Elapsed);
        }

        _ = _losses.RemoveAll(match: loss => frame.Elapsed - loss.At > WaitMilliseconds);
        if (_losses.Count == 0)
        {
            _heard.Clear();
        }

        foreach ((SoundWall wall, double at) in _losses)
        {
            foreach (EquipmentProjectionSubject actor in frame.Actors)
            {
                if (actor.StrikeAt is { } strike && Meets(actor: actor, wall: wall, at: at)
                        && _heard.GetValueOrDefault(key: actor.Id, defaultValue: double.MinValue) < strike
                        && !Wounds(frame: frame, strike: strike))
                {
                    _heard[actor.Id] = strike;
                    Land(sheet: sheet, actor: actor, wall: wall, age: frame.Elapsed - strike);
                }
            }
        }
    }

    internal void Clear()
    {
        _terrain = null;
        _standing.Clear();
        _losses.Clear();
        _heard.Clear();
    }

    /// <summary>How far the news of a loss and the drawn strike may lie apart.</summary>
    private const double WaitMilliseconds = 400;

    /// <summary>How far in front of a structure a zombie can stand and still strike it, in subunits.</summary>
    private const double ArmReach = 2_000;

    /// <summary>A bare hand on boards is quieter than a club.</summary>
    private const double FistGain = 0.7;
    private const double BladeGain = 0.85;

    private readonly Dictionary<string, SoundWall> _standing = new(comparer: StringComparer.Ordinal);
    private readonly List<(SoundWall Wall, double At)> _losses = [];
    private readonly Dictionary<string, double> _heard = new(comparer: StringComparer.Ordinal);
    private SoundTerrain? _terrain;

    private static bool Meets(EquipmentProjectionSubject actor, SoundWall wall, double at)
    {
        return actor is { Hostile: true, Aim: null, StrikeAt: { } strike }
                && Math.Abs(value: strike - at) <= WaitMilliseconds
                && Math.Abs(value: actor.At.x - wall.X) <= wall.Reach + ArmReach;
    }

    /// <summary>Gets whether a strike of a zombie at this time met a survivor instead.</summary>
    private static bool Wounds(EquipmentProjectionFrame frame, double strike)
    {
        return frame.Actors.Any(predicate: actor => !actor.Hostile && actor.FlinchAt == strike)
                || frame.Corpses.Any(predicate: corpse => !corpse.Hostile && corpse.DiedAt == strike);
    }

    private static void Land(SoundSheet sheet, EquipmentProjectionSubject actor, SoundWall wall, double age)
    {
        double face = Math.Clamp(value: actor.At.x, min: wall.X - wall.Reach, max: wall.X + wall.Reach);
        foreach (SoundBlow blow in SoundHands.Blows(actor: actor))
        {
            sheet.Put(source: wall.Id, at: (face, actor.At.y), cue: "hit.wall." + wall.Surface,
                    delay: Math.Max(val1: 0, val2: blow.Contact - Math.Max(val1: 0, val2: age)),
                    gain: blow.Weapon is "fist" ? FistGain : blow.Weapon is "knife" or "machete" ? BladeGain : 1);
        }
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
