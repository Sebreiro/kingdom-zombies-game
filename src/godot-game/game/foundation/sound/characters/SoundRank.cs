using System;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which sounds matter when there are more than the game may play at once: damage and shots before attacks, attacks
/// before steps, steps before cloth, blood and the work of the camp, and each of them near the listener before far
/// away. The alarm bell comes before everything.
/// </summary>
internal static class SoundRank
{
    /// <summary>What the sounds of the local survivor count above the same sound of another character.</summary>
    internal const int Own = 3;

    /// <summary>The distance in subunits inside which a sound counts one above the same sound further away.</summary>
    internal const double Close = 10_000;

    /// <summary>
    /// The importance of the alarm bell. It is above every other sound, also above a wound of the local survivor (4 and
    /// <see cref="Own"/>), so the limit of the voices never takes the bell away.
    /// </summary>
    internal const int Alarm = 8;

    /// <summary>
    /// How many hearing distances the alarm bell covers. They are more than the whole map: every player hears the bell
    /// at the camp, quieter far away.
    /// </summary>
    internal const double AlarmReach = 32;

    /// <summary>
    /// Gets the importance of a cue from 0 (cloth, blood, and the work of the camp, which repeats all day) to 4
    /// (damage), and above all of them the alarm bell.
    /// </summary>
    internal static int Of(string cue)
    {
        return Family(cue: cue) switch
        {
            "hit" or "hurt" or "death" or "break" => 4,
            "zombie" => cue switch
            {
                "zombie.claw" or "zombie.hurt" or "zombie.death" or "zombie.burst" => 4,
                "zombie.attack" => 3,
                "zombie.rise" => 2,
                _ => 1,
            },
            "spit" => cue is "spit.hit" ? 4 : 3,
            "arrow" => cue is "arrow.pass" ? 2 : 4,
            "bow" => cue is "bow.draw" or "bow.letdown" ? 2 : 4,
            "kick" => cue is "kick.hit" ? 4 : 3,
            "effort" => cue is "effort.rise" ? 2 : 3,
            "swing" or "heavy" or "fall" => 3,
            "cloth" or "gear" or "blood" => 0,
            "camp" => Alarm,
            "saw" or "workshop" or "forage" => 0,
            _ => 1,
        };
    }

    /// <summary>
    /// Gets the share of the hearing distance a cue covers: small sounds do not carry, and the alarm bell covers many
    /// hearing distances.
    /// </summary>
    internal static double Reach(string cue)
    {
        return Family(cue: cue) switch
        {
            "cloth" or "gear" or "breath" or "pocket" or "eat" => 0.35,
            "bag" or "hand" or "equip" or "turn" or "forage" or "blood" => 0.5,
            "step" or "saw" or "workshop" => 0.7,
            "camp" => AlarmReach,
            _ => 1,
        };
    }

    /// <summary>
    /// Gets how many instances of a cue may sound at once: four at most (section 13.4), or as many as
    /// <c>presentation.json</c> says. The work of the camp and the blood get two, so that several buildings, foragers
    /// or wounds never add up to a wall of noise.
    /// </summary>
    internal static int Overlap(string cue, PresentationSettings? settings = null)
    {
        int limit = (settings ?? PresentationSettings.Current).EffectLimit;
        return Family(cue: cue) switch
        {
            "cloth" or "gear" or "breath" or "saw" or "workshop" or "forage" or "blood"
                    => Math.Min(val1: 2, val2: limit),
            _ => cue is "zombie.moan" ? Math.Min(val1: 3, val2: limit) : limit,
        };
    }

    private static string Family(string cue)
    {
        int dot = cue.IndexOf(value: '.', comparisonType: StringComparison.Ordinal);
        return dot < 0 ? cue : cue[..dot];
    }
}
