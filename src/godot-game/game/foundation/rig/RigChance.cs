namespace KingdomZombies.Foundation.Rig;

/// <summary>Repeatable chance for the small things an actor does now and then: the same on every machine.</summary>
internal static class RigChance
{
    /// <summary>Gets a number from 0 to below 1 for one numbered moment of one actor.</summary>
    internal static double Of(long moment, double offset, int kind)
    {
        ulong value = unchecked(((ulong)moment * 0x9E3779B97F4A7C15) + ((ulong)(offset * 1000) * 0xBF58476D1CE4E5B9)
                + ((ulong)kind * 0x94D049BB133111EB));
        value = unchecked((value ^ (value >> 30)) * 0xBF58476D1CE4E5B9);
        value = unchecked((value ^ (value >> 27)) * 0x94D049BB133111EB);
        return ((value ^ (value >> 31)) >> 11) / (double)(1UL << 53);
    }
}
