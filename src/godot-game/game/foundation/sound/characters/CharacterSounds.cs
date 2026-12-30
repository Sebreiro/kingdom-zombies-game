using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Sound.Library;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Turns the drawn frames into sounds: the beats of the motion give the steps, and what changed in the public state of
/// a character or of the camp since the last frame gives everything else. It only compares, so a first frame, a joined
/// run, a resync or a jump in time stays silent instead of playing what already happened. The same frames, clock and
/// seed always give the same sounds.
/// </summary>
internal sealed class CharacterSounds
{
    /// <summary>A step in run time that is no longer a delay but another moment of the run.</summary>
    internal const double JumpMilliseconds = 1_500;

    internal CharacterSounds(SoundCatalog catalog, ulong seed)
    {
        _sheet = new SoundSheet(catalog: catalog, seed: seed);
    }

    /// <summary>Gets the sounds that start with the last heard frame.</summary>
    internal IReadOnlyList<SoundPlay> Plays => _sheet.Plays;

    /// <summary>Gets the tags of the sounds that end with the last heard frame.</summary>
    internal IReadOnlyList<string> Stops => _sheet.Stops;

    internal void Hear(SoundScene scene)
    {
        EquipmentProjectionFrame frame = scene.Frame;
        bool primed = _elapsed is { } last && frame.Elapsed >= last && frame.Elapsed - last <= JumpMilliseconds;
        if (!primed)
        {
            Clear();
        }

        _movedAt = frame.Elapsed == _elapsed ? _movedAt : scene.Now;
        _elapsed = frame.Elapsed;
        bool running = scene.Now - _movedAt < PausedMilliseconds;
        _sheet.Begin(scene: scene);
        _bows.Hush(sheet: _sheet, primed: primed);
        SoundSteps.Hear(sheet: _sheet);
        SoundStrikes.Cancel(sheet: _sheet, seen: _before);
        foreach (EquipmentProjectionSubject actor in frame.Actors)
        {
            if (!_before.TryGetValue(key: actor.Id, value: out EquipmentProjectionSubject? before))
            {
                continue;
            }

            SoundStrikes.WindUp(sheet: _sheet, actor: actor, before: before);
            SoundFalls.Hear(sheet: _sheet, actor: actor, before: before);
            if (!ReferenceEquals(objA: actor, objB: before) || before.BagOpen)
            {
                SoundStrikes.Strike(sheet: _sheet, actor: actor, before: before);
                SoundWounds.Hurt(sheet: _sheet, actor: actor, before: before, seen: _before);
                _bows.Hear(sheet: _sheet, actor: actor, before: before);
                _belongings.Hear(sheet: _sheet, actor: actor, before: before, running: running);
            }
        }

        _walls.Hear(sheet: _sheet, before: _before, primed: primed);
        _camp.Hear(sheet: _sheet, primed: primed);
        _bows.Fly(sheet: _sheet, primed: primed);
        Fall(frame: frame, primed: primed);
        if (running)
        {
            _breaths.Hear(sheet: _sheet);
            _moans.Hear(sheet: _sheet);
        }

        Remember(frame: frame);
    }

    /// <summary>Forgets everything, for example when a run ends; the next frame then stays silent.</summary>
    internal void Clear()
    {
        _sheet.Clear();
        _before.Clear();
        _corpses.Clear();
        _bows.Clear();
        _walls.Clear();
        _camp.Clear();
        _belongings.Clear();
        _breaths.Clear();
        _moans.Clear();
        _elapsed = null;
    }

    private const double FreshDeathMilliseconds = 1_500;

    /// <summary>How long the run may stand still, as for a guest that waits for the host, until everything that repeats
    /// by itself pauses with it.</summary>
    private const double PausedMilliseconds = 700;

    private readonly SoundSheet _sheet;
    private readonly SoundBows _bows = new();
    private readonly SoundWalls _walls = new();
    private readonly SoundCamp _camp = new();
    private readonly SoundBelongings _belongings = new();
    private readonly SoundBreaths _breaths = new();
    private readonly SoundMoans _moans = new();
    private readonly Dictionary<string, EquipmentProjectionSubject> _before = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _corpses = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _present = new(comparer: StringComparer.Ordinal);
    private long? _elapsed;
    private double _movedAt;

    private void Fall(EquipmentProjectionFrame frame, bool primed)
    {
        foreach (EquipmentProjectionSubject corpse in frame.Corpses)
        {
            if (!_corpses.Contains(item: corpse.Id) && primed && corpse.DiedAt is { } died
                    && frame.Elapsed - died < FreshDeathMilliseconds)
            {
                SoundWounds.Death(sheet: _sheet, corpse: corpse, at: died, seen: _before);
            }
        }
    }

    private void Remember(EquipmentProjectionFrame frame)
    {
        _corpses.Clear();
        foreach (EquipmentProjectionSubject corpse in frame.Corpses)
        {
            _ = _corpses.Add(item: corpse.Id);
        }

        _before.Clear();
        _present.Clear();
        foreach (EquipmentProjectionSubject actor in frame.Actors)
        {
            _before[actor.Id] = actor;
            _ = _present.Add(item: actor.Id);
        }

        _belongings.Keep(ids: _present);
    }
}
