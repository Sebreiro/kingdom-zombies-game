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
    /// <summary>Times become milliseconds, and the block names the limit of the drops itself.</summary>
    [Fact]
    public void Parse_PackagedDocument_GivesTheNumbers()
    {
        FightNumbers numbers = FightSamples.Packaged();
        JsonNode blood = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull()["blood"].ShouldNotBeNull();
        numbers.Drops.Limit.ShouldBe(expected: blood["drops"].ShouldNotBeNull()["limit"].ShouldNotBeNull()
                .GetValue<int>());
        numbers.Drops.Limit.ShouldBeGreaterThan(expected: 0);
        numbers.HitPause.ShouldBe(expected: 70);
        numbers.Kick.Length.ShouldBe(expected: 150);
        numbers.Person.Red.ShouldBeGreaterThan(expected: numbers.Zombie.Red);
        numbers.Acid.Green.ShouldBeGreaterThan(expected: numbers.Acid.Red);
    }

    /// <summary>A number outside its range is refused with the file and the full name of its field.</summary>
    [Theory]
    [InlineData("drops.gravityUnitsPerSecondSquared", 0)]
    [InlineData("drops.impactMaximum", 1001)]
    [InlineData("drops.largePixels", 0.01)]
    [InlineData("drops.killFactor", 0.5)]
    [InlineData("drops.limit", 0)]
    [InlineData("ground.limit", 0)]
    [InlineData("ground.limit", 1.5)]
    [InlineData("ground.fadeSeconds", 500)]
    [InlineData("mist.opacity", 1.1)]
    [InlineData("stains.seconds", 0)]
    [InlineData("cameraKick.rangeUnits", 1)]
    [InlineData("rangeUnits", 5)]
    [InlineData("hitPauseSeconds", -1)]
    public void Parse_NumberOutsideItsRange_NamesTheField(string field, double value)
    {
        Refused(edit: root =>
        {
            string[] steps = field.Split(separator: '.');
            JsonObject row = root["blood"].ShouldNotBeNull().AsObject();
            (steps.Length == 1 ? row : row[steps[0]].ShouldNotBeNull().AsObject())[steps[^1]] = value;
        }).ShouldStartWith(expected: "PRESENTATION content/config/presentation.json blood." + field + " ");
    }

    /// <summary>A document without the block, with half a colour or with nothing in it is refused.</summary>
    [Fact]
    public void Parse_MissingBlockOrWrongColour_IsRefused()
    {
        const string Place = "PRESENTATION content/config/presentation.json ";
        Refused(edit: root => root.Remove(propertyName: "blood")).ShouldStartWith(expected: Place + "blood ");
        Refused(edit: root => root["blood"].ShouldNotBeNull()["personColor"] = new JsonArray(1, 0)).ShouldBe(
                expected: Place + "blood.personColor must have three numbers");
        Refused(edit: root => root["blood"].ShouldNotBeNull()["acidColor"] = new JsonArray(1, 0, 2)).ShouldBe(
                expected: Place + "blood.acidColor.2 must be a number from 0 to 1");
        Should.Throw<InvalidDataException>(actual: () => FightNumbersReader.Read(presentation: [])).Message.ShouldBe(
                expected: Place + "is not valid JSON");
    }

    /// <summary>
    /// The documentation of the file names the limits that the reader has: the lowest and the highest value of
    /// every number of a fight load with the packaged numbers, and a value a little beyond each of them is refused.
    /// </summary>
    [Fact]
    public void Parse_DocumentedLimits_AreTheLimitsOfTheReader()
    {
        JsonNode page = JsonNode.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/schema/fields-session.json"))).ShouldNotBeNull();
        JsonNode[] rows = [.. page["files"].ShouldNotBeNull().AsArray().OfType<JsonNode>().Single(predicate: file =>
                ((string?)file["path"]).ShouldNotBeNull().EndsWith(value: "/" + FightNumbersReader.DocumentPath,
                        comparisonType: StringComparison.Ordinal))["fields"].ShouldNotBeNull().AsArray()
                .OfType<JsonNode>().Where(predicate: row => (string?)row["type"] is "number"
                        && ((string?)row["path"])?.StartsWith(value: "/blood/",
                                comparisonType: StringComparison.Ordinal) == true)];
        rows.Length.ShouldBe(expected: 64);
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

    /// <summary>Tells whether the packaged document loads with another value at a place.</summary>
    private static bool Loads(string path, decimal value)
    {
        JsonObject root = JsonNode.Parse(utf8Json: FightSamples.Document()).ShouldNotBeNull().AsObject();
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
            _ = FightNumbersReader.Read(presentation: Encoding.UTF8.GetBytes(s: root.ToJsonString()));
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
        return Should.Throw<InvalidDataException>(actual: () => FightNumbersReader.Read(
                presentation: Encoding.UTF8.GetBytes(s: root.ToJsonString()))).Message;
    }
}
