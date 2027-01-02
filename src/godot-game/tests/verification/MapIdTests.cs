using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampaignTableRuleTests;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the map cannot load with an ID with which a run does not start, does not go on or does not load, and
/// that a run plays and loads with every ID next to such a one.
/// </summary>
[Trait("Tier", "1")]
public sealed class MapIdTests
{
    /// <summary>
    /// A run gives some IDs itself: to the main building, the stash, each zombie and each pile. It keeps three forms of
    /// names for its piles, also where it would never give the whole ID. A blank ID is refused by every save. An animal
    /// carries the ID of its zone, and the inventory refuses an owner with a control character.
    /// </summary>
    [Theory]
    [InlineData("portals")]
    [InlineData("walls")]
    [InlineData("towers")]
    [InlineData("clearings")]
    [InlineData("plants")]
    [InlineData("wildlifeZones")]
    public void IdThatARunCannotHold_IsRefused(string group)
    {
        const string Word = "must be a text of 1 to 128 characters and not only spaces";
        const string Control = "must not hold a control character";
        const string Pile = "is kept for belongings on the ground";
        foreach ((string id, string reason) in new[]
        {
            (" ", Word), ("\t", Word), ("left\nzone", Control), ("left\tzone", Control),
            ("left\u007Fzone", Control), ("left\u0085zone", Control), ("left\n.drop.1", Control),
            ("main", "is an ID that a run gives to the main building"),
            ("foundation.stash", "is an ID that a run gives to the stash"),
            ("zombie-000001", "is an ID that a run gives to a zombie"),
            ("zombie-999999", "is an ID that a run gives to a zombie"), ("run.corpse.1", Pile), ("run.pile.27", Pile),
            ("survivor-01.drop.1", Pile), ("carcass.left.wildlife.1.d1.deer.0", Pile), ("run.wall", Pile),
            ("carcass.hill", Pile), ("left.drop.point", Pile),
        })
        {
            Message(edits: Set(path: Map, field: "/" + group + "/1/id", value: id)).ShouldBe(
                    expected: "RUN_DEFINITION_INVALID " + Map + ": " + group + ".1.id, value "
                            + JsonSerializer.Serialize(value: id) + ", " + reason);
        }
    }

    /// <summary>
    /// The ID of an archer has the ID of its tower in it, and the ID of a dead animal that of its zone. The longest
    /// IDs with room for both load and play, and one character more is refused.
    /// </summary>
    [Fact]
    public void IdWithoutRoomForItsParts_IsRefused()
    {
        string tower = "t".PadRight(totalWidth: 120, paddingChar: 't');
        PlaysAndLoads(renamed: ("left.tower.1", tower));
        Message(edits: Named(old: "left.tower.1", name: tower + "t")).ShouldBe(
                expected: "RUN_DEFINITION_INVALID content/config/towers.json: resources.sockets, value guard-0, makes "
                        + "the ID of an archer longer than 128 characters on the tower " + tower + "t of " + Map);
        string zone = "z".PadRight(totalWidth: 97, paddingChar: 'z');
        PlaysAndLoads(renamed: ("left.wildlife.1", zone));
        Message(edits: Named(old: "left.wildlife.1", name: zone + "z")).ShouldBe(
                expected: "RUN_DEFINITION_INVALID " + Map + ": wildlifeZones.0.id, value " + zone[..64]
                        + ", is too long: the ID of a dead animal has it in it, and a saved run holds IDs of at most "
                        + "128 characters");
    }

    /// <summary>
    /// The ID of a retaliation wave is the ID of the destroyed portal, a dot and the ID of the source. With dots in the
    /// names two pairs of portals can make one ID, and the second wave would never come. Names with dots that make
    /// different IDs load.
    /// </summary>
    [Fact]
    public void PortalNamesThatMakeOneWaveId_AreRefused()
    {
        (string, string, JsonNode?)[] first = [.. Named(old: "left.portal.1", name: "a.b"),
            .. Named(old: "right.portal.1", name: "x"), .. Named(old: "left.portal.2", name: "a")];
        Message(edits: [.. first, .. Named(old: "right.portal.2", name: "b.y")]).ShouldBeNull();
        string? message = Message(edits: [.. first, .. Named(old: "right.portal.2", name: "b.x")]);
        message.ShouldNotBeNull().ShouldStartWith(expected: "RUN_DEFINITION_INVALID " + Map + ": portals.");
        message.ShouldEndWith(expected: ".id, value a, makes the wave ID wave.retaliation.a.b.x with the portal b.x, "
                + "and the portals a.b and x make the same one");
    }

    /// <summary>
    /// The ID of an archer is the ID of its building, a dot and the ID of its place there. A run stops when two archers
    /// have one ID.
    /// </summary>
    [Fact]
    public void TowerNamesThatMakeOneArcherId_AreRefused()
    {
        const string Towers = "content/config/towers.json";
        (string, string, JsonNode?)[] places =
        [
            .. Set(path: Towers, field: "/resources/sockets/1/sockets/1/id", value: "b.guard-0"),
            .. Set(path: "content/config/structures.json", field: "/tiers/7/socketRefs/1", value: "b.guard-0"),
        ];
        Message(edits: places).ShouldBeNull();
        Message(edits: [.. places, .. Named(old: "left.tower.2", name: "left.tower.1.b")]).ShouldBe(
                expected: "RUN_DEFINITION_INVALID " + Towers + ": resources.sockets, value left.tower.1.b.guard-0, is "
                        + "the ID of an archer on left.tower.1 and of one on left.tower.1.b of " + Map);
    }

    /// <summary>
    /// An ID that only looks like one of the run is good at every place. Each run gives one of the six names to each of
    /// the six places, and over the six runs every place has every name.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void OrdinaryIds_PlayAndLoad(int turn)
    {
        string[] places = ["left.portal.1", "left.wall.1", "left.tower.1", "left.clearing.1", "left.berry.1",
            "left.wildlife.1"];
        string[] names = ["zombie-1", "zombie-1000000", "Main", "stash", "running", "a b"];
        PlaysAndLoads(renamed: [.. places.Select(selector: (place, index) => (place,
                names[(index + turn) % names.Length]))]);
    }

    /// <summary>Plays the siege of the camp over the first dawn and dusk, and loads each save of it.</summary>
    private static void PlaysAndLoads(params (string old, string name)[] renamed)
    {
        RunDefinitions tables = Load(edits: [.. renamed.SelectMany(selector: place => Named(old: place.old,
                name: place.name))]);
        FoundationSession run = Siege(tables: tables);
        foreach (int steps in new[] { 0, 20, 300 })
        {
            for (int step = 0; step < steps; step++)
            {
                run.Step(elapsedMilliseconds: 10_000);
            }

            Siege(tables: tables).TryRestoreRunSnapshot(data: run.CaptureRunSnapshot(), error: out string? error)
                    .ShouldBeTrue(customMessage: string.Join(separator: ", ", values: renamed) + " " + error);
        }
    }

    private static FoundationSession Siege(RunDefinitions tables)
    {
        return CampCombatFixture.CreateCamp(mode: "camp-siege", sessionId: "scenario", playerId: "host",
                actorId: "actor", definitions: tables);
    }

    private static (string, string, JsonNode?)[] Named(string old, string name)
    {
        return [.. Renamed(old: old, name: name, own: true)];
    }
}
