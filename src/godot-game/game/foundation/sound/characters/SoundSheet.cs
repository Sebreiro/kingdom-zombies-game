using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Sound.Library;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Collects the sounds of one frame. A sound can wait for its moment, for example a hit for the drawn contact of the
/// blow; it is dropped when its actor is gone by then or when nobody can hear it. The same variant never plays twice
/// in a row, and several characters who do the same thing in the same instant sound like one, the loudest of them,
/// because equal sounds on top of each other only get louder.
/// </summary>
internal sealed class SoundSheet
{
    /// <summary>How old a change may be and still make its sound.</summary>
    internal const double FreshMilliseconds = 600;

    internal SoundSheet(SoundCatalog catalog, ulong seed)
    {
        _catalog = catalog;
        Random = new SoundRandom(seed: seed);
    }

    internal IReadOnlyList<SoundPlay> Plays => _plays;

    /// <summary>Gets the tags of the sounds that must fade out now.</summary>
    internal IReadOnlyList<string> Stops => _stops;

    internal SoundRandom Random { get; }

    internal SoundScene Scene => _scene ?? throw new InvalidOperationException(message: "SOUND_SCENE");

    internal void Begin(SoundScene scene)
    {
        _plays.Clear();
        _stops.Clear();
        if (!ReferenceEquals(objA: scene.Frame, objB: _scene?.Frame))
        {
            _actors.Clear();
            foreach (EquipmentProjectionSubject actor in scene.Frame.Actors)
            {
                _actors[actor.Id] = actor;
            }
        }

        _last = _scene?.Frame.Elapsed;
        _scene = scene;
        for (int index = 0; index < _notes.Count; index++)
        {
            if (_notes[index].Due <= scene.Now)
            {
                Emit(note: _notes[index]);
                _notes.RemoveAt(index: index--);
            }
        }
    }

    /// <summary>Plays a sound of a living actor, now or after a delay in milliseconds.</summary>
    internal void Say(EquipmentProjectionSubject actor, string cue, double delay = 0, double gain = 1,
            double skip = 0, string? tag = null)
    {
        Add(note: new SoundNote
        {
            Cue = cue,
            Source = actor.Id,
            Follows = true,
            At = actor.At,
            Own = Own(id: actor.Id),
            Due = Scene.Now + delay,
            Gain = gain,
            Skip = skip,
            Tag = tag,
        });
    }

    /// <summary>
    /// Plays a sound at a place, whatever becomes of its source. The turn of a work sound chooses its variant.
    /// </summary>
    internal void Put(string source, (double x, double y) at, string cue, double delay = 0, double gain = 1,
            long? turn = null)
    {
        Add(note: new SoundNote
        {
            Cue = cue,
            Source = source,
            Follows = false,
            At = at,
            Own = Own(id: source),
            Due = Scene.Now + delay,
            Gain = gain,
            Skip = 0,
            Turn = turn,
        });
    }

    /// <summary>Fades out the sound with this tag and forgets the ones that wait.</summary>
    internal void Stop(string tag)
    {
        _ = _notes.RemoveAll(match: note => StringComparer.Ordinal.Equals(x: note.Tag, y: tag));
        _stops.Add(item: tag);
    }

    internal bool Own(string id)
    {
        return StringComparer.Ordinal.Equals(x: id, y: Scene.Local);
    }

    internal double Distance(EquipmentProjectionSubject actor)
    {
        return SoundSpace.Distance(from: actor.At, to: Scene.Listener);
    }

    /// <summary>
    /// Gets the age in milliseconds of a time that changed since the last frame, or null when it did not change, when
    /// it is absent or when it is too old to be heard. A time that lies ahead has a negative age.
    /// </summary>
    internal double? Changed(double? at, double? before)
    {
        return at is { } time && time != before && Scene.Frame.Elapsed - time < FreshMilliseconds
                ? Scene.Frame.Elapsed - time : null;
    }

    /// <summary>
    /// Gets how many milliseconds ago the run reached a moment, or null when it lies ahead or when the last frame had
    /// reached it already. A <paramref name="fresh"/> moment, which the last frame did not know, counts also then.
    /// Unlike a delay, a moment waits with a run that stands still.
    /// </summary>
    internal double? Reached(double moment, bool fresh)
    {
        double late = Scene.Frame.Elapsed - moment;
        return late >= 0 && (fresh || moment > _last) ? late : null;
    }

