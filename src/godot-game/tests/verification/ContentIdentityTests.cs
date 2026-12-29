using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Network;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>The identity of the content covers what every player must have alike, and nothing else.</summary>
[Trait("Tier", "1")]
public sealed class ContentIdentityTests
{
    /// <summary>
    /// The tracked list counts 95 files: 49 pictures, sounds and fonts, and 46 tables. Rules, texts, schemas, tests and
    /// the lists of the tools are not among them.
    /// </summary>
    [Fact]
    public void Lines_TrackedIndex_CountTheSharedContent()
    {
        string[] lines = ContentIdentity.Lines(packIndex: _index);
        lines.Length.ShouldBe(expected: 95);
        lines.Count(predicate: line => line.StartsWith(value: "src/godot-game/assets/",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 49);
        lines.Count(predicate: line => line.StartsWith(value: "src/godot-game/content/",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 46);
        lines.ShouldBe(expected: lines.Order(comparer: StringComparer.Ordinal));
        lines.ShouldAllBe(elementPredicate: line => line.LastIndexOf(value: ' ') == line.Length - 65);
        ContentIdentity.Of(packIndex: _index).ShouldMatch(regexPattern: "^[0-9a-f]{64}$");
    }

    /// <summary>A changed picture or table changes the identity.</summary>
    [Theory]
    [InlineData("src/godot-game/assets/common/bow.png")]
    [InlineData("src/godot-game/assets/world/ground.svg")]
    [InlineData("src/godot-game/content/world/map.json")]
    [InlineData("src/godot-game/content/packs/world.json")]
    public void Of_CountedFileChanged_Differs(string path)
    {
        ContentIdentity.Of(packIndex: Changed(path: path)).ShouldNotBe(expected: ContentIdentity.Of(packIndex: _index),
                comparer: StringComparer.Ordinal);
    }

    /// <summary>The host sends its rules, and each player reads his own texts, so both may differ.</summary>
    [Theory]
    [InlineData("src/godot-game/content/config/run.json")]
    [InlineData("src/godot-game/content/config/session-save.json")]
    [InlineData("src/godot-game/content/text/en.json")]
    [InlineData("src/godot-game/content/schema/fields-world.json")]
    [InlineData("src/godot-game/content/packs/text-data.json")]
    [InlineData("src/godot-game/inspection/ItemsWeaponsPreview.tscn")]
    [InlineData("docs/content/fields.md")]
    public void Of_OtherFileChanged_StaysTheSame(string path)
    {
        ContentIdentity.Of(packIndex: Changed(path: path)).ShouldBe(expected: ContentIdentity.Of(packIndex: _index));
    }

    /// <summary>The order of the entries is a matter of the tool that writes the list.</summary>
    [Fact]
    public void Of_OtherOrder_StaysTheSame()
    {
        JsonObject root = Root();
        JsonNode?[] files = [.. root["files"].ShouldNotBeNull().AsArray().Select(selector: file => file?.DeepClone())
                .Reverse()];
        root["files"] = new JsonArray(items: files);
        ContentIdentity.Of(packIndex: Bytes(root: root)).ShouldBe(expected: ContentIdentity.Of(packIndex: _index));
    }

    /// <summary>A missing or broken list is refused and never gives an identity.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"files\":[]}")]
    [InlineData("{\"files\":[{\"path\":\"a\"}]}")]
    [InlineData("{\"files\":3}")]
    public void Of_BrokenIndex_IsRefused(string text)
    {
        Should.Throw<InvalidDataException>(actual: () => ContentIdentity.Of(packIndex: Encoding.UTF8.GetBytes(
                s: text))).Message.ShouldStartWith(expected: "CONTENT_IDENTITY_");
    }

    private static readonly byte[] _index = File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
            path2: "src/godot-game/game/content/pack-index.json"));

    private static byte[] Changed(string path)
    {
        JsonObject root = Root();
        JsonNode file = root["files"].ShouldNotBeNull().AsArray().Single(predicate: row => StringComparer.Ordinal
                .Equals(x: row?["path"]?.GetValue<string>(), y: path)).ShouldNotBeNull();
        file["sha256"] = new string(c: 'f', count: 64);
        return Bytes(root: root);
    }

    private static JsonObject Root()
    {
        return JsonNode.Parse(utf8Json: _index).ShouldNotBeNull().AsObject();
    }

    private static byte[] Bytes(JsonObject root)
    {
        return JsonSerializer.SerializeToUtf8Bytes(value: root);
    }
}
