using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves what an archer without a player looks at before the host shoots for it.</summary>
[Trait("Tier", "1")]
public sealed class ArcherSightTests
{
    /// <summary>A zombie within the danger distance is the target, the nearest first.</summary>
    [Fact]
    public void For_NearestZombieInRange()
    {
        EquipmentProjectionSubject archer = Subject(id: "a", x: 0, bow: true);
        EquipmentProjectionSubject far = Subject(id: "z3", x: 13_000, hostile: true);
        EquipmentProjectionFrame frame = Frame(actors:
        [
            archer, Subject(id: "z1", x: 9000, hostile: true), Subject(id: "z2", x: -6000, hostile: true), far,
        ]);

        (double x, double y) sight = ArcherSight.For(archer: archer, frame: frame, prey: _none).ShouldNotBeNull();

        sight.x.ShouldBeInRange(from: -6100, to: -5900);
        sight.y.ShouldBeGreaterThan(expected: 1000, customMessage: "above the middle of the body: the arrow falls");
        ArcherSight.For(archer: archer, frame: Frame(actors: [archer, far]), prey: _none)
                .ShouldBeNull(customMessage: "too far to alarm");
    }

    /// <summary>A player shows its own draw, and nobody draws without a bow and arrows.</summary>
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void For_OnlyArchersWithoutAPlayer(bool bow, bool crowned, bool ready)
    {
        EquipmentProjectionSubject archer = Subject(id: "a", x: 0, bow: bow, crowned: crowned, ready: ready);

        ArcherSight.For(archer: archer, frame: Frame(actors: [archer, Subject(id: "z", x: 5000, hostile: true)]),
                prey: _none).ShouldBeNull();
    }

    /// <summary>A hunter raises the bow where the host lets it shoot, not on the way.</summary>
    [Fact]
    public void For_HunterLooksAtItsAnimalFromTheStance()
    {
        using var world = JsonDocument.Parse(json: """
            { "Ground": 2000, "Wildlife": [{ "Id": "deer-1", "X": 40000.5 }, { "Id": "deer-2", "X": 1 }],
              "People": [{ "Id": "a", "Activity": "Hunting", "TargetId": "deer-1" },
                { "Id": "b", "Activity": "Hunting", "TargetId": null },
                { "Id": "c", "Activity": "Building", "TargetId": "deer-2" },
                { "Id": "d", "Activity": "Hunting", "TargetId": "gone" }] }
            """);
        ImmutableDictionary<string, (double x, double y)> prey = ArcherSight.Prey(world: world.RootElement);

        prey.Keys.ShouldBe(expected: ["a"]);
        prey["a"].ShouldBe(expected: (40000.5, 2500));
        EquipmentProjectionSubject walking = Subject(id: "a", x: 20_000, bow: true);
        EquipmentProjectionSubject standing = Subject(id: "a", x: 27_000, bow: true);
        ArcherSight.For(archer: walking, frame: Frame(actors: [walking]), prey: prey).ShouldBeNull();
        ArcherSight.For(archer: standing, frame: Frame(actors: [standing]), prey: prey).ShouldNotBeNull()
                .x.ShouldBeInRange(from: 39_000, to: 40_001);
    }

    /// <summary>A world without camp rows has no hunters.</summary>
    [Fact]
    public void Prey_WorldWithoutACamp()
    {
        using var world = JsonDocument.Parse(json: """{ "Ground": 0 }""");
        ArcherSight.Prey(world: world.RootElement).ShouldBeEmpty();
    }

    private static readonly IReadOnlyDictionary<string, (double x, double y)> _none =
            ImmutableDictionary<string, (double x, double y)>.Empty;

    private static EquipmentProjectionFrame Frame(ImmutableArray<EquipmentProjectionSubject> actors)
    {
        return new EquipmentProjectionFrame(revision: 1, elapsed: 1000, origin: 0, ground: 0, actors: actors,
                corpses: [], arrows: []);
    }

    private static EquipmentProjectionSubject Subject(string id, double x, bool bow = false, bool crowned = false,
            bool hostile = false, bool ready = true)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-01", at: (x, 0), facing: 1, layers: bow
                ? [new EquipmentProjectionLayer(slot: "left", item: "IT-07", broken: false)] : [], crowned: crowned,
                hostile: hostile, movement: "idle", arrowReady: ready);
    }
}
