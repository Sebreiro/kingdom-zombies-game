using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves on the packaged picture that the markers of wall and tower sites stand on the ground.</summary>
[Trait("Tier", "1")]
public sealed class SiteMarkerArtTests
{
    /// <summary>
    /// The picture of a marker has empty rows below its stones. The described anchor is the lower edge of the last
    /// row of stones, so this edge is drawn on the ground line. Only the tip of one stone may reach below it.
    /// </summary>
    [Theory]
    [InlineData("wall")]
    [InlineData("tower")]
    public void Stones_EndOnTheGround(string kind)
    {
        Art art = CampWorldCueTests.Packaged();
        CampArtPart marker = art.Model.Marker(kind: kind);
        Rect rect = art.Region(pack: Art.Defenses, key: marker.Key).ShouldNotBeNull();
        int[] stones = Rows(rect: rect);
        marker.AnchorX.ShouldBe(expected: rect.Width / 2);
        stones[marker.AnchorY - 1].ShouldBeGreaterThan(expected: rect.Width / 2);
        stones[marker.AnchorY..].Sum().ShouldBeLessThanOrEqualTo(expected: 1);
        CampArtLayer layer = CampArtLayout.Layers(model: art.Model, part: marker).ShouldHaveSingleItem();
        (layer.Y + (marker.AnchorY * layer.Scale)).ShouldBe(expected: 0);
    }

    /// <summary>A marker without its anchor, or with one outside its picture, is refused.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("[16, 0]")]
    [InlineData("[16, 13]")]
    [InlineData("[33, 10]")]
    [InlineData("[-1, 10]")]
    public void Anchor_OutsideThePicture_IsRefused(string? anchor)
    {
        JsonNode root = JsonNode.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/packs/defenses.json"))).ShouldNotBeNull();
        JsonObject part = root["parts"].ShouldNotBeNull().AsArray().Select(selector: row => row.ShouldNotBeNull()
                .AsObject()).Single(predicate: row => CampSafetyTests.Same(left: row["key"].ShouldNotBeNull()
                        .GetValue<string>(), right: "site-wall"));
        part.Remove(propertyName: "anchor").ShouldBeTrue();
        if (anchor is not null)
        {
            part.Add(propertyName: "anchor", value: JsonNode.Parse(json: anchor));
        }

        Should.Throw<InvalidDataException>(actual: () => CampArtReader.Parse(defenses: Encoding.UTF8.GetBytes(
                s: root.ToJsonString()))).Message.ShouldStartWith(expected: "CAMP_CUE_ART ");
    }

    /// <summary>Counts the visible pixels of each row of a picture of the defenses sheet.</summary>
    private static int[] Rows(Rect rect)
    {
        (int width, byte[] rows) = PlantArtTests.Atlas(path: "buildings/defenses.png");
        return [.. Enumerable.Range(start: 0, count: rect.Height).Select(selector: y => Enumerable.Range(start: 0,
                count: rect.Width).Count(predicate: x => rows[((((rect.Y + y) * width) + rect.X + x) * 4) + 3] > 0))];
    }
}
