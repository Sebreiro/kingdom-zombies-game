using System;

namespace KingdomZombies.Core.Campaign.Loadout;

/// <summary>
/// Gives each zombie its own short random stream. The stream depends only on the campaign seed, the wave and the
/// place in the wave, so a restored run draws the same zombie again.
/// </summary>
internal static class SpawnRandom
{
    /// <summary>
    /// Starts the stream of one zombie. The separator keeps two keys apart whose wave ID and index would otherwise
    /// give the same text.
    /// </summary>
    internal static ReplayRandom For(int seed, string contract, string waveId, int index)
    {
        ArgumentException.ThrowIfNullOrEmpty(argument: waveId);
        uint hash = 2166136261;
        foreach (char unit in FormattableString.Invariant(formattable: $"{seed}|{waveId}|{index}"))
        {
            hash = unchecked((hash ^ unit) * 16777619);
        }

        return new ReplayRandom(seed: unchecked((int)Mixed(hash: hash)), runtimeContract: contract, drawPosition: 0);
    }

    /// <summary>
    /// Draws a number from 0 to the limit minus 1, each with the same chance. A draw in the incomplete last block is
    /// drawn again; for a small limit this practically never happens.
    /// </summary>
    internal static int Below(ReplayRandom random, int limit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: limit, other: 1);
        long complete = long.MaxValue - (long.MaxValue % limit);
        long draw;
        do
        {
            draw = random.Draw();
        }
        while (draw >= complete);
        return (int)(draw % limit);
    }

    /// <summary>
    /// Spreads every bit over the whole seed. The hashes of neighbours in a wave have equal distances, and the
    /// runtime's generator keeps such a pattern: without this step a whole wave often draws nearly the same number.
    /// </summary>
    private static uint Mixed(uint hash)
    {
        unchecked
        {
            hash = (hash ^ (hash >> 16)) * 0x85ebca6b;
            hash = (hash ^ (hash >> 13)) * 0xc2b2ae35;
            return hash ^ (hash >> 16);
        }
    }
}
