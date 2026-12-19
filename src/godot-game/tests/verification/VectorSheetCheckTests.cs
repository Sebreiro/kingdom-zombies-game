using System;
using System.IO;
using System.Text;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Verifies the check a vector character sheet passes before the content index accepts it: the sheet draws only
/// from itself.
/// </summary>
[Trait("Tier", "1")]
public sealed class VectorSheetCheckTests
{
    /// <summary>A sheet that only uses its own definitions is accepted.</summary>
    [Fact]
    public void Sheet_UsingOnlyItsOwnDefinitions_IsAccepted()
    {
        Should.NotThrow(action: () => CompletedIndexReader.CompletedVector(bytes: Sheet(body:
                "<defs><linearGradient id=\"g\"/></defs><path fill=\"url(#g)\" d=\"M0 0L4 4\"/>")));
    }

    /// <summary>Every tracked character sheet passes the check.</summary>
    [Fact]
    public void Sheet_TrackedCharacterSheets_AreAccepted()
    {
        string folder = Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/assets/characters/rig");
        string[] sheets = Directory.GetFiles(path: folder, searchPattern: "*.svg");
        sheets.Length.ShouldBe(expected: 9);
        foreach (string sheet in sheets)
        {
            Should.NotThrow(action: () => CompletedIndexReader.CompletedVector(bytes: File.ReadAllBytes(path: sheet)));
        }
    }

    /// <summary>A sheet that could run code or reach outside itself is refused.</summary>
    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<image width=\"4\" height=\"4\"/>")]
    [InlineData("<use xlink:href=\"other.svg#a\"/>")]
    [InlineData("<foreignObject><p/></foreignObject>")]
    [InlineData("<s:foreignObject/>")]
    [InlineData("<style>@import 'a.css';</style>")]
    [InlineData("<style>@\\69mport 'a.css';</style>")]
    [InlineData("<path fill=\"url(http://example.invalid/a.svg#g)\"/>")]
    [InlineData("<path fill=\"URL( #g)\"/>")]
    [InlineData("<path fill=\"&#117;rl(http://example.invalid/a.svg)\"/>")]
    [InlineData("<path fill=\"url(\"/>")]
    public void Sheet_ReachingOutsideItself_IsRefused(string body)
    {
        Should.Throw<FormatException>(actual: () => CompletedIndexReader.CompletedVector(bytes: Sheet(body: body)));
    }

    /// <summary>A document type, a text that is not a vector sheet and an oversized sheet are refused.</summary>
    [Fact]
    public void Sheet_NotABoundedVectorSheet_IsRefused()
    {
        Should.Throw<FormatException>(actual: () => CompletedIndexReader.CompletedVector(bytes:
                Encoding.UTF8.GetBytes(s: "<!DOCTYPE svg><svg xmlns=\"http://www.w3.org/2000/svg\"/>")));
        Should.Throw<FormatException>(actual: () => CompletedIndexReader.CompletedVector(bytes:
                Encoding.UTF8.GetBytes(s: "<html/>")));
        Should.Throw<FormatException>(actual: () => CompletedIndexReader.CompletedVector(bytes:
                Sheet(body: new string(c: ' ', count: 8 * 1024 * 1024))));
    }

    private static byte[] Sheet(string body)
    {
        return Encoding.UTF8.GetBytes(s: "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 4 4\">" + body
                + "</svg>");
    }
}