    /// <summary>Gets whether a moment of the run was still ahead in the last frame.</summary>
    internal bool Ahead(double moment)
    {
        return moment > _last;
    }

    /// <summary>Gets a living actor of this frame, or null.</summary>
    internal EquipmentProjectionSubject? Find(string id)
    {
        return _actors.GetValueOrDefault(key: id);
    }

    internal void Clear()
    {
        _plays.Clear();
        _stops.Clear();
        _notes.Clear();
        _actors.Clear();
        _heard.Clear();
        _scene = null;
        _last = null;
    }

    private const double Inaudible = 0.012;
    private const double TogetherMilliseconds = 28;

    /// <summary>How much louder a sound must be to join one that began a frame earlier.</summary>
    private const double Louder = 1.25;

    private readonly SoundCatalog _catalog;
    private readonly List<SoundPlay> _plays = [];
    private readonly List<string> _stops = [];
    private readonly List<SoundNote> _notes = [];
    private readonly Dictionary<string, EquipmentProjectionSubject> _actors = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, (int Variant, double At, double Loudness)> _heard = new(
            comparer: StringComparer.Ordinal);
    private SoundScene? _scene;

    /// <summary>The run time of the last heard frame.</summary>
    private double? _last;

    private void Add(SoundNote note)
    {
        if (note.Due <= Scene.Now)
        {
            Emit(note: note);
        }
        else
        {
            _notes.Add(item: note);
        }
    }

    private void Emit(SoundNote note)
    {
        (double x, double y) at = note.At;
        if (note.Follows)
        {
            if (!_actors.TryGetValue(key: note.Source, value: out EquipmentProjectionSubject? actor))
            {
                return;
            }

            at = actor.At;
        }

        SoundCue cue = _catalog.Cues[note.Cue];
        double reach = SoundRank.Reach(cue: note.Cue);
        double distance = SoundSpace.Distance(from: at, to: Scene.Listener);
        double loudness = SoundSpace.Loudness(distance: distance, reach: reach, own: note.Own) * cue.Gain * note.Gain;
        (int variant, double heard, double louder) = _heard.GetValueOrDefault(key: note.Cue,
                defaultValue: (-1, double.MinValue, 0));
        if (loudness < Inaudible || Math.Abs(value: Scene.Now - heard) < TogetherMilliseconds
                && !Outdoes(note: note, loudness: loudness, heard: heard, louder: louder))
        {
            return;
        }

        variant = note.Turn is { } turn ? SoundTurn.Variant(turn: turn, count: cue.Samples.Length)
                : Random.Pick(count: cue.Samples.Length, previous: variant);
        _heard[note.Cue] = (variant, Scene.Now, loudness);
        _plays.Add(item: new SoundPlay
        {
            Cue = note.Cue,
            Sample = cue.Samples[variant],
            Source = note.Source,
            Follows = note.Follows,
            At = at,
            Own = note.Own,
            Level = cue.Gain * note.Gain * (1 - cue.Spread * Random.Next()),
            Reach = reach,
            Pitch = 1 + cue.Pitch * (2 * Random.Next() - 1),
            Skip = note.Skip,
            Rank = SoundRank.Of(cue: note.Cue) + (note.Own ? SoundRank.Own : distance < SoundRank.Close ? 1 : 0),
            Tag = note.Tag,
        });
    }

    /// <summary>
    /// Decides whether a sound is heard that another character made in the same instant. In one frame the louder one
    /// takes the other's place, because the order of the characters means nothing. One that began a frame earlier goes
    /// on, so only a clearly louder one joins it. The local survivor's own sounds always play.
    /// </summary>
    private bool Outdoes(SoundNote note, double loudness, double heard, double louder)
    {
        bool wins = note.Own || loudness > louder * (heard < Scene.Now ? Louder : 1);
        if (wins)
        {
            _ = _plays.RemoveAll(match: play => !play.Own && StringComparer.Ordinal.Equals(x: play.Cue, y: note.Cue));
        }

        return wins;
    }
}
