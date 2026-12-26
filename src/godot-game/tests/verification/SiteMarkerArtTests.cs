using System.Collections.Immutable;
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

/// <summary>Proves on the packaged picture that the walls, the towers and their markers stand on the ground.</summary>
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

    /// <summary>
    /// Every picture of a wall and a tower either reaches the ground itself, or the pack names its empty rows and its
    /// lowest row of wood is repeated down to the ground, on both sides of the camp. The archers stand by the picture,
    /// so the picture itself does not move.
    /// </summary>
    [Theory]
    [InlineData("Wall", new[] { 2, 2, 0 })]
    [InlineData("Tower", new[] { 2, 0, 0 })]
    public void Structures_ReachTheGround(string kind, int[] empty)
    {
        Art art = CampWorldCueTests.Packaged();
        foreach ((int tier, string state) in from tier in Enumerable.Range(start: 1, count: 3)
                                             from state in _states
                                             select (tier, state))
        {
            CampArtPart part = art.Model.Tiered(kind: kind.ToLowerInvariant(), tier: tier, state: state,
                    scaffold: false).ShouldNotBeNull();
            Rect rect = art.Region(pack: Art.Defenses, key: part.Key).ShouldNotBeNull();
            int[] rows = Rows(rect: rect);
            int below = rows.Reverse().TakeWhile(predicate: row => row == 0).Count();
            below.ShouldBe(expected: state is "intact" or "damage-light" or "damage-heavy" ? empty[tier - 1] : 0,
                    customMessage: part.Key);
            part.AnchorY.ShouldBe(expected: rect.Height, customMessage: part.Key);
            foreach (bool mirrored in new[] { false, true })
            {
                CampArtPart placed = part with { Mirrored = mirrored };
                CampArtLayer body = CampArtLayout.Layers(model: art.Model, part: placed).ShouldHaveSingleItem();
                ImmutableArray<CampArtLayer> foot = CampArtLayout.Foot(model: art.Model, part: placed);
                foot.Length.ShouldBe(expected: below, customMessage: part.Key);
                foot.Select(selector: layer => layer.Y).ShouldBe(expected: Enumerable.Range(start: 0, count: below)
                        .Select(selector: row => (row - below) * body.Scale));
                foot.ShouldAllBe(elementPredicate: layer => layer.X == body.X && layer.Width == body.Width
                        && layer.Scale == body.Scale && layer.Height == body.Scale && layer.Mirrored == mirrored);
                foreach (CampArtLayer layer in foot)
                {
                    art.Region(pack: layer.Pack, key: layer.Key).ShouldNotBeNull().ShouldBe(expected: new Rect(
                            x: rect.X, y: rect.Y + rect.Height - below - 1, width: rect.Width, height: 1));
                }
            }
        }
    }

    /// <summary>Only the pictures that name empty rows get longer: a marker and the camp buildings do not.</summary>
    [Fact]
    public void Foot_OfAnotherPart_IsEmpty()
    {
        Art art = CampWorldCueTests.Packaged();
        art.Model.EmptyRows.Count.ShouldBe(expected: 9);
        CampArtLayout.Foot(model: art.Model, part: art.Model.Marker(kind: "wall")).ShouldBeEmpty();
        CampArtLayout.Foot(model: art.Model, part: new CampArtPart(pack: Art.MainBuildings, key: "wall-1",
                anchorX: 0, anchorY: 0, scaffold: false)).ShouldBeEmpty();
    }

    /// <summary>A number of empty rows that leaves no row of wood is refused.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(35)]
    public void EmptyRows_OutsideThePicture_AreRefused(int rows)
    {
        JsonNode root = Pack();
        Part(root: root, key: "wall-1")["emptyRows"] = rows;
        Refused(root: root);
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
        JsonNode root = Pack();
        JsonObject part = Part(root: root, key: "site-wall");
        part.Remove(propertyName: "anchor").ShouldBeTrue();
        if (anchor is not null)
        {
            part.Add(propertyName: "anchor", value: JsonNode.Parse(json: anchor));
        }

        Refused(root: root);
    }

    private static readonly string[] _states =
    [
        "intact", "damage-light", "damage-heavy", "destroyed", "frame", "frame-damaged",
    ];

    private static JsonNode Pack()
    {
        return JsonNode.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/packs/defenses.json"))).ShouldNotBeNull();
    }

    private static JsonObject Part(JsonNode root, string key)
    {
        return root["parts"].ShouldNotBeNull().AsArray().Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => CampSafetyTests.Same(left: row["key"].ShouldNotBeNull().GetValue<string>(),
                        right: key));
    }

    private static void Refused(JsonNode root)
    {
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
