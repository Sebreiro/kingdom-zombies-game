using System;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// The random choices of the sounds: a SplitMix64 stream of its own, so a sound never uses up a number of the game's
/// stream, and the same seed always gives the same sounds.
/// </summary>
internal sealed class SoundRandom
{
    internal SoundRandom(ulong seed)
    {
        _state = seed;
    }

    /// <summary>Gets the next number from 0 up to but not including 1.</summary>
    internal double Next()
    {
        _state = unchecked(_state + 0x9E3779B97F4A7C15UL);
        ulong mixed = unchecked((_state ^ (_state >> 30)) * 0xBF58476D1CE4E5B9UL);
        mixed = unchecked((mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL);
        return ((mixed ^ (mixed >> 31)) >> 11) * (1.0 / (1UL << 53));
    }

    internal double Between(double low, double high)
    {
        return low + (high - low) * Next();
    }

    internal bool Chance(double share)
    {
        return Next() < share;
    }

    /// <summary>Gets one of <paramref name="count"/> places, never the previous one when there is a choice.</summary>
    internal int Pick(int count, int previous)
    {
        if (count <= 1)
        {
            return 0;
        }

        bool avoid = previous >= 0 && previous < count;
        int index = Math.Min(val1: (int)(Next() * (avoid ? count - 1 : count)), val2: count - 1);
        return avoid && index >= previous ? index + 1 : index;
    }

    private ulong _state;
}
