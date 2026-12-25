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
    /// A run gives some IDs itself: to the main building, the stash, each zombie and each pile. A blank ID is refused
    /// by every save.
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
        const string Pile = "is an ID that a run gives to belongings on the ground";
        foreach ((string id, string reason) in new[]
        {
            (" ", Word), ("\t", Word), ("main", "is an ID that a run gives to the main building"),
            ("foundation.stash", "is an ID that a run gives to the stash"),
            ("zombie-000001", "is an ID that a run gives to a zombie"),
            ("zombie-999999", "is an ID that a run gives to a zombie"), ("run.corpse.1", Pile), ("run.pile.27", Pile),
            ("survivor-01.drop.1", Pile), ("carcass.left.wildlife.1.d1.deer.0", Pile),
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
        PlaysAndLoads(old: "left.tower.1", name: tower);
        Message(edits: Named(old: "left.tower.1", name: tower + "t")).ShouldBe(
                expected: "RUN_DEFINITION_INVALID content/config/towers.json: resources.sockets, value guard-0, makes "
                        + "the ID of an archer longer than 128 characters on the tower " + tower + "t of " + Map);
        string zone = "z".PadRight(totalWidth: 97, paddingChar: 'z');
        PlaysAndLoads(old: "left.wildlife.1", name: zone);
        Message(edits: Named(old: "left.wildlife.1", name: zone + "z")).ShouldBe(
                expected: "RUN_DEFINITION_INVALID " + Map + ": wildlifeZones.0.id, value " + zone[..64]
                        + ", is too long: the ID of a dead animal has it in it, and a saved run holds IDs of at most "
                        + "128 characters");
    }

    /// <summary>An ID that only looks like one of the run is good at every place.</summary>
    [Theory]
    [InlineData("left.portal.1")]
    [InlineData("left.wall.1")]
    [InlineData("left.tower.1")]
    [InlineData("left.clearing.1")]
    [InlineData("left.berry.1")]
    [InlineData("left.wildlife.1")]
    public void OrdinaryId_PlaysAndLoads(string old)
    {
        foreach (string name in new[] { "zombie-1", "zombie-1000000", "Main", "stash", "running", "a b" })
        {
            PlaysAndLoads(old: old, name: name);
        }
    }

    /// <summary>Plays the siege of the camp over the first dawn and dusk, and loads each save of it.</summary>
    private static void PlaysAndLoads(string old, string name)
    {
        RunDefinitions tables = Load(edits: Named(old: old, name: name));
        FoundationSession run = Siege(tables: tables);
        foreach (int steps in new[] { 0, 20, 300 })
        {
            for (int step = 0; step < steps; step++)
            {
                run.Step(elapsedMilliseconds: 10_000);
            }

            Siege(tables: tables).TryRestoreRunSnapshot(data: run.CaptureRunSnapshot(), error: out string? error)
                    .ShouldBeTrue(customMessage: old + " " + name + " " + error);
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
