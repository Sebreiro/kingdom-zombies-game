using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Sound.Characters;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what the sounds of the camp read from the public world: the same rows as the pictures, and nothing of a
/// collection that is broken.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampSoundWorldTests
{
    /// <summary>The world gives its clock, the bell, the rings, the buildings that work and the foragers.</summary>
    [Fact]
    public void World_GivesWhatTheCampSounds()
    {
        SoundCampWorld camp = Read(world: World());
        (camp.Elapsed, camp.SawCycle, camp.WorkshopGap, camp.Bell).ShouldBe(expected: (5_000, 800, 1_600, ("main", 0)));
        camp.Alarms.ShouldBe(expected: [(3, 4_900)]);
        camp.Sawmills.ShouldBe(expected: [("saw", 13_100, true), ("saw-2", 20_000, false)]);
        camp.Workshops.ShouldBe(expected: [("bench", 30_000, true)]);
        camp.Foragers.ShouldBe(expected: ["b"]);
    }

    /// <summary>A building that does not stand is silent, whatever its Works row says.</summary>
    [Fact]
    public void World_BuildingDoesNotStand_IsSilent()
    {
        foreach (string state in (string[])["Frame", "Destroyed"])
        {
            JsonNode world = World();
            Row(world: world, list: "Sites", index: 1)["State"] = state;
            Read(world: world).Sawmills.Select(selector: saw => saw.Works).ShouldBe(expected: [false, false],
                    customMessage: state);
        }
    }

    /// <summary>
    /// A broken collection is silent and the others still sound. Broken site rows silence the bell and the buildings,
    /// because their place is not known.
    /// </summary>
    [Fact]
    public void World_BrokenCollection_IsSilentAlone()
    {
        JsonNode people = World();
        _ = Row(world: people, list: "People", index: 0).Remove(propertyName: "Activity");
        SoundCampWorld camp = Read(world: people);
        (camp.Foragers.Length, camp.Alarms.Length, camp.Sawmills[0].Works).ShouldBe(expected: (0, 1, true));
        JsonNode works = World();
        _ = Row(world: works, list: "Works", index: 0).Remove(propertyName: "Working");
        camp = Read(world: works);
        (camp.Foragers.Length, camp.Sawmills[0].Works, camp.Workshops[0].Works).ShouldBe(expected: (1, false, false));
        JsonNode sites = World();
        _ = Row(world: sites, list: "Sites", index: 1).Remove(propertyName: "State");
        camp = Read(world: sites);
        (camp.Bell is null, camp.Sawmills.IsEmpty, camp.Foragers.Length).ShouldBe(expected: (true, true, 1));
        JsonNode events = World();
        _ = Row(world: events, list: "CampEvents", index: 1).Remove(propertyName: "At");
        camp = Read(world: events);
        (camp.Alarms.IsEmpty, camp.Sawmills[0].Works).ShouldBe(expected: (true, true));
    }

    /// <summary>
    /// The world is read once for each moment of its clock. Without a world or its clock there is no camp to hear.
    /// </summary>
    [Fact]
    public void World_SameMoment_IsReadOnce()
    {
        JsonElement world = JsonSerializer.SerializeToElement(value: World());
        var first = SoundCampWorld.Read(world: world, times: (800, 1_600), last: SoundCampWorld.None);
        SoundCampWorld.Read(world: world, times: (800, 1_600), last: first).ShouldBeSameAs(expected: first);
        SoundCampWorld.Read(world: default, times: (800, 1_600), last: first).ShouldBeSameAs(
                expected: SoundCampWorld.None);
        JsonNode timeless = World();
        timeless["Elapsed"] = "5000";
        Read(world: timeless).ShouldBeSameAs(expected: SoundCampWorld.None);
        SoundCampWorld.None.Elapsed.ShouldBe(expected: -1);
    }

    private static SoundCampWorld Read(JsonNode world)
    {
        return SoundCampWorld.Read(world: JsonSerializer.SerializeToElement(value: world), times: (800, 1_600),
                last: SoundCampWorld.None);
    }

    private static JsonObject Row(JsonNode world, string list, int index)
    {
        return world[list].ShouldNotBeNull().AsArray()[index].ShouldNotBeNull().AsObject();
    }

    /// <summary>
    /// Makes a camp at 5000 ms with two sawmills, of which the first works, a workshop that works, a forager and a
    /// ring of the bell after another event.
    /// </summary>
    private static JsonNode World()
    {
        JsonElement[] sites =
        [
            Fixture.Site(id: "main", kind: "Main"),
            Fixture.Site(id: "saw", kind: "Sawmill", x: 13_100),
            Fixture.Site(id: "saw-2", kind: "Sawmill", x: 20_000),
            Fixture.Site(id: "bench", kind: "Workshop", x: 30_000),
        ];
        JsonElement[] works =
        [
            Fixture.Works(id: "saw", kind: "Sawmill", workers: 1, limit: 2),
            Fixture.Works(id: "saw-2", kind: "Sawmill", limit: 2),
            Fixture.Works(id: "bench", kind: "Workshop", workers: 1, limit: 1),
        ];
        JsonElement[] people =
        [
            Fixture.Person(id: "a", ordinal: 1),
            Fixture.Person(id: "b", ordinal: 2, role: "gatherer", activity: "Foraging"),
        ];
        JsonElement[] events =
        [
            JsonSerializer.SerializeToElement(value: new { Id = 2, Kind = "Other", At = 4_800 }),
            JsonSerializer.SerializeToElement(value: new { Id = 3, Kind = "AlarmRung", At = 4_900 }),
        ];
        JsonNode world = JsonSerializer.SerializeToNode(value: Fixture.World(people: people, sites: sites,
                works: works, events: events)).ShouldNotBeNull();
        world["Elapsed"] = 5_000;
        Row(world: world, list: "Works", index: 0)["Working"] = true;
        Row(world: world, list: "Works", index: 2)["Working"] = true;
        return world;
    }
}
