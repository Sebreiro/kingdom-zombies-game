using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that zombies and their corpses travel in chunks from the host to the picture of a guest, that every count
/// arrives complete and that a broken chunk is refused. The class runs in <see cref="CampSerialGroup"/>, so its time
/// check does not measure the load of other classes.
/// </summary>
[Trait("Tier", "1")]
[Collection(name: nameof(CampSerialGroup))]
public sealed class HostileRowsTests
{
    /// <summary>
    /// A spitter that shoots a bow and a dead bloater reach a guest with the text of the host's world. The guest's
    /// picture has the place, the facing, the movement, the worn items with the broken mark, the strike with its aim,
    /// the flinch and the height, and for the corpse its loot target, its zombie and its time of death.
    /// </summary>
    [Fact]
    public void HostileRows_OneZombieOneBody_ReachTheGuest()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        host.Step(elapsedMilliseconds: 1000);
        FoundationCoordinator guest = room.Join(sender: 2);
        long now = CampCoherenceTests.Elapsed(session: host);
        RunSurvivor spitter = Zombie(definitions: host.Definitions, id: "zombie-000001", role: "spitter", x: 60_006)
                with
        {
            MovementPose = "faster",
            MovementAt = now,
            StrikeAt = now - 100,
            AttackAvailableAt = now + 900.5m,
            StrikeAim = new CombatAim(x: -4000.25, y: 800),
            FlinchAt = now - 249,
            HeightSubunits = 1204,
        };
        RunSurvivor bloater = Zombie(definitions: host.Definitions, id: "zombie-000002", role: "bloater", x: -70_014)
                with
        { Health = 0 };
        Enter(session: host, arrivals:
        [
            (spitter, [("IT-11", "torso-clothing", false), ("IT-12", "legs", false), ("IT-17", "boots", true),
                ("IT-07", "left-hand", false), ("IT-02", "right-hand", false)]),
            (bloater, [("IT-12", "legs", false)]),
        ]);
        Deliver(room: room, guest: guest);
        SameWorld(guest: guest, host: host);
        EquipmentProjectionFrame frame = Frame(guest: guest);
        EquipmentProjectionSubject alive = frame.Actors.Single(predicate: row => row.Id is "zombie-000001");
        (alive.Archetype, alive.SurvivorId, alive.Hostile, alive.Facing, alive.Movement, alive.ArrowReady)
                .ShouldBe(expected: ("spitter", null, true, -1, "faster", true));
        alive.At.ShouldBe(expected: (60_010d, 1200d));
        alive.Body.ShouldBe(expected: RigBodies.For(id: "zombie-000001", hostile: true));
        alive.Layers.Select(selector: layer => (layer.Slot, layer.Item, layer.Broken)).ShouldBe(expected:
                [("torso", "IT-11", false), ("legs", "IT-12", false), ("boots", "IT-17", true),
                    ("left", "IT-07", false), ("right", "IT-02", false)]);
        (alive.StrikeAt, alive.StrikeUntil, alive.Aim, alive.FlinchAt, alive.DiedAt).ShouldBe(expected:
                (now - 100, now + 900.5, (-4000.25, 800), now - 249, null));
        EquipmentProjectionSubject dead = frame.Corpses.Single(predicate: row => row.SurvivorId is "zombie-000002");
        LootDeath death = CampCoherenceTests.Root(session: host).Loot.Deaths["zombie-000002"];
        (dead.Id, dead.Archetype, dead.DiedAt, dead.At, dead.Facing, dead.Movement).ShouldBe(expected:
                (death.CorpseId, "bloater", (double)now, (-70_010d, 0d), 1, "idle"));
        dead.Layers.Select(selector: layer => layer.Item).ShouldBe(expected: ["IT-12"]);
        HostileRows.Place(world: guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull(),
                corpse: death.CorpseId).ShouldBe(expected: (-70_010d, 0d));
    }

    /// <summary>
    /// A stand-in without an archetype and the corpse of a survivor keep their rows with the same members as before.
    /// A dead zombie has no row among the corpses and none among the loot places.
    /// </summary>
    [Fact]
    public void HostileRows_StandInAndSurvivor_StayInTheirRows()
    {
        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: 1000);
        session.TryAddHostile(id: "stand-in", position: 50_000, facing: -1, health: 40).ShouldBeTrue();
        RunSurvivor killed = CampCoherenceTests.Root(session: session).Population.Survivors.Single(predicate: row =>
                row.Id is "survivor-08") with
        { Health = 0 };
        Enter(session: session, arrivals:
        [
            (killed, []),
            (Zombie(definitions: session.Definitions, id: "zombie-000001", role: "brute", x: 90_000), []),
            (Zombie(definitions: session.Definitions, id: "zombie-000002", role: "runner", x: 80_000) with
            { Health = 0 }, [("IT-12", "legs", false)]),
        ]);
        ImmutableDictionary<string, LootDeath> deaths = CampCoherenceTests.Root(session: session).Loot.Deaths;
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        JsonElement actor = Rows(world: world, name: "Actors").Single(predicate: row => Is(row: row, id: "stand-in"));
        actor.EnumerateObject().Select(selector: member => member.Name).ShouldBe(expected:
                ["Id", "X", "Y", "Facing", "Hostile", "BindingId", "Movement", "StrikeAt", "StrikeUntil", "AimX",
                    "AimY", "FlinchAt", "ArrowReady", "Equipment"]);
        Rows(world: world, name: "Actors").Length.ShouldBe(expected: 8);
        JsonElement corpse = Rows(world: world, name: "Corpses").ShouldHaveSingleItem();
        corpse.EnumerateObject().Select(selector: member => member.Name).ShouldBe(expected:
                ["Id", "SurvivorId", "X", "Y", "Facing", "Hostile", "At", "Equipment"]);
        corpse.GetProperty(propertyName: "SurvivorId").GetString().ShouldBe(expected: "survivor-08");
        corpse.GetProperty(propertyName: "Equipment").GetArrayLength().ShouldBe(expected: 3);
        JsonElement[] loot = Rows(world: world, name: "Loot");
        loot.Count(predicate: row => Is(row: row, id: deaths["survivor-08"].CorpseId)).ShouldBe(expected: 1);
        loot.Count(predicate: row => Is(row: row, id: deaths["zombie-000002"].CorpseId)).ShouldBe(expected: 0);
        Column(world: world, name: "Hostiles", column: "Ids").ShouldBe(expected: ["zombie-000001"]);
        Column(world: world, name: "Bodies", column: "Ids").ShouldBe(expected: ["zombie-000002"]);
        Column(world: world, name: "Bodies", column: "Targets").ShouldBe(expected:
                [deaths["zombie-000002"].CorpseId]);
        EquipmentProjectionFrame frame = FoundationEquipmentProjection.Read(revision: 1, world: world);
        frame.Actors.Single(predicate: row => row.Id is "stand-in").Archetype.ShouldBeNull();
        EquipmentProjectionSubject body = frame.Corpses.Single(predicate: row => row.SurvivorId is "survivor-08");
        (body.Archetype, body.Hostile).ShouldBe(expected: (null, false));
    }

    /// <summary>
    /// The core and the client hold the same 31 letters and the same archetypes. Every pair that a picture accepts
    /// has one letter, and no other pair of a slot and an item has one.
    /// </summary>
    [Fact]
    public void HostileRows_Tables_CoverEveryAllowedPair()
    {
        string.Concat(values: HostileProjections.Letters.Select(selector: row => row.letter)).ShouldBe(
                expected: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcde");
        HostileRows.Letters.Distinct().Count().ShouldBe(expected: 31);
        FoundationSession session = Opened();
        RunDefinitions definitions = session.Definitions;
        JsonNode world = JsonNode.Parse(json: session.ReadRunPublic().ShouldNotBeNull().world.GetRawText())
                .ShouldNotBeNull();
        JsonArray actors = world["Actors"].ShouldNotBeNull().AsArray();
        while (actors.Count > 1)
        {
            actors.RemoveAt(index: 1);
        }

        string[] slots = [.. HostileProjections.Letters.Select(selector: row => row.slot).Distinct(
                comparer: StringComparer.Ordinal), "hands"];
        var drawn = new List<(string slot, string item)>();
        var allowed = new List<(string slot, string item)>();
        foreach ((string slot, string item) in slots.SelectMany(selector: slot => definitions.Items.Keys
                .Append(element: "IT-99").Select(selector: item => (slot, item))))
        {
            if (Drawn(world: world, slot: slot, item: item) is { } layer)
            {
                allowed.Add(item: (slot, item));
                drawn.Add(item: (layer.Slot, layer.Item));
            }
        }

        allowed.Order().ShouldBe(expected: HostileProjections.Letters.Select(selector: row => (row.slot, row.item))
                .Order());
        drawn.Order().ShouldBe(expected: HostileRows.Letters.Order());
        HostileRows.Letters.ShouldBe(expected: HostileProjections.Letters.Select(selector: row =>
                (Drawn(world: world, slot: row.slot, item: row.item).ShouldNotBeNull().Slot, row.item)));
        ProgressionReader.ArchetypeIds.ShouldBe(expected: HostileRows.Archetypes);
        definitions.Campaign.Zombies.Archetypes.Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: HostileRows.Archetypes.Order(comparer: StringComparer.Ordinal));
    }

    /// <summary>Gets the layer that the picture makes of one worn item of a survivor, or null when it refuses it.
    /// </summary>
    private static EquipmentProjectionLayer? Drawn(JsonNode world, string slot, string item)
    {
        world["Actors"].ShouldNotBeNull()[0].ShouldNotBeNull()["Equipment"] = new JsonArray(new JsonObject
        {
            ["Slot"] = slot,
            ["DefinitionId"] = item,
            ["Broken"] = false,
        });
        try
        {
            return FoundationEquipmentProjection.Read(revision: 1, world: JsonSerializer.SerializeToElement(
                    value: world)).Actors.Single().Layers.Single();
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static FoundationSession Opened()
    {
        return new FoundationSession(sessionId: "crowd", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation, authoredCamp: true);
    }

    private static RunSurvivor Zombie(RunDefinitions definitions, string id, string role, long x)
    {
        return new RunSurvivor(id: id, positionSubunits: x, facing: x < 0 ? 1 : -1,
                health: definitions.Campaign.Zombies.Archetypes[role].Health, stamina: definitions.MaximumStamina,
                role: role) with
        { Hostile = true };
    }

    /// <summary>
    /// Publishes the given rows with their worn items; a row of a known ID replaces the old one. A row without health
    /// dies now and leaves a corpse with its items.
    /// </summary>
    private static void Enter(FoundationSession session, IReadOnlyCollection<(RunSurvivor row,
            (string item, string slot, bool broken)[] outfit)> arrivals)
    {
        RunPublication root = CampCoherenceTests.Root(session: session);
        var known = arrivals.Select(selector: arrival => arrival.row.Id).ToHashSet(comparer: StringComparer.Ordinal);
        RunPopulation current = root.Population;
        var population = new RunPopulation(survivors: [.. current.Survivors.Where(predicate: row =>
                !known.Contains(item: row.Id)).Concat(second: arrivals.Select(selector: arrival => arrival.row))
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)], leases: current.Leases,
                issuedBindings: current.IssuedBindings, lastControlGeneration: current.LastControlGeneration);
        long next = root.Inventory.NextItemId;
        InventoryItem[] items = [.. arrivals.SelectMany(selector: arrival => arrival.outfit.Select(selector: worn =>
                Worn(definitions: root.Definitions, id: next++, worn: worn, owner: arrival.row.Id)))];
        RunWorld world = root.World.WithHostiles(hostiles: [.. root.World.Hostiles, .. arrivals.Where(predicate:
                arrival => arrival.row.Hostile && arrival.row.Health > 0).Select(selector: arrival => new WorldHostile(
                        id: arrival.row.Id, contact: root.World.ActorContact(survivor: arrival.row)))]);
        ImmutableArray<DamageHit> hits = [.. arrivals.Where(predicate: arrival => arrival.row.Health == 0)
                .Select(selector: arrival => new DamageHit(sourceId: "survivor-02", targetId: arrival.row.Id, raw: 9,
                        damage: 9, healthBefore: 9, healthAfter: 0, at: root.ElapsedMilliseconds))];
        LootFrame frame = RunDeathAndLoot.ApplyDeaths(world: world, population: population,
                inventory: root.Inventory.WithItems(items: [.. root.Inventory.Items, .. items], nextItemId: next),
                state: root.Loot, hits: hits);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: frame.World,
                population: frame.Population, inventory: frame.Inventory, loot: frame.Loot).ShouldBeTrue();
    }

    private static InventoryItem Worn(RunDefinitions definitions, long id, (string item, string slot, bool broken) worn,
            string owner)
    {
        ItemDefinition rule = definitions.Items[worn.item];
        return new InventoryItem(id: id, definitionId: worn.item, quantity: 1, condition: worn.broken ? 0
                : rule.MaximumCondition, location: new Equipment(survivorId: owner, slot: worn.slot),
                storageGrid: rule.Storage);
    }

    /// <summary>Lets the host publish without a step of the clock until the guest has the newest world.</summary>
    private static void Deliver(SurvivorsPublicationTests.Room room, FoundationCoordinator guest)
    {
        for (int pass = 0; pass < 8; pass++)
        {
            room.Host.PendingPublication = true;
            room.Exchange(sender: 2, guest: guest);
        }
    }

    private static void SameWorld(FoundationCoordinator guest, FoundationSession host)
    {
        guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetRawText().ShouldBe(
                expected: host.ReadRunPublic().ShouldNotBeNull().world.GetRawText());
    }

    private static EquipmentProjectionFrame Frame(FoundationCoordinator guest)
    {
        FoundationRunReadback readback = guest.ReadRunRender().ShouldNotBeNull();
        return FoundationEquipmentProjection.Read(revision: readback.Roster.Revision,
                world: readback.World.ShouldNotBeNull());
    }

    private static JsonElement[] Rows(JsonElement world, string name)
    {
        return [.. world.GetProperty(propertyName: name).EnumerateArray()];
    }

    private static string?[] Column(JsonElement world, string name, string column)
    {
        return [.. Rows(world: world, name: name).SelectMany(selector: row => row.GetProperty(propertyName: column)
                .EnumerateArray()).Select(selector: value => value.GetString())];
    }

    private static bool Is(JsonElement row, string id)
    {
        return row.GetProperty(propertyName: "Id").ValueEquals(text: id);
    }
}
