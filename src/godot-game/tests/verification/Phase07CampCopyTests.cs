using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the packaged TXT-01 camp copy catalog and its engine-free reader (D-22, D-23).</summary>
[Trait("Tier", "1")]
public sealed class Phase07CampCopyTests
{
    /// <summary>The packaged catalog names a survivor by its ordinal and rejects ordinal zero.</summary>
    [Fact]
    public void Parse_PackagedCatalog_NamesSurvivorsByOrdinal()
    {
        var copy = FoundationCampCopy.Parse(catalog: English(), catalogId: "TXT-01");
        copy.SurvivorName(ordinal: 12).ShouldBe(expected: "Survivor 12");
        copy.SurvivorName(ordinal: 100).ShouldBe(expected: "Survivor 100");
        Should.Throw<InvalidDataException>(actual: () => copy.SurvivorName(ordinal: 0)).Message
                .ShouldStartWith(expected: "CAMP_COPY_ARGUMENT");
    }

    /// <summary>A catalog without a required camp row is rejected before any copy is served.</summary>
    [Fact]
    public void Parse_MissingCampRow_RejectsTheCatalog()
    {
        byte[] mutated = Mutate(bytes: English(), change: root => Remove(root: root, id: "camp.survivor.name"));
        Should.Throw<InvalidDataException>(actual: () => FoundationCampCopy.Parse(catalog: mutated,
                catalogId: "TXT-01")).Message.ShouldStartWith(expected: "CAMP_COPY_MISSING camp.survivor.name");
    }

    private static byte[] English()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json"));
    }

    private static byte[] Mutate(byte[] bytes, Action<JsonObject> change)
    {
        JsonObject root = JsonNode.Parse(utf8Json: bytes)?.AsObject()
                ?? throw new InvalidDataException(message: "Catalog object required");
        change(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static void Remove(JsonObject root, string id)
    {
        JsonArray rows = root["rows"]?.AsArray() ?? throw new InvalidDataException(message: "Rows required");
        JsonNode row = rows.Single(predicate: item => StringComparer.Ordinal.Equals(x: item?["id"]?.GetValue<string>(),
                y: id))
                ?? throw new InvalidDataException(message: "Row required " + id);
        _ = rows.Remove(item: row);
    }
}
