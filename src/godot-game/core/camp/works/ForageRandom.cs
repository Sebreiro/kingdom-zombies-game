using System;
using System.Buffers.Binary;
using KingdomZombies.Core.Camp.Definitions;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The chance in foraging (specification 17.9, Foraging). Every draw comes from the seeded source of the host, so the
/// same run gives the same spots and the same finds, also after a save and a restore.
/// <para>
/// One draw event is the pair of the saved seed and the saved counter of the works section. Each event has its own
/// short random stream that starts at its first value, so an old run costs no more than a new one. The counter grows
/// by one for each started trip and by one for each finished search, so no two events share a stream. A trip that
/// does not start uses no event. After <see cref="LastCounter"/> the counter starts again at 0; no real run gets
/// there. The animals have a stream of their own, and this type never reads it.
/// </para>
/// </summary>
internal static class ForageRandom
{
    /// <summary>
    /// The highest value of the draw counter. It lies far above every run that can be played and far below the
    /// highest number, so that no saved value can make a step fail.
    /// </summary>
    internal const long LastCounter = 1_000_000_000_000;

    /// <summary>
    /// Makes the seed of a run from its secret, so no guest can work out the spots and the finds from the public
    /// session ID. The works section saves the seed.
    /// </summary>
    internal static int Seed(string secret)
    {
        uint hash = HashStart;
        foreach (char unit in "camp.forage:" + secret)
        {
            hash = unchecked((hash ^ unit) * HashPrime);
        }

        return unchecked((int)hash);
    }

    /// <summary>Gives the counter of the next event. It never throws.</summary>
    internal static long Next(long counter)
    {
        return counter is >= 0 and < LastCounter ? counter + 1 : 0;
    }

    /// <summary>
    /// Draws how far outside the camp border a spot lies: a whole number of subunits from the least to the greatest
    /// distance of the settings, both included.
    /// </summary>
    internal static long Distance(ForageSettings settings, int seed, long counter)
    {
        long choices = settings.MaximumSubunits - settings.MinimumSubunits + 1;
        return settings.MinimumSubunits + Stream(seed: seed, counter: counter).Draw() % choices;
    }

    /// <summary>
    /// Draws what a finished search gives: null for nothing, else the item and its amount. The first value of the
    /// stream picks nothing or a find by the weights, nothing first and then the finds in the order of the settings.
    /// The second value picks the amount from the least to the most of that find.
    /// </summary>
    internal static (string itemId, int quantity)? Find(ForageSettings settings, int seed, long counter)
    {
        ReplayRandom stream = Stream(seed: seed, counter: counter);
        long total = settings.NothingWeight;
        foreach (ForageFind find in settings.Finds)
        {
            total += find.Weight;
        }

        long pick = stream.Draw() % total - settings.NothingWeight;
        foreach (ForageFind find in settings.Finds)
        {
            if (pick < 0)
            {
                break;
            }

            if (pick < find.Weight)
            {
                long amounts = (long)find.Maximum - find.Minimum + 1;
                return (find.ItemId, find.Minimum + (int)(stream.Draw() % amounts));
            }

            pick -= find.Weight;
        }

        return null;
    }

    private const uint HashStart = 2166136261;
    private const uint HashPrime = 16777619;

    /// <summary>
    /// Opens the stream of one event at its first value. Its seed is a hash over the four bytes of the run seed and
    /// the eight bytes of the counter, the lowest byte first in both.
    /// </summary>
    private static ReplayRandom Stream(int seed, long counter)
    {
        Span<byte> key = stackalloc byte[sizeof(int) + sizeof(long)];
        BinaryPrimitives.WriteInt32LittleEndian(destination: key, value: seed);
        BinaryPrimitives.WriteInt64LittleEndian(destination: key[sizeof(int)..], value: counter);
        uint hash = HashStart;
        foreach (byte unit in key)
        {
            hash = unchecked((hash ^ unit) * HashPrime);
        }

        return new ReplayRandom(seed: unchecked((int)hash), runtimeContract: ReplayRandom.PinnedRuntimeContract,
                drawPosition: 0);
    }
}
