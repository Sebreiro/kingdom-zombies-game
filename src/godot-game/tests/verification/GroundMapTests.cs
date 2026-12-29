using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Ground;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Sound.Library;
using Shouldly;
using Xunit;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the ground of the map: which kind lies under a place, how the pictures are laid along the map, and that a
/// wrong document is refused by the name of its field.
/// </summary>
[Trait("Tier", "1")]
public sealed class GroundMapTests
{
    /// <summary>
    /// The camp stands on its yard. A border belongs to the ground on its right, and a place beyond an edge of the map
    /// has the ground of that edge.
    /// </summary>
    [Fact]
    public void At_EveryPlace_GivesTheStretchUnderIt()
    {
        GroundMap map = Packaged();
        (map.At(x: 0).Kind.Id, map.StepAt(x: 0)).ShouldBe(expected: ("yard", "ground"));
        map.StepAt(x: 100_000).ShouldBe(expected: "stone");
        (map.Stretches[0].From, map.Stretches[^1].To).ShouldBe(expected: (-320, 320));
        foreach (GroundStretch stretch in map.Stretches)
        {
            map.At(x: stretch.From * 1000.0).ShouldBe(expected: stretch);
            map.At(x: (stretch.To * 1000.0) - 0.5).ShouldBe(expected: stretch);
        }

        foreach ((GroundStretch left, GroundStretch right) in map.Stretches.Zip(second: map.Stretches.Skip(count: 1)))
        {
            right.From.ShouldBe(expected: left.To);
        }

        map.At(x: -900_000).ShouldBe(expected: map.Stretches[0]);
        map.At(x: 320_000).ShouldBe(expected: map.Stretches[^1]);
        map.At(x: 900_000).ShouldBe(expected: map.Stretches[^1]);
    }

    /// <summary>
    /// Every kind names a step that the game has a sound for in each gait, also a kind that no stretch uses. The reader
    /// takes any name, and an unknown one would stop the game at the first footstep.
    /// </summary>
    [Fact]
    public void Kinds_EveryStepAndGait_HasItsSound()
    {
        string[] steps = [.. JsonNode.Parse(utf8Json: Content()).ShouldNotBeNull()["kinds"].ShouldNotBeNull().AsArray()
                .Select(selector: kind => kind.ShouldNotBeNull()["step"].ShouldNotBeNull().GetValue<string>())];
        steps.ShouldNotBeEmpty();
        foreach (string step in steps)
        {
            foreach (string gait in new[] { "walk", "run", "back" })
            {
                SoundCues.All.ShouldContain(expected: "step." + step + "." + gait,
                        comparer: StringComparer.Ordinal);
            }
        }
    }

    /// <summary>
    /// The tiles take the variants that <c>variantAt</c> of the generator gives, also in a stretch left of the camp.
    /// </summary>
    [Theory]
    [InlineData(-320, "1,0,1,2,2")]
    [InlineData(-283, "2,1,2,0,0")]
    [InlineData(-14, "1,0,1,2,2")]
    [InlineData(0, "0,2,0,1,1")]
    [InlineData(103, "1,0,1,2,2")]
    public void Variant_EveryStart_IsTheOneOfTheGenerator(int start, string variants)
    {
        string.Join(separator: ",", values: Enumerable.Range(start: 0, count: 5).Select(selector: index =>
                GroundLayout.Variant(start: start, index: index))).ShouldBe(expected: variants);
    }

