using System;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Owns the picture switches in use on this computer. Every change is in use and saved at once.</summary>
internal sealed class PictureSettings
{
    /// <summary>Starts with the defaults, applied; <paramref name="apply"/> sets the effects of the fight.</summary>
    internal PictureSettings(PictureSwitches defaults, Action<PictureSwitches> apply)
    {
        _defaults = defaults;
        _apply = apply;
        Current = defaults;
        _apply(obj: defaults);
    }

    internal PictureSwitches Current { get; private set; }

    /// <summary>Gets whether the last save failed; the switches stay in use until the game closes.</summary>
    internal bool SaveFailed { get; private set; }

    /// <summary>Restores the saved switches and keeps the file for later saves.</summary>
    internal void Restore(PicturePreferenceFile file)
    {
        _file = file;
        SaveFailed = false;
        Current = file.Read(defaults: _defaults);
        _apply(obj: Current);
    }

    internal void Change(PictureSwitches switches)
    {
        Current = switches;
        _apply(obj: switches);
        SaveFailed = _file?.Write(switches: switches) == false;
    }

    private readonly PictureSwitches _defaults;
    private readonly Action<PictureSwitches> _apply;
    private PicturePreferenceFile? _file;
}
