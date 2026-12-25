using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks how the client reads the pack of the building pictures and the two times of buildings.json: a wrong document
/// is refused by the name of its field, before anything of it reaches the art of the camp.
/// </summary>
[Trait("Tier", "1")]
public sealed class BuildingArtReaderTests
{
    /// <summary>
    /// The two times come from the presentation block: 800 ms for one stroke of the saw and 1600 ms between two sounds
    /// of the workshop. Each must be a whole number above 0.
    /// </summary>
    [Fact]
    public void Presentation_GivesTheTwoTimes()
    {
        CampBuildingReader.Presentation(buildings: Content(path: Buildings)).ShouldBe(expected: (800, 1600));
        CampBuildingArt art = CampWorldCueTests.Packaged().Buildings.ShouldNotBeNull();
        (art.SawCycleMilliseconds, art.WorkshopSoundMilliseconds).ShouldBe(expected: (800, 1600));
        foreach (string name in (string[])["sawCycleMilliseconds", "workshopSoundMilliseconds"])
        {
            foreach (string value in (string[])["0", "-1", "1.5", "\"800\"", "null"])
            {
                Refused(read: () => CampBuildingReader.Presentation(buildings: Edited(path: Buildings, edit: root =>
                        root["presentation"].ShouldNotBeNull()[name] = JsonNode.Parse(json: value))))
                        .ShouldBe(expected: "CAMP_CUE_ART camp-buildings " + name, customMessage: value);
            }
        }

        Refused(read: () => CampBuildingReader.Presentation(buildings: Edited(path: Buildings, edit: root =>
                root.Remove(propertyName: "presentation")))).ShouldBe(
                        expected: "CAMP_CUE_ART camp-buildings presentation");
        Refused(read: () => CampBuildingReader.Presentation(buildings: [])).ShouldBe(
                expected: "CAMP_CUE_ART camp-buildings size");
    }

    /// <summary>
    /// A wrong pack is refused with the name of its field, and nothing of it reaches the art of the camp.
    /// </summary>
    [Fact]
    public void Pack_WrongField_IsRefusedByName()
    {
        CampArtModel model = Fresh();
        int before = model.Rects.Count;
        foreach ((string field, Action<JsonObject> edit) in new (string, Action<JsonObject>)[]
        {
            ("id", root => root["id"] = "defenses"), ("schemaVersion", root => root["schemaVersion"] = 2),
            ("version", root => root["version"] = 2), ("pixelsPerUnit", root => root["pixelsPerUnit"] = 32),
            ("atlas.path", root => Atlas(root: root)["path"] = "assets/../camp-buildings.svg"),
            ("atlas.path", root => Atlas(root: root)["path"] = "assets/buildings/camp-buildings.png"),
            ("atlas.path", root => Atlas(root: root)["path"] = "content/camp-buildings.svg"),
            ("width", root => Atlas(root: root)["width"] = 0), ("height", root => Atlas(root: root)["height"] = 16_385),
            ("barracks-1", root => Box(root: root, box: [500, 0, 52, 50])),
            ("barracks-1", root => Box(root: root, box: [0, 0, 0, 50])),
            ("barracks-1", root => Box(root: root, box: [0, 0, 52])),
            ("barracks-1", root => Row(root: root, list: "parts")["anchor"] = new JsonArray(items: [26])),
            ("anchor", root => Row(root: root, list: "parts").Remove(propertyName: "anchor")),
            ("barracks-1", root => Again(root: root, list: "parts")),
            ("tiers", root => Again(root: root, list: "tiers")),
            ("markers", root => Again(root: root, list: "markers")),
            ("nothing", root => Row(root: root, list: "markers")["part"] = "nothing"),
            ("nothing", root => Row(root: root, list: "tiers")["frame"] = "nothing"),
            ("nothing", root => Row(root: root, list: "tiers")["working"] = new JsonArray(items: ["nothing"])),
            ("working", root => Row(root: root, list: "tiers")["working"] = new JsonArray(items: [1])),
        })
        {
            Refused(read: () => CampBuildingReader.Parse(pack: Edited(path: Pack, edit: edit), buildings: Content(
                    path: Buildings), model: model)).ShouldBe(expected: "CAMP_CUE_ART camp-buildings " + field);
        }

        (model.Rects.Count, model.Atlases.ContainsKey(key: CampBuildingArt.Pack)).ShouldBe(expected: (before, false));
    }

