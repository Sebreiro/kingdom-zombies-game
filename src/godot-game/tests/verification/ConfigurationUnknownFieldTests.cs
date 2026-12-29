using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a file with members which this version does not know still loads and gives the same values. Each save
/// holds its own files, so this keeps the saves of other versions loadable (decision D-06). A reader that begins to
/// refuse such a member fails here. Only <c>buildings.json</c> is strict, since phase 7, and it never lost a field.
/// </summary>
[Trait("Tier", "1")]
public sealed class ConfigurationUnknownFieldTests
{
    /// <summary>
    /// Each file with a field that phase 9 removed from it, or with a made-up one when it lost none. The same file has
    /// one more made-up member at its root and in each of its objects.
    /// </summary>
    [Theory]
    [InlineData("run.json", "playerLimit", "4")]
    [InlineData("run.json", "succession.reconnectPreviousPriority", "true")]
    [InlineData("survivors.json", "controls", "{\"map\":\"M\"}")]
    [InlineData("survivors.json", "appearance.crown", "\"rule\"")]
    [InlineData("items.json", "definitions.0.nameKey", "\"item.IT-01.name\"")]
    [InlineData("combat.json", "attacks.0.releaseSound", "\"swing\"")]
    [InlineData("inventory.json", "ranges.siteUnits", "3")]
    [InlineData("jobs.json", "army.noWall", "\"rule\"")]
    [InlineData("food-wildlife.json", "sale.location", "\"rule\"")]
    [InlineData("map-sites.json", "rallies", "[]")]
    [InlineData("map-sites.json", "reveal.shared", "true")]
    [InlineData("structures.json", "assemblyResources", "[]")]
    [InlineData("structures.json", "tiers.0.material", "\"wood\"")]
    [InlineData("towers.json", "intrinsic.partOfTower", "true")]
    [InlineData("zombies.json", "common.skin", "\"rule\"")]
    [InlineData("zombie-loot.json", "generation.exceptions", "[]")]
    [InlineData("time.json", "later", "1")]
    [InlineData("zombie-progression.json", "regular.later", "1")]
    [InlineData("portals-assaults.json", "rally.later", "1")]
    [InlineData("session-save.json", "session.later", "1")]
    public void Member_Unknown_IsLeftAlone(string file, string path, string raw)
    {
        string json = Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: Folder + file,
                limit: RunDocuments.MaximumDocumentBytes));
        ConfigurationMutation.Has(json: json, path: path, value: out _).ShouldBeFalse();
        JsonNode root = JsonNode.Parse(json: ConfigurationMutation.With(json: json, path: path, raw: raw))
                .ShouldNotBeNull();
        AddUnknown(node: root, place: "").ShouldBeGreaterThan(expected: 0);
        byte[] bytes = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        RunDefinitions loaded = RunDocuments.Read(read: (name, limit) => StringComparer.Ordinal.Equals(x: name,
                y: Folder + file) ? bytes : SurvivorsLoadTests.Resource(path: name, limit: limit)).Definitions;
        ConfigurationMutation.Show(definitions: loaded).ShouldBe(expected: _shipped.Value);
    }

    private const string Folder = "content/config/";

    /// <summary>The two tables whose members are not fields but animals, so an unknown one is a wrong animal.</summary>
    private static readonly ImmutableArray<string> _tables = ["batchPerZone", "batch"];
    private static readonly Lazy<ImmutableArray<string>> _shipped = new(valueFactory: () =>
            ConfigurationMutation.Show(definitions: RunDefinitions.Default));

    /// <summary>Gives each object one more member and returns how many objects there are.</summary>
    private static int AddUnknown(JsonNode? node, string place)
    {
        if (node is JsonArray rows)
        {
            return rows.Sum(selector: row => AddUnknown(node: row, place: place));
        }

        if (node is not JsonObject members || _tables.Contains(value: place, comparer: StringComparer.Ordinal))
        {
            return 0;
        }

        int count = members.ToArray().Sum(selector: pair => AddUnknown(node: pair.Value, place: pair.Key));
        members["laterVersion"] = new JsonObject { ["value"] = 1 };
        return count + 1;
    }
}
