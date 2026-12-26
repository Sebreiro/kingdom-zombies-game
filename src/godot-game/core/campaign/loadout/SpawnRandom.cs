using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace KingdomZombies.Core.Campaign.Loadout;

/// <summary>
/// Gives each zombie its own short random stream. The stream depends only on the secret of the campaign, the wave
/// and the place in the wave, so a restored run draws the same zombie again. Everybody sees a part of what a zombie
/// draws. The start of a stream is a SHA-256, so whoever finds it still knows neither the secret nor the start of
/// another stream.
/// </summary>
internal static class SpawnRandom
{
    /// <summary>
    /// Starts the stream of one zombie. The separators keep two keys apart whose wave ID and index would otherwise give
    /// the same text.
    /// </summary>
    internal static ReplayRandom For(string secret, string contract, string waveId, int index)
    {
        ArgumentException.ThrowIfNullOrEmpty(argument: secret);
        ArgumentException.ThrowIfNullOrEmpty(argument: waveId);
        byte[] hash = SHA256.HashData(source: Encoding.UTF8.GetBytes(s: FormattableString.Invariant(
                formattable: $"KingdomZombies.zombie|{secret}|{waveId}|{index}")));
        return new ReplayRandom(seed: BinaryPrimitives.ReadInt32BigEndian(source: hash), runtimeContract: contract,
                drawPosition: 0);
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
}
