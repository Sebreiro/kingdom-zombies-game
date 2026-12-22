using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the list of the generated sounds: the game knows every one, and a broken file never plays.
/// </summary>
[Trait("Tier", "1")]
public sealed class SoundCatalogTests
{
    /// <summary>The game names every generated cue, piece and bed, and asks for no other.</summary>
    [Fact]
    public void Catalog_PackagedDocument_HoldsExactlyTheSoundsTheGamePlays()
    {
        SoundCatalog catalog = SoundCatalogReader.Read(document: Document());
        catalog.Cues.Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: SoundCues.All.Order(
                comparer: StringComparer.Ordinal));
        catalog.Music.Keys.ShouldBe(expected: SoundCues.Music, ignoreOrder: true);
        catalog.Ambience.Keys.ShouldBe(expected: SoundCues.Ambience, ignoreOrder: true);
        catalog.Cues.Values.ShouldAllBe(elementPredicate: cue => cue.Samples.Length >= 3 && cue.Gain > 0);
        SoundCues.All.ShouldAllBe(elementPredicate: cue => SoundRank.Overlap(cue: cue) >= 1
                && SoundRank.Overlap(cue: cue) <= 4 && SoundRank.Of(cue: cue) >= 0 && SoundRank.Reach(cue: cue) > 0);
    }

    /// <summary>Every packaged file has the bytes the document names, and one changed byte is refused.</summary>
    [Fact]
    public void Catalog_PackagedFiles_MatchTheirHashes()
    {
        SoundCatalog catalog = SoundCatalogReader.Read(document: Document());
        foreach (SoundFile file in catalog.Music.Values.Concat(second: catalog.Ambience.Values)
                .Select(selector: loop => loop.File).Append(element: catalog.Bank))
        {
            byte[] bytes = File.ReadAllBytes(path: Packaged(path: file.Path));
            Should.NotThrow(action: () => SoundCatalogReader.Verify(file: file, bytes: bytes));
            bytes[^1] ^= 1;
            Should.Throw<InvalidDataException>(actual: () => SoundCatalogReader.Verify(file: file, bytes: bytes))
                    .Message.ShouldBe(expected: "SOUND_FILE " + file.Path);
            Should.Throw<InvalidDataException>(actual: () => SoundCatalogReader.Verify(file: file,
                    bytes: bytes.AsSpan(start: 1)));
        }
    }

    /// <summary>A document that lost a cue or names a place outside its file is refused.</summary>
    [Theory]
    [InlineData("empty")]
    [InlineData("syntax")]
    [InlineData("identity")]
    [InlineData("lost-cue")]
    [InlineData("lost-music")]
    [InlineData("double-cue")]
    [InlineData("outside")]
    [InlineData("loud")]
    [InlineData("path")]
    [InlineData("loop")]
    [InlineData("no-variant")]
    public void Catalog_BrokenDocument_IsRefused(string fault)
    {
        JsonNode root = JsonNode.Parse(utf8Json: Document()) ?? throw new InvalidDataException();
        JsonArray cues = root["cues"]?.AsArray() ?? throw new InvalidDataException();
        JsonArray music = root["music"]?.AsArray() ?? throw new InvalidDataException();
        JsonNode cue = cues[0] ?? throw new InvalidDataException();
        JsonNode piece = music[0] ?? throw new InvalidDataException();
        JsonNode bank = root["bank"] ?? throw new InvalidDataException();
        switch (fault)
        {
            case "identity":
                root["id"] = "other";
                break;
            case "lost-cue":
                cues.RemoveAt(index: 0);
                break;
            case "lost-music":
                music.RemoveAt(index: 0);
                break;
            case "double-cue":
                cues.Add(item: cue.DeepClone());
                break;
            case "outside":
                bank["bytes"] = 4_000;
                break;
            case "loud":
                cue["gain"] = 1.5;
                break;
            case "path":
                bank["path"] = "user://character.res";
                break;
            case "loop":
                piece["loopStart"] = piece["loopEnd"]?.DeepClone();
                break;
            case "no-variant":
                cue["samples"] = new JsonArray();
                break;
        }

        byte[] document = fault switch
        {
            "empty" => [],
            "syntax" => "{"u8.ToArray(),
            _ => System.Text.Encoding.UTF8.GetBytes(s: root.ToJsonString()),
        };
        Should.Throw<InvalidDataException>(actual: () => SoundCatalogReader.Read(document: document)).Message
                .ShouldStartWith(expected: "SOUND_CATALOG");
    }

    private static byte[] Document()
    {
        return File.ReadAllBytes(path: Packaged(path: SoundCatalogReader.DocumentPath));
    }

    private static string Packaged(string path)
    {
        return Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game", path3: path);
    }
}
