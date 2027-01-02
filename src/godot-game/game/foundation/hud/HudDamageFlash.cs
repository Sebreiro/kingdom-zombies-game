using System;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The red edges of the screen after a hit. A new hit lights them fully, and they fade within a quarter of a second.
/// They depend on the state of the own survivor alone and never on a sound.
/// </summary>
internal sealed class HudDamageFlash
{
    internal const long Milliseconds = 250;

    /// <summary>Starts the flash when the new state shows a hit that the one before did not have.</summary>
    internal void Observe(FoundationHudState? previous, FoundationHudState next, long now)
    {
        if (FoundationHudState.ShowsDamage(previous: previous, next: next))
        {
            _until = now + Milliseconds;
        }
    }

    /// <summary>Gets how strong the flash is, from 1 to 0. At 0 nothing shows.</summary>
    internal float Strength(long now)
    {
        return Math.Clamp(value: (float)(_until - now) / Milliseconds, min: 0, max: 1);
    }

    internal void Clear()
    {
        _until = 0;
    }

    private long _until;
}