    /// <summary>
    /// The tiles lie side by side from edge to edge of the map, each cut only at the end of its stretch, and one joint
    /// lies centred over every border. The seventh row of every picture begins at the ground line.
    /// </summary>
    [Fact]
    public void Pieces_WholeMap_LeaveNoGap()
    {
        GroundMap map = Packaged();
        GroundPiece[] tiles = [.. map.Pieces.Take(count: map.Pieces.Length - map.Stretches.Length + 1)];
        GroundPiece[] joints = [.. map.Pieces.Skip(count: tiles.Length)];
        int next = -320 * 16;
        foreach (GroundPiece tile in tiles)
        {
            tile.X.ShouldBe(expected: next);
            next += tile.Source.Width * 2;
            GroundStretch stretch = map.At(x: tile.X * 1000.0 / 16);
            next.ShouldBeLessThanOrEqualTo(expected: stretch.To * 16);
            stretch.Kind.Tiles.ShouldContain(expected: tile.Source with { Width = 64 });
            (tile.Source.Width == 64 || next == stretch.To * 16).ShouldBeTrue();
        }

        next.ShouldBe(expected: 320 * 16);
        joints.Select(selector: joint => joint.X + joint.Source.Width).ShouldBe(expected: map.Stretches.Skip(count: 1)
                .Select(selector: stretch => stretch.From * 16));
        map.Pieces.ShouldAllBe(elementPredicate: piece => piece.Y == 528 && piece.Source.Height == 38);
        (WorldCamera.GroundWorldPixels, GroundLayout.Scale).ShouldBe(expected: (540, 2));
    }

    /// <summary>
    /// Beyond both edges the ground of the edge goes on without a gap, as far as the earth of the scene reaches.
    /// </summary>
    [Fact]
    public void Margins_BothEdges_GoOnToTheEndOfTheEarth()
    {
        GroundMap map = Packaged();
        GroundPiece[] left = [.. map.Margins.Take(count: GroundLayout.MarginTiles).Reverse()];
        GroundPiece[] right = [.. map.Margins.Skip(count: GroundLayout.MarginTiles)];
        left.Select(selector: piece => piece.X).ShouldBe(expected: Enumerable.Range(start: 0, count: 24)
                .Select(selector: index => -8192 + (index * 128)));
        right.Select(selector: piece => piece.X).ShouldBe(expected: Enumerable.Range(start: 0, count: 24)
                .Select(selector: index => 5120 + (index * 128)));
        left.Select(selector: piece => piece.Source).Except(second: map.Stretches[0].Kind.Tiles).ShouldBeEmpty();
        right.Select(selector: piece => piece.Source).Except(second: map.Stretches[^1].Kind.Tiles).ShouldBeEmpty();
        map.Margins.ShouldAllBe(elementPredicate: piece => piece.Y == 528);
    }

    /// <summary>
    /// A stretch of 20 units has two whole tiles and a half one, and the joint lies half a tile around the border.
    /// </summary>
    [Fact]
    public void Pieces_ShortStretch_CutsTheLastTile()
    {
        var tile = new GroundTile { Width = 64, Above = 6, Below = 32, Joint = 32 };
        GroundKind left = Kind(id: "left", top: 0);
        GroundKind right = Kind(id: "right", top: 40);
        var joint = new Rect(x: 0, y: 80, width: 32, height: 38);
        GroundLayout.Pieces(tile: tile, stretches:
        [
            new GroundStretch { From = 0, To = 20, Kind = left },
            new GroundStretch { From = 20, To = 28, Kind = right },
        ], joints: new Dictionary<(string Left, string Right), Rect> { [("left", "right")] = joint }).ShouldBe(expected:
        [
            Piece(source: left.Tiles[0], x: 0), Piece(source: left.Tiles[2], x: 128),
            Piece(source: left.Tiles[0] with { Width = 32 }, x: 256), Piece(source: right.Tiles[2], x: 320),
            Piece(source: joint, x: 288),
        ]);
    }

