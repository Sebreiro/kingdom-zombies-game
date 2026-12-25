using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks a pack whose sheet is a vector file, like the pack of the camp buildings: such a sheet has no pixels to
/// count, so the pack names the size, and the index of the content vouches for the file.
/// </summary>
[Trait("Tier", "1")]
public sealed class PackVectorAtlasTests
{
    /// <summary>A pack with a known sheet, a legal size and its pictures inside the sheet is taken.</summary>
    [Fact]
    public void VectorSheet_KnownFile_IsTaken()
    {
        Refusal(edit: _ => { }).ShouldBeNull();
        Refusal(edit: root => (Atlas(root: root)["width"], Atlas(root: root)["height"]) = (16_384, 16_384))
                .ShouldBeNull();
    }

    /// <summary>
    /// A sheet that the index does not have, that is no runtime file or that has another hash is refused, and so is a
    /// pack that does not name the hash.
    /// </summary>
    [Fact]
    public void VectorSheet_UnknownFile_IsRefused()
    {
        const string Unknown = "vector atlas needs an indexed runtime sheet with the same sha256 " + Sheet;
        Refusal(edit: _ => { }, role: "source").ShouldBe(expected: Unknown);
        Refusal(edit: _ => { }, sheet: "src/godot-game/assets/buildings/other.svg").ShouldNotBeNull();
        Refusal(edit: root => Atlas(root: root)["sha256"] = new string(c: 'b', count: 64)).ShouldNotBeNull();
        Refusal(edit: root => Atlas(root: root).Remove(propertyName: "sha256")).ShouldBe(
                expected: "missing field: sha256");
    }

    /// <summary>The size is two whole numbers from 1 to 16384.</summary>
    [Fact]
    public void VectorSheet_WrongSize_IsRefused()
    {
        foreach (string name in (string[])["width", "height"])
        {
            foreach (int size in (int[])[0, -1, 16_385])
            {
                Refusal(edit: root => Atlas(root: root)[name] = size).ShouldBe(
                        expected: "vector atlas needs a width and a height from 1 to 16384", customMessage: name);
            }

            Refusal(edit: root => Atlas(root: root)[name] = 1.5).ShouldBe(expected: "integer required: " + name);
            Refusal(edit: root => Atlas(root: root).Remove(propertyName: name)).ShouldBe(
                    expected: "missing field: " + name);
        }
    }

    /// <summary>A picture outside the named size of the sheet is refused, as with a sheet of pixels.</summary>
    [Fact]
    public void VectorSheet_PictureOutside_IsRefused()
    {
        Refusal(edit: root => Atlas(root: root)["width"] = 51).ShouldNotBeNull()
                .ShouldContain(expected: "atlasRect");
    }

    private const string Sheet = "src/godot-game/assets/buildings/sheet.svg";
    private const string Hash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private static JsonObject Atlas(JsonObject root)
    {
        return root["atlas"].ShouldNotBeNull().AsObject();
    }

    /// <summary>
    /// Checks the links of a made-up pack with one picture of 52 by 50 and gives the reason of the refusal, or null. A
    /// refused pack is taken out of the content.
    /// </summary>
    private static string? Refusal(Action<JsonObject> edit, string role = "runtime", string sheet = Sheet)
    {
        JsonObject pack = JsonNode.Parse(json: """
                {"id":"pack","atlas":{"path":"assets/buildings/sheet.svg","width":52,"height":50},
                "parts":[{"key":"barracks","atlasRect":[0,0,52,50]}]}
                """).ShouldNotBeNull().AsObject();
        Atlas(root: pack)["sha256"] = Hash;
        edit(obj: pack);
        var files = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal)
        {
            ["pack"] = JsonSerializer.SerializeToElement(value: new
            {
                id = "pack",
                path = "src/godot-game/content/packs/pack.json",
                role = "runtime",
                sha256 = Hash,
            }),
            ["sheet"] = JsonSerializer.SerializeToElement(value: new
            {
                id = "sheet",
                path = sheet,
                role,
                sha256 = Hash,
            }),
        };
        var documents = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal)
        {
            ["pack"] = JsonSerializer.SerializeToElement(value: pack),
        };
        var errors = new List<string>();
        PackLinkCheck.CompletedLinks(files: files, documents: documents, pixels: [], errors: errors);
        documents.ContainsKey(key: "pack").ShouldBe(expected: errors.Count == 0);
        return errors.SingleOrDefault()?.Split(separator: " — ")[1];
    }
}
