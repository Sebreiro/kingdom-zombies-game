using System;

namespace KingdomZombies.Foundation.Sound;

/// <summary>
/// Owns the volumes in use. A change is applied at once and saved when the player has settled for
/// <see cref="SettleMilliseconds"/> or leaves the sound page, so a dragged slider does not write a file per step.
/// </summary>
internal sealed class SoundSettings
{
    internal const long SettleMilliseconds = 500;

    /// <summary>Starts with the defaults, applied; <paramref name="apply"/> sets the volume buses.</summary>
    internal SoundSettings(SoundVolumes defaults, Action<SoundVolumes> apply)
    {
        Defaults = defaults;
        Current = defaults;
        _apply = apply;
        _apply(obj: defaults);
    }

    internal SoundVolumes Current { get; private set; }

    internal SoundVolumes Defaults { get; }

    /// <summary>Gets whether the last save failed; the volumes stay in use until the game closes.</summary>
    internal bool SaveFailed { get; private set; }

    /// <summary>
    /// Gets or sets the callback raised after each change of the effects percentage. It is the place for a short
    /// sample that lets the player hear the new volume.
    /// </summary>
    internal Action? EffectsChanged { get; set; }

    /// <summary>
    /// Restores the saved volumes and keeps the file for later saves. A change that still waits is first written to the
    /// file of the profile before. When that fails, the change is lost with the profile that the player left, and the
    /// new one shows no error about it.
    /// </summary>
    internal void Restore(SoundPreferenceFile file)
    {
        Save();
        _file = file;
        _changedAt = null;
        _unsaved = false;
        SaveFailed = false;
        Current = file.Read(defaults: Defaults);
        _apply(obj: Current);
    }

    internal void Change(SoundVolumes volumes, long now)
    {
        if (volumes == Current)
        {
            return;
        }

        bool effects = volumes.Effects != Current.Effects;
        Current = volumes;
        _changedAt = now;
        _unsaved = true;
        _apply(obj: volumes);
        if (effects)
        {
            EffectsChanged?.Invoke();
        }
    }

    /// <summary>Saves a change once no other change followed for the settle time.</summary>
    internal void Tick(long now)
    {
        if (_changedAt is { } changed && now - changed >= SettleMilliseconds)
        {
            Save();
        }
    }

    /// <summary>
    /// Saves an unsaved change now. A failed save is tried again after the next change or by the next call, not on
    /// every frame.
    /// </summary>
    internal void Save()
    {
        _changedAt = null;
        if (_unsaved && _file is not null)
        {
            _unsaved = !_file.Write(volumes: Current);
            SaveFailed = _unsaved;
        }
    }

    private readonly Action<SoundVolumes> _apply;
    private SoundPreferenceFile? _file;
    private long? _changedAt;
    private bool _unsaved;
}
