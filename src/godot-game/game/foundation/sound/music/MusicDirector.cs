using KingdomZombies.Foundation.Sound.Library;

namespace KingdomZombies.Foundation.Sound.Music;

/// <summary>
/// Chooses the music and the outdoor bed. By day and by night a piece of its own plays; danger brings the tense one
/// quickly, and it leaves slowly after a few calm seconds, so a fight with short breaks keeps its music. The start
/// menu has the calm night piece and no outdoor sound.
/// </summary>
internal sealed class MusicDirector
{
    internal const double DaySeconds = 7;
    internal const double AlarmSeconds = 2.5;
    internal const double CalmSeconds = 6;
    internal const double AmbienceSeconds = 8;
    internal const double MenuSeconds = 3;

    internal SoundFader Music { get; } = new(loops: SoundCues.Music);

    internal SoundFader Ambience { get; } = new(loops: SoundCues.Ambience);

    internal void Advance(MusicMoment moment, double delta)
    {
        _calm = moment.Danger ? 0 : _calm + delta;
        _tense = moment.Running && (moment.Danger || _tense && _calm < CalmSeconds);
        string piece = _tense ? SoundCues.MusicTension
                : !moment.Running || moment.Night ? SoundCues.MusicNight : SoundCues.MusicDay;
        double fade = _tense ? AlarmSeconds : moment.Running ? DaySeconds : MenuSeconds;
        Music.Advance(target: piece, fade: fade, delta: delta);
        Ambience.Advance(target: !moment.Running ? null : moment.Night ? SoundCues.AmbienceNight
                : SoundCues.AmbienceDay, fade: moment.Running ? AmbienceSeconds : MenuSeconds, delta: delta);
    }

    private double _calm;
    private bool _tense;
}
