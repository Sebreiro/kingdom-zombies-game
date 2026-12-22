using System;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which sounds matter when there are more than the game may play at once: damage and shots before attacks, attacks
/// before steps, steps before cloth, and each of them near the listener before far away.
/// </summary>
internal static class SoundRank
{
    /// <summary>What the sounds of the local survivor count above the same sound of another character.</summary>
    internal const int Own = 3;

    /// <summary>The distance in subunits inside which a sound counts one above the same sound further away.</summary>
    internal const double Close = 10_000;

    /// <summary>Gets the importance of a cue from 0 (cloth) to 4 (damage).</summary>
    internal static int Of(string cue)
    {
        return Family(cue: cue) switch
        {
            "hit" or "hurt" or "death" or "break" => 4,
            "zombie" => cue switch
            {
                "zombie.claw" or "zombie.hurt" or "zombie.death" or "zombie.burst" => 4,
                "zombie.attack" => 3,
                _ => 1,
            },
            "spit" => cue is "spit.hit" ? 4 : 3,
            "arrow" => cue is "arrow.pass" ? 2 : 4,
            "bow" => cue is "bow.draw" or "bow.letdown" ? 2 : 4,
            "swing" or "effort" => 3,
            "cloth" or "gear" => 0,
            _ => 1,
        };
    }

    /// <summary>Gets the share of the hearing distance a cue covers: small sounds do not carry.</summary>
    internal static double Reach(string cue)
    {
        return Family(cue: cue) switch
        {
            "cloth" or "gear" or "breath" or "pocket" or "eat" => 0.35,
            "bag" or "hand" or "equip" or "turn" => 0.5,
            "step" => 0.7,
            _ => 1,
        };
    }

    /// <summary>Gets how many instances of a cue may sound at once: four at most (section 13.4).</summary>
    internal static int Overlap(string cue)
    {
        return Family(cue: cue) switch
        {
            "cloth" or "gear" or "breath" => 2,
            _ => cue is "zombie.moan" ? 3 : MaximumOverlap,
        };
    }

    private const int MaximumOverlap = 4;

    private static string Family(string cue)
    {
        int dot = cue.IndexOf(value: '.', comparisonType: StringComparison.Ordinal);
        return dot < 0 ? cue : cue[..dot];
    }
}
