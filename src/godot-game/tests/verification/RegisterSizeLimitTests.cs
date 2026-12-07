using System;
using System.IO;
using System.Text.Json.Nodes;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the JSON size limits of RegisterValidator.Read (F61, decision D-44): the generated engine spans registry
/// alone has its own larger limit, and every other file keeps the general four-megabyte limit.
/// </summary>
[Trait("Tier", "1")]
public sealed class RegisterSizeLimitTests
{
    /// <summary>The spans registry, already larger than the general limit, is read and parsed.</summary>
    [Fact]
    public void Read_SpansRegistryAtCurrentSize_Parses()
    {
        string file = Path.Combine(path1: ProofProtocol.Root, path2: RegisterValidator.SpansRegistry);
        new FileInfo(fileName: file).Length.ShouldBeGreaterThan(expected: RegisterValidator.SizeLimit);
        JsonObject registry = RegisterValidator.Read(relative: RegisterValidator.SpansRegistry);
        registry["currentProducerReplay"]?["sourceSnapshots"].ShouldNotBeNull();
    }

    /// <summary>Any other file over four megabytes is refused, including other spellings of the spans path and an
    /// actual oversized file read from disk.</summary>
    [Fact]
    public void Read_OtherFileOverGeneralLimit_Refused()
    {
        RegisterValidator.SizeLimit.ShouldBe(expected: 4_000_000L);
        string[] others = ["docs/code/engine-adaptations.json", "docs/code/register.json",
            "docs/code/generated-callsite-adaptations.json", "docs/code/exemptions.json",
            "docs\\code\\engine-generated-spans.json", "./docs/code/engine-generated-spans.json",
            "DOCS/code/engine-generated-spans.json", "engine-generated-spans.json"];
        foreach (string relative in others)
        {
            Should.NotThrow(action: () => RegisterValidator.RequireSize(relative: relative, length: 4_000_000));
            Refused(relative: relative, length: 4_000_001);
        }

        string file = Path.Combine(path1: Path.GetTempPath(), path2: "register-size-" + Guid.NewGuid().ToString(
                format: "N") + ".json");
        try
        {
            File.WriteAllBytes(path: file, bytes: new byte[4_000_001]);
            Should.Throw<InvalidDataException>(actual: () => RegisterValidator.Read(relative: file)).Message
                    .ShouldBe(expected: "JSON_SIZE_LIMIT");
        }
        finally
        {
            File.Delete(path: file);
        }
    }

    /// <summary>The spans registry over its own eight-megabyte limit is refused.</summary>
    [Fact]
    public void Read_SpansRegistryOverItsLimit_Refused()
    {
        RegisterValidator.SpansSizeLimit.ShouldBe(expected: 8_000_000L);
        Should.NotThrow(action: () => RegisterValidator.RequireSize(relative: RegisterValidator.SpansRegistry,
                length: 8_000_000));
        Refused(relative: RegisterValidator.SpansRegistry, length: 8_000_001);
        Refused(relative: RegisterValidator.SpansRegistry, length: long.MaxValue);
    }

    private static void Refused(string relative, long length)
    {
        Should.Throw<InvalidDataException>(actual: () => RegisterValidator.RequireSize(relative: relative,
                length: length)).Message.ShouldBe(expected: "JSON_SIZE_LIMIT");
    }
}
