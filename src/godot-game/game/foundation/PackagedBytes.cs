using System;
using System.Linq;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation;

/// <summary>Reads a file of the game without trusting its length. It does not touch the engine.</summary>
internal static class PackagedBytes
{
    /// <summary>
    /// Gets the content of a file with the given length, which is null for a missing file. <paramref name="take"/>
    /// reads that many bytes. An empty file gives an empty array. A file above the limit gives an array with one byte
    /// more than the limit, without a read, so its reader can say that it is too large. A missing file and one that
    /// ends early give null.
    /// </summary>
    internal static byte[]? Read(ulong? length, int limit, Func<int, byte[]?> take)
    {
        if (length is not { } size)
        {
            return null;
        }

        if (size is 0 || size > (ulong)limit)
        {
            return size is 0 ? [] : new byte[limit + 1];
        }

        int expected = checked((int)size);
        return take(arg: expected) is { } bytes && bytes.Length == expected ? bytes : null;
    }

    /// <summary>Gets the largest size of a file by its path. A list of pictures is no rule file and may be larger.
    /// </summary>
    internal static int Limit(string path)
    {
        return RunDocuments.Paths.Contains(value: path, comparer: StringComparer.Ordinal)
                ? RunDocuments.MaximumDocumentBytes : MaximumListBytes;
    }

    /// <summary>The largest list of pictures that a reader takes.</summary>
    private const int MaximumListBytes = 2_097_152;
}
