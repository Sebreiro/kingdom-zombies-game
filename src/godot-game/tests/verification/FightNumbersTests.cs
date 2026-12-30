using System;
using System.Globalization;
using System.IO;
using System.Linq;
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

    /// <summary>
    /// The documentation inside the document names the limits that the reader has: the lowest and the highest value of
    /// every number of a fight load with the packaged numbers, and a value a little beyond each of them is refused.
    /// </summary>
    [Fact]
    public void Parse_DocumentedLimits_AreTheLimitsOfTheReader()
    {
        JsonNode root = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull();
        JsonNode[] rows = [.. root["fieldDocumentation"].ShouldNotBeNull()["files"].ShouldNotBeNull()[0]
                .ShouldNotBeNull()["fields"].ShouldNotBeNull().AsArray().OfType<JsonNode>().Where(predicate: row =>
                        (string?)row["type"] is "number" && ((string?)row["path"] is "/effects/bloodParticles"
                                || ((string?)row["path"])?.StartsWith(value: "/blood/",
                                        comparisonType: StringComparison.Ordinal) == true))];
        rows.Length.ShouldBe(expected: 61);
        foreach (JsonNode row in rows)
        {
            string path = ((string?)row["path"]).ShouldNotBeNull();
            JsonNode allowed = row["allowed"].ShouldNotBeNull();
            decimal lowest = allowed["minimum"].ShouldNotBeNull().GetValue<decimal>();
            decimal highest = allowed["maximum"].ShouldNotBeNull().GetValue<decimal>();
            decimal step = allowed["integer"].ShouldNotBeNull().GetValue<bool>() ? 1 : 0.0005m;
            Loads(path: path, value: lowest).ShouldBeTrue(customMessage: path);
            Loads(path: path, value: highest).ShouldBeTrue(customMessage: path);
            Loads(path: path, value: lowest - step).ShouldBeFalse(customMessage: path);
            Loads(path: path, value: highest + step).ShouldBeFalse(customMessage: path);
            Loads(path: path, value: lowest + 0.5m * step).ShouldBe(expected: step < 1, customMessage: path);
        }
    }

    /// <summary>The document may have 2 MiB, because it carries the description of its fields, and no byte more.
    /// </summary>
    [Fact]
    public void Parse_LargestDocument_IsReadAndOneByteMoreIsNot()
    {
        string text = Encoding.UTF8.GetString(bytes: FightSamples.Document());
        int spare = 2_097_152 - Encoding.UTF8.GetByteCount(s: text);
        FightNumbersReader.Parse(bytes: Encoding.UTF8.GetBytes(s: text + new string(c: ' ', count: spare)))
                .ShouldNotBeNull();
        Should.Throw<InvalidDataException>(actual: () => FightNumbersReader.Parse(bytes: Encoding.UTF8.GetBytes(
                s: text + new string(c: ' ', count: spare + 1)))).Message.ShouldBe(
                        expected: "PRESENTATION_BLOOD size");
    }

    /// <summary>Tells whether the packaged document loads with another value at a place.</summary>
    private static bool Loads(string path, decimal value)
    {
        JsonObject root = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull().AsObject();
        _ = root.Remove(propertyName: "fieldDocumentation");
        string[] steps = path.Split(separator: '/')[1..];
        JsonNode parent = root;
        foreach (string step in steps[..^1])
        {
            parent = parent[step].ShouldNotBeNull();
        }

        if (parent is JsonArray parts)
        {
            parts[index: int.Parse(s: steps[^1], provider: CultureInfo.InvariantCulture)] = value;
        }
        else
        {
            parent[steps[^1]] = value;
        }

        try
        {
            _ = FightNumbersReader.Parse(bytes: Encoding.UTF8.GetBytes(s: root.ToJsonString()));
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static string Refused(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Should.Throw<InvalidDataException>(actual: () => FightNumbersReader.Parse(
                bytes: Encoding.UTF8.GetBytes(s: root.ToJsonString()))).Message;
    }
}
