using System;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// The table of the sounding voices. At most 24 gameplay sounds play at once and at most four of the same effect
/// (section 13.4), or as many as <c>presentation.json</c> says. A new sound that finds no place takes the one of the
/// least important voice, or stays silent when it is the least important itself: damage near the listener therefore
/// always wins over a distant step.
/// </summary>
internal sealed class SoundVoices
{
    /// <summary>Creates a silent table with the settings in use, or with others.</summary>
    internal SoundVoices(PresentationSettings? settings = null)
    {
        _settings = settings ?? PresentationSettings.Current;
        _slots = new (string? Cue, int Rank, double Loudness, double At)[_settings.SoundLimit];
    }

    /// <summary>Gets the limit for all gameplay sounds together, the camp's included.</summary>
    internal static int Maximum => PresentationSettings.Current.SoundLimit;

    internal int Count
    {
        get
        {
            int count = 0;
            foreach ((string? cue, _, _, _) in _slots)
            {
                count += cue is null ? 0 : 1;
            }

            return count;
        }
    }

    /// <summary>
    /// Finds the place of a new sound under a limit, ending the voice that has it. Null means that the sound does not
    /// play. <paramref name="loudness"/> is its volume at the listener.
    /// </summary>
    internal int? Admit(string cue, int rank, double loudness, double now, int limit)
    {
        int same = Same(cue: cue) >= SoundRank.Overlap(cue: cue, settings: _settings) ? Weakest(cue: cue) : -1;
        int slot = same >= 0 ? same : Count >= Math.Min(val1: limit, val2: _slots.Length) ? Weakest(cue: null)
                : Array.FindIndex(array: _slots, match: voice => voice.Cue is null);
        if (slot < 0 || _slots[slot].Cue is not null
                && Compare(voice: _slots[slot], rank: rank, loudness: loudness) > 0)
        {
            return null;
        }

        _slots[slot] = (cue, rank, loudness, now);
        return slot;
    }

    /// <summary>Gives back the place of a voice that has ended.</summary>
    internal void Release(int slot)
    {
        _slots[slot] = default;
    }

    /// <summary>Gets the place of the voice that must end to meet a lower limit, or null when it is met.</summary>
    internal int? Excess(int limit)
    {
        return Count > limit ? Weakest(cue: null) : null;
    }

    private readonly PresentationSettings _settings;
    private readonly (string? Cue, int Rank, double Loudness, double At)[] _slots;

    /// <summary>Compares a voice with a new sound: the rank first, then how loud they are.</summary>
    private static int Compare((string? Cue, int Rank, double Loudness, double At) voice, int rank, double loudness)
    {
        return voice.Rank != rank ? voice.Rank.CompareTo(value: rank)
                : voice.Loudness > loudness * 1.25 ? 1 : 0;
    }

    private int Same(string cue)
    {
        int count = 0;
        foreach ((string? sounding, _, _, _) in _slots)
        {
            count += StringComparer.Ordinal.Equals(x: sounding, y: cue) ? 1 : 0;
        }

        return count;
    }

    private int Weakest(string? cue)
    {
        int weakest = -1;
        for (int slot = 0; slot < _slots.Length; slot++)
        {
            (string? sounding, int rank, double loudness, double at) = _slots[slot];
            if (sounding is null || cue is not null && !StringComparer.Ordinal.Equals(x: sounding, y: cue))
            {
                continue;
            }

            if (weakest < 0 || (rank, loudness, at).CompareTo(other: (_slots[weakest].Rank,
                    _slots[weakest].Loudness, _slots[weakest].At)) < 0)
            {
                weakest = slot;
            }
        }

        return weakest;
    }
}
