using System;
using System.IO;
using System.Linq;
using System.Text;
using KingdomZombies.Core;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Loads the pack that the game ships, with the reader of the inspection hub.</summary>
[Trait("Tier", "1")]
public sealed class DeliveredPackTests
{
    /// <summary>
    /// Every delivered output loads. The only messages left are those of the acceptance that a person gives.
    /// </summary>
    [Fact]
    public void Load_DeliveredPack_HasEveryOutput()
    {
        var pack = ContentPack.Load(index: Read(path: "content/pack-index.json"),
                expectations: Read(path: ContentPack.ExpectedPath), read: Read);
        pack.Diagnostics.Where(predicate: error => !error.Contains(value: "field acceptance",
                comparisonType: StringComparison.Ordinal)).ShouldBeEmpty();
        pack.Expected.Keys.Except(second: pack.Entries.Keys, comparer: StringComparer.Ordinal).ShouldBeEmpty();
    }

    /// <summary>The two text tables have one row for each text, so they may hold more rows than another list.</summary>
    [Theory]
    [InlineData("content/text/en.json", 4096)]
    [InlineData("content/text/expanded.json", 4096)]
    [InlineData("content/text/En.json", 1024)]
    [InlineData("content/config/items.json", 1024)]
    [InlineData("", 1024)]
    public void Parse_LongestList_IsAcceptedAndOneRowMoreIsNot(string path, int limit)
    {
        PackFields.Parse(bytes: List(count: limit), path: path).Dispose();
        Should.Throw<FormatException>(actual: () => PackFields.Parse(bytes: List(count: limit + 1), path: path))
                .Message.ShouldContain(expected: "collection exceeds");
    }

    private static byte[] List(int count)
    {
        return Encoding.UTF8.GetBytes(s: "{\"rows\":[" + string.Join(separator: ',',
                values: Enumerable.Repeat(element: 0, count: count)) + "]}");
    }

    private static byte[]? Read(string path)
    {
        string file = Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/" + path);
        return File.Exists(path: file) ? File.ReadAllBytes(path: file) : null;
    }
}