    /// <summary>A wrong document is refused with the name of its field.</summary>
    [Fact]
    public void Parse_WrongField_IsRefusedByName()
    {
        foreach ((string field, Action<JsonObject> edit) in new (string, Action<JsonObject>)[]
        {
            ("id", root => root["id"] = "ground"), ("schemaVersion", root => root["schemaVersion"] = 2),
            ("version", root => root["version"] = "1"), ("pixelsPerUnit", root => root["pixelsPerUnit"] = 16),
            ("atlas", root => root.Remove(propertyName: "atlas")),
            ("atlas.path", root => Part(root: root, name: "atlas")["path"] = "assets/../ground.svg"),
            ("atlas.path", root => Part(root: root, name: "atlas")["path"] = "assets/world/ground.png"),
            ("tiles", root => Part(root: root, name: "atlas")["width"] = 100),
            ("joint", root => Part(root: root, name: "tile")["joint"] = 31),
            ("tiles", root => Part(root: root, name: "tile")["width"] = 63),
            ("deep", root => root["deep"] = "#21zz17"), ("deep", root => root["deep"] = "black"),
            ("edges", root => root["edges"] = new JsonArray(items: [-320, 300])),
            ("tiles", root => Row(root: root, list: "kinds", index: 0)["tiles"].ShouldNotBeNull().AsArray()
                    .RemoveAt(index: 0)),
            ("step", root => Row(root: root, list: "kinds", index: 0)["step"] = ""),
            ("kinds.yard", root => Row(root: root, list: "kinds", index: 1)["id"] = "yard"),
            ("atlasRect", root => Row(root: root, list: "joints", index: 0)["atlasRect"] =
                    new JsonArray(items: [2, 2, 33, 38])),
            ("joints.ash.sand", root => Row(root: root, list: "joints", index: 0)["right"] = "sand"),
            ("joints.ash.stone", root => root["joints"].ShouldNotBeNull().AsArray().RemoveAt(index: 0)),
            ("from", root => Row(root: root, list: "stretches", index: 1)["from"] = -282),
            ("to", root => Row(root: root, list: "stretches", index: 0)["to"] = -317),
            ("to", root => Row(root: root, list: "stretches", index: 0)["to"] = 321),
            ("stretches.sand", root => Row(root: root, list: "stretches", index: 0)["kind"] = "sand"),
            ("stretches", root => root["stretches"].ShouldNotBeNull().AsArray().RemoveAt(
                    index: root["stretches"].ShouldNotBeNull().AsArray().Count - 1)),
            ("stretches", root => root["stretches"] = 1),
        })
        {
            Refused(bytes: Edited(edit: edit)).ShouldBe(expected: "WORLD_GROUND " + field);
        }

        Refused(bytes: []).ShouldBe(expected: "WORLD_GROUND size");
        Refused(bytes: Encoding.UTF8.GetBytes(s: "{")).ShouldStartWith(expected: "WORLD_GROUND ");
        Refused(bytes: Encoding.UTF8.GetBytes(s: "{\"id\":\"a\",\"id\":\"b\"}")).ShouldStartWith(
                expected: "WORLD_GROUND ");
    }

    private static GroundMap Packaged()
    {
        return GroundReader.Parse(bytes: Content());
    }

    private static byte[] Content()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: GroundReader.DocumentPath));
    }

    private static byte[] Edited(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: Content()).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static string Refused(byte[] bytes)
    {
        return Should.Throw<InvalidDataException>(actual: () => GroundReader.Parse(bytes: bytes)).Message;
    }

    private static JsonNode Part(JsonObject root, string name)
    {
        return root[name].ShouldNotBeNull();
    }

    private static JsonObject Row(JsonObject root, string list, int index)
    {
        return root[list].ShouldNotBeNull().AsArray()[index].ShouldNotBeNull().AsObject();
    }

    private static GroundKind Kind(string id, int top)
    {
        return new GroundKind
        {
            Id = id,
            Step = id,
            Tiles = [.. Enumerable.Range(start: 0, count: 3).Select(selector: index => new Rect(x: index * 66, y: top,
                    width: 64, height: 38))],
        };
    }

    private static GroundPiece Piece(Rect source, int x)
    {
        return new GroundPiece { Source = source, X = x, Y = 528 };
    }
}
