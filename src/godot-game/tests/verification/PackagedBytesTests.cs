using System;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a file of the game above its limit never gets memory for its content.</summary>
[Trait("Tier", "1")]
public sealed class PackagedBytesTests
{
    /// <summary>
    /// A file up to the limit is read once and whole. A larger one is not read: one byte more than the limit says to
    /// the reader of the file that it is too large. Also a length that no array can have is only a number here.
    /// </summary>
    [Theory]
    [InlineData(0UL, 0, 0)]
    [InlineData(1UL, 1, 1)]
    [InlineData(16UL, 16, 1)]
    [InlineData(17UL, 17, 0)]
    [InlineData(ulong.MaxValue, 17, 0)]
    public void Read_AnyLength_TakesAtMostTheLimit(ulong length, int expected, int reads)
    {
        int asked = 0;
        byte[] bytes = PackagedBytes.Read(length: length, limit: 16, take: count =>
        {
            asked++;
            return [.. Enumerable.Repeat(element: (byte)7, count: count)];
        }).ShouldNotBeNull();
        bytes.Length.ShouldBe(expected: expected);
        asked.ShouldBe(expected: reads);
        bytes.ShouldAllBe(elementPredicate: value => value == (reads == 1 ? 7 : 0));
    }

    /// <summary>A file that is missing, that ends early or that cannot be read gives nothing.</summary>
    [Fact]
    public void Read_MissingOrShort_GivesNull()
    {
        PackagedBytes.Read(length: null, limit: 16, take: _ => throw new InvalidOperationException()).ShouldBeNull();
        PackagedBytes.Read(length: 9, limit: 16, take: _ => new byte[8]).ShouldBeNull();
        PackagedBytes.Read(length: 9, limit: 16, take: _ => null).ShouldBeNull();
    }

    /// <summary>
    /// A rule file has the small limit. The lists of pictures come through the same source, and each delivered one has
    /// room, so the limit keeps no file of the game away.
    /// </summary>
    [Fact]
    public void Limit_DeliveredFiles_HaveRoom()
    {
        RunDocuments.Paths.ShouldAllBe(elementPredicate: path => PackagedBytes.Limit(path: path)
                == RunDocuments.MaximumDocumentBytes);
        string game = Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game");
        string[] packs = [.. Directory.GetFiles(path: Path.Combine(path1: game, path2: "content/packs"),
                searchPattern: "*.json").Select(selector: file => "content/packs/" + Path.GetFileName(path: file))];
        packs.ShouldNotBeEmpty();
        foreach (string path in packs.Concat(second: RunDocuments.Paths))
        {
            new FileInfo(fileName: Path.Combine(path1: game, path2: path)).Length.ShouldBeLessThanOrEqualTo(
                    expected: PackagedBytes.Limit(path: path), customMessage: path);
        }
    }
}