    /// <summary>
    /// The pack is read into an art model once. A site gives the reach of its worker once, from 1 to 1000 units, and
    /// its id is not the one of a wall or a tower.
    /// </summary>
    [Fact]
    public void Sites_WrongReach_IsRefusedByName()
    {
        CampArtModel full = CampWorldCueTests.Packaged().Model;
        full.StructureReaches["right.sawmill.1"].ShouldBe(expected: 3000);
        Refused(read: () => CampBuildingReader.Parse(pack: Content(path: Pack), buildings: Content(path: Buildings),
                model: full)).ShouldBe(expected: "CAMP_CUE_ART camp-buildings id");
        foreach ((string field, Action<JsonObject> edit) in new (string, Action<JsonObject>)[]
        {
            ("sites.left.wall.1", root => Row(root: root, list: "sites")["id"] = "left.wall.1"),
            ("sites.left.barracks.1", root => Again(root: root, list: "sites")),
            ("sites.left.barracks.1.interactionRadius", root => Row(root: root, list: "sites")
                    ["interactionRadius"] = 0),
            ("sites.left.barracks.1.interactionRadius", root => Row(root: root, list: "sites")
                    ["interactionRadius"] = 1001),
            ("sites.left.barracks.1.interactionRadius", root => Row(root: root, list: "sites")
                    ["interactionRadius"] = 2.5),
        })
        {
            Refused(read: () => CampBuildingReader.Parse(pack: Content(path: Pack), buildings: Edited(path: Buildings,
                    edit: edit), model: Fresh())).ShouldBe(expected: "CAMP_CUE_ART camp-buildings " + field);
        }

        CampArtModel model = Fresh();
        _ = CampBuildingReader.Parse(pack: Content(path: Pack), buildings: Edited(path: Buildings, edit: root =>
                Row(root: root, list: "sites")["interactionRadius"] = 5), model: model);
        model.StructureReaches["left.barracks.1"].ShouldBe(expected: 5000);
    }

    private const string Pack = "packs/camp-buildings.json";
    private const string Buildings = "config/buildings.json";

    /// <summary>The art of the camp as it is before the pack of the buildings is read into it.</summary>
    private static CampArtModel Fresh()
    {
        CampArtModel model = CampWorldCueTests.Packaged().Model;
        model.Atlases.Remove(key: CampBuildingArt.Pack).ShouldBeTrue();
        foreach (string id in (string[])["left.barracks.1", "right.sawmill.1", "right.workshop.1"])
        {
            model.StructureReaches.Remove(key: id).ShouldBeTrue();
        }

        foreach ((string Pack, string Key) part in model.Rects.Keys.Where(predicate: row => row.Pack
                is CampBuildingArt.Pack).ToArray())
        {
            model.Rects.Remove(key: part).ShouldBeTrue();
        }

        return model;
    }

    private static JsonNode Atlas(JsonObject root)
    {
        return root["atlas"].ShouldNotBeNull();
    }

    private static JsonObject Row(JsonObject root, string list)
    {
        return root[list].ShouldNotBeNull().AsArray()[0].ShouldNotBeNull().AsObject();
    }

    private static void Box(JsonObject root, params int[] box)
    {
        Row(root: root, list: "parts")["atlasRect"] = new JsonArray(items: [.. box.Select(selector: number =>
                (JsonNode)number)]);
    }

    private static void Again(JsonObject root, string list)
    {
        root[list].ShouldNotBeNull().AsArray().Add(item: Row(root: root, list: list).DeepClone());
    }

    private static byte[] Edited(string path, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: Content(path: path)).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static string Refused(Action read)
    {
        return Should.Throw<InvalidDataException>(actual: read).Message;
    }

    private static byte[] Content(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/content",
                path3: path));
    }
}
