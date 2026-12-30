using System;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Fight;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Checks the packaged numbers of the fight effects and that a wrong one is refused by its name.</summary>
[Trait("Tier", "1")]
public sealed class FightNumbersTests
{
    /// <summary>
    /// Times become milliseconds. The field <c>effects.bloodParticles</c> tells the truth: it is the limit of the
    /// drops.
    /// </summary>
    [Fact]
    public void Parse_PackagedDocument_GivesTheNumbers()
    {
        FightNumbers numbers = FightSamples.Packaged();
        JsonNode effects = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull()["effects"]
                .ShouldNotBeNull();
        numbers.Drops.Limit.ShouldBe(expected: effects["bloodParticles"].ShouldNotBeNull().GetValue<int>());
        numbers.Drops.Limit.ShouldBeGreaterThan(expected: 0);
        effects["dismemberment"].ShouldNotBeNull().GetValue<bool>().ShouldBeFalse();
        numbers.HitPause.ShouldBe(expected: 70);
        numbers.Kick.Length.ShouldBe(expected: 150);
        numbers.Person.Red.ShouldBeGreaterThan(expected: numbers.Zombie.Red);
        numbers.Acid.Green.ShouldBeGreaterThan(expected: numbers.Acid.Red);
    }

    /// <summary>A number outside its range is refused with the name of its field.</summary>
    [Theory]
    [InlineData("blood", "drops", "gravityUnitsPerSecondSquared", 0)]
    [InlineData("blood", "drops", "impactMaximum", 1001)]
    [InlineData("blood", "drops", "largePixels", 0.01)]
    [InlineData("blood", "drops", "killFactor", 0.5)]
    [InlineData("blood", "ground", "limit", 0)]
    [InlineData("blood", "ground", "limit", 1.5)]
    [InlineData("blood", "ground", "fadeSeconds", 500)]
    [InlineData("blood", "mist", "opacity", 1.1)]
    [InlineData("blood", "stains", "seconds", 0)]
    [InlineData("blood", "cameraKick", "rangeUnits", 1)]
    [InlineData("blood", null, "rangeUnits", 5)]
    [InlineData("blood", null, "hitPauseSeconds", -1)]
    [InlineData("effects", null, "bloodParticles", 0)]
    public void Parse_NumberOutsideItsRange_NamesTheField(string block, string? part, string field, double value)
    {
        Refused(edit: root =>
        {
            JsonObject row = root[block].ShouldNotBeNull().AsObject();
            (part is null ? row : row[part].ShouldNotBeNull().AsObject())[field] = value;
        }).ShouldBe(expected: "PRESENTATION_BLOOD " + field);
    }

    /// <summary>A document without the block, or with a half colour or lost limbs, is refused.</summary>
    [Fact]
    public void Parse_MissingBlockWrongColourOrDismemberment_IsRefused()
    {
        Refused(edit: root => root.Remove(propertyName: "blood")).ShouldBe(expected: "PRESENTATION_BLOOD blood");
        Refused(edit: root => root["blood"].ShouldNotBeNull()["personColor"] = new JsonArray(1, 0)).ShouldBe(
                expected: "PRESENTATION_BLOOD personColor");
        Refused(edit: root => root["effects"].ShouldNotBeNull()["dismemberment"] = true).ShouldBe(
                expected: "PRESENTATION_BLOOD effects.dismemberment");
        Should.Throw<InvalidDataException>(actual: () => FightNumbersReader.Parse(bytes: Array.Empty<byte>()))
                .Message.ShouldBe(expected: "PRESENTATION_BLOOD size");
    }

    private static string Refused(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Should.Throw<InvalidDataException>(actual: () => FightNumbersReader.Parse(
                bytes: Encoding.UTF8.GetBytes(s: root.ToJsonString()))).Message;
    }
}
