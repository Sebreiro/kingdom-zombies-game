using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Music;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// The sounds of the camp: the alarm bell, the saw of the sawmill, the bench of the workshop and the hands of a
/// forager, which sound with the beat of the drawn hand (<see cref="RigBeatKind.Gather"/>). The bell rings once
/// for each ring that the world reports. The saw and the bench sound for as long as their building works, on the clock
/// of the camp pictures and with the times of <c>content/config/buildings.json</c>: a stroke of the saw begins with
/// the first picture of the moving saw. What began while nobody listened stays silent and is never made up for. Work
/// is background: while the player is in danger it steps back behind the zombies.
/// </summary>
internal sealed class SoundCamp
{
    /// <summary>Hears a frame.</summary>
    /// <param name="sheet">The sounds of the frame.</param>
    /// <param name="primed">Whether the last heard frame is a moment ago.</param>
    internal void Hear(SoundSheet sheet, bool primed)
    {
        SoundCampWorld camp = sheet.Scene.Camp;
        Ring(sheet: sheet, primed: primed);
        Work(sheet: sheet, primed: primed, cue: "saw.stroke", sites: camp.Sawmills,
                time: (camp.SawCycle, 0));
        Work(sheet: sheet, primed: primed, cue: "workshop.work", sites: camp.Workshops,
                time: (camp.WorkshopGap, WorkshopShift));
        Dig(sheet: sheet);
    }

    internal void Clear()
    {
        _strokes = new CampSawStrokes();
        _begun.Clear();
        _digging.Clear();
        _rung = 0;
    }

    /// <summary>
    /// The bench sounds this share of its interval after the start of the interval, so that it does not begin in the
    /// same instant as a stroke of the saw.
    /// </summary>
    private const double WorkshopShift = 0.3;

    /// <summary>
    /// How late a sound may begin in its cycle, as a share of the cycle. It is the time of the first of the eight
    /// pictures of the saw. A stroke that is first seen later than that stays silent, because its turn would fall far
    /// behind the turn of the picture.
    /// </summary>
    private const double LatestShare = 0.125;

    /// <summary>
    /// How loud work is while the player is in danger, 8 dB less than else: a saw beside the player is then no louder
    /// than the moan of a zombie 10 u away, and every blow on a wall in the view is louder than both.
    /// </summary>
    private const double DangerGain = 0.4;
    private const string DigTag = "dig:";

    /// <summary>The last cycle that made its sound, by building.</summary>
    private readonly Dictionary<string, long> _begun = new(comparer: StringComparer.Ordinal);

    /// <summary>The foragers whose dig may still sound.</summary>
    private readonly HashSet<string> _digging = new(comparer: StringComparer.Ordinal);
    private CampSawStrokes _strokes = new();

    /// <summary>The newest ring that was seen. The host numbers the events upward from 1.</summary>
    private long _rung;

    private static double Loudness(SoundScene scene)
    {
        return MusicDanger.Of(scene: scene) ? DangerGain : 1;
    }

    /// <summary>
    /// Rings at the main building for a ring that is new and a moment old. It does not ask where the player is: the
    /// bell is the alarm of the whole camp and carries over the whole map (<see cref="SoundRank.AlarmReach"/>). A ring
    /// that a first frame shows is over for the player who joins.
    /// </summary>
    private void Ring(SoundSheet sheet, bool primed)
    {
        SoundCampWorld camp = sheet.Scene.Camp;
        long newest = _rung;
        foreach ((long id, long at) in camp.Alarms)
        {
            if (id > _rung && primed && camp.Bell is { } bell
                    && FoundationCampCueState.Fresh(elapsed: camp.Elapsed, at: at))
            {
                sheet.Put(source: bell.Id, at: (bell.X, sheet.Scene.Frame.Ground), cue: "camp.bell");
            }

            newest = Math.Max(val1: newest, val2: id);
        }

        _rung = newest;
    }

    /// <summary>
    /// Begins one sound in each cycle of a building that works. <see cref="CampSawStrokes"/> decides which cycles
    /// count, for the sound as for the picture: work that begins in the middle of a cycle waits for the next one.
    /// </summary>
    private void Work(SoundSheet sheet, bool primed, string cue,
            ImmutableArray<(string Id, double X, bool Works)> sites, (long cycle, double shift) time)
    {
        if (time.cycle <= 0 || sites.IsEmpty)
        {
            return;
        }

        long clock = sheet.Scene.Camp.Elapsed - (long)(time.shift * time.cycle);
        long turn = CampSawStrokes.Cycle(elapsed: clock, cycleMilliseconds: time.cycle);
        bool begins = primed && clock >= 0 && clock - turn * time.cycle <= LatestShare * time.cycle;
        foreach ((string id, double x, bool works) in sites)
        {
            if (_strokes.Runs(id: id, working: works, elapsed: clock, cycleMilliseconds: time.cycle) && begins
                    && _begun.GetValueOrDefault(key: id, defaultValue: -1) != turn)
            {
                _begun[id] = turn;
                sheet.Put(source: id, at: (x, sheet.Scene.Frame.Ground), cue: cue,
                        gain: Loudness(scene: sheet.Scene), turn: turn);
            }
        }
    }

    /// <summary>
    /// Digs once for each beat of a forager's hand. A survivor who picks a plant shows the same beat and does not dig.
    /// A forager that gets up, flees or falls takes its last dig with it.
    /// </summary>
    private void Dig(SoundSheet sheet)
    {
        SoundScene scene = sheet.Scene;
        foreach (string id in _digging.Where(predicate: id => !Searches(scene: scene, id: id)).ToArray())
        {
            sheet.Stop(tag: DigTag + id);
            _ = _digging.Remove(item: id);
        }

        foreach ((EquipmentProjectionSubject actor, RigBeat beat) in scene.Beats)
        {
            if (beat.Kind is RigBeatKind.Gather && Searches(scene: scene, id: actor.Id))
            {
                _ = _digging.Add(item: actor.Id);
                sheet.Say(actor: actor, cue: "forage.dig", gain: Loudness(scene: scene), tag: DigTag + actor.Id);
            }
        }
    }

    /// <summary>Gets whether a survivor forages and stands: a forager stands only while it searches.</summary>
    private static bool Searches(SoundScene scene, string id)
    {
        return scene.Camp.Foragers.Contains(value: id, comparer: StringComparer.Ordinal)
                && scene.Frame.Actors.Any(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id, y: id)
                        && actor.Movement is "idle");
    }
}
