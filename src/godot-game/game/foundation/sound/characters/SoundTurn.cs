using System;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which variant of a work sound plays in which turn of the work, for example in which stroke of the saw. It follows
/// from the number of the turn alone, so every player hears the same variant and no random number is used up.
/// <para>
/// The turns go in rounds of as many turns as there are variants. A round begins with the variant after the first one
/// of the last round, and each next turn goes on by two less than the number of variants. With five variants this is
/// 0 3 1 4 2, then 1 4 2 0 3, and so on. Inside a round two turns in a row differ by that step, which is never a whole
/// round. The last variant of a round is the second one after its first, and the next round begins with the first one
/// after it, so the border has no repeat either. An odd number of variants uses each of them once in every round.
/// </para>
/// </summary>
internal static class SoundTurn
{
    /// <summary>Gets the place of the variant for a turn that is not below 0; with one or two variants they just
    /// alternate.</summary>
    internal static int Variant(long turn, int count)
    {
        if (count < 3)
        {
            return (int)(turn % Math.Max(val1: 1, val2: count));
        }

        long round = turn / count;
        long place = turn % count;
        return (int)((round + place * (count - 2)) % count);
    }
}
