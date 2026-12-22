using System;
using System.IO;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the check a binary engine resource, such as the generated sounds, passes before the content index
/// accepts it.
/// </summary>
[Trait("Tier", "1")]
public sealed class BinaryResourceCheckTests
{
    /// <summary>Every packaged sound file has the engine's binary resource header.</summary>
    [Fact]
    public void Resource_PackagedSounds_AreAccepted()
    {
        string[] files = Directory.GetFiles(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/assets/audio"), searchPattern: "*.res");
        files.Length.ShouldBe(expected: 6);
        foreach (string file in files)
        {
            Should.NotThrow(action: () => CompletedIndexReader.CompletedBinary(bytes: File.ReadAllBytes(path: file)));
        }
    }

    /// <summary>A file of another kind, a compressed resource and an empty one are refused.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("RSR")]
    [InlineData("RSCC0000")]
    [InlineData("RIFF0000")]
    [InlineData("[gd_resource]")]
    public void Resource_OfAnotherKind_IsRefused(string start)
    {
        Should.Throw<FormatException>(actual: () => CompletedIndexReader.CompletedBinary(
                bytes: System.Text.Encoding.ASCII.GetBytes(s: start))).Message.ShouldBe(
                        expected: "actual native binary resource required");
    }
}
