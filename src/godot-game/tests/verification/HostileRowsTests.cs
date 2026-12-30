using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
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
    /// picture has the place, the facing, the movement, the worn items with the broken mark, the strike with its aim
    /// and its number, the flinch and the height, and for the corpse its loot target, its zombie and its time of death.
    /// </summary>
    [Fact]
    public void HostileRows_OneZombieOneBody_ReachTheGuest()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        host.Step(elapsedMilliseconds: 1000);
        Explore(session: host);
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
            Strikes = int.MinValue,
            FlinchAt = now - 299,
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
        (alive.Archetype, alive.Survivor, alive.Hostile, alive.Facing, alive.Movement, alive.ArrowReady)
                .ShouldBe(expected: ("spitter", null, true, -1, "faster", true));
        alive.At.ShouldBe(expected: (60_010d, 1200d));
        alive.Body.ShouldBe(expected: "CH-06");
        alive.Layers.Select(selector: layer => (layer.Slot, layer.Item, layer.Broken)).ShouldBe(expected:
                [("torso", "IT-11", false), ("legs", "IT-12", false), ("boots", "IT-17", true),
                    ("left", "IT-07", false), ("right", "IT-02", false)]);
        (alive.StrikeAt, alive.StrikeUntil, alive.Aim, alive.FlinchAt, alive.DiedAt).ShouldBe(expected:
                (now - 100, now + 900.5, (-4000.25, 800), now - 299, null));
        alive.Strike.ShouldBe(expected: int.MinValue);
        EquipmentProjectionSubject moved = alive.Moved(at: (1, 2));
        (moved.At, moved.Archetype, moved.Strike).ShouldBe(expected: ((1d, 2d), "spitter", int.MinValue));
        EquipmentProjectionSubject dead = frame.Corpses.Single(predicate: row => row.Survivor is "zombie-000002");
        LootDeath death = CampCoherenceTests.Root(session: host).Loot.Deaths["zombie-000002"];
        (dead.Id, dead.Archetype, dead.DiedAt, dead.At, dead.Facing, dead.Movement).ShouldBe(expected:
                (death.CorpseId, "bloater", (double)now, (-70_010d, 0d), 1, "idle"));
        dead.Body.ShouldBe(expected: "CH-08");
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
        Explore(session: session);
        session.TryAddHostile(id: "stand-in", position: 50_000, facing: -1, health: 40).ShouldBeTrue();
        RunSurvivor killed = CampCoherenceTests.Root(session: session).Population.Survivors.Single(predicate: row =>
                row.Id is "survivor-06") with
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
                ["Id", "X", "Y", "Facing", "Hostile", "BindingId", "Movement", "StrikeAt", "StrikeUntil", "Strike",
                    "StrikeHand", "StrikeTurn", "AimX", "AimY", "DrawAt", "DrawUntil", "BagAt", "BagOpen", "EatAt",
                    "ReachAt", "Fatigue", "FlinchAt", "ArrowReady", "LeftShieldUp", "RightShieldUp", "StrikeHeavy",
                    "WindUp", "ShoveAt", "Hit", "Fall", "Hurt", "Equipment"]);
        Rows(world: world, name: "Actors").Length.ShouldBe(expected: 6);
        JsonElement corpse = Rows(world: world, name: "Corpses").ShouldHaveSingleItem();
        corpse.EnumerateObject().Select(selector: member => member.Name).ShouldBe(expected:
                ["Id", "SurvivorId", "X", "Y", "Facing", "Hostile", "At", "Equipment"]);
        corpse.GetProperty(propertyName: "SurvivorId").GetString().ShouldBe(expected: "survivor-06");
        corpse.GetProperty(propertyName: "Equipment").GetArrayLength().ShouldBe(expected: 3);
        JsonElement[] loot = Rows(world: world, name: "Loot");
        loot.Count(predicate: row => Is(row: row, id: deaths["survivor-06"].CorpseId)).ShouldBe(expected: 1);
        loot.Count(predicate: row => Is(row: row, id: deaths["zombie-000002"].CorpseId)).ShouldBe(expected: 0);
        Column(world: world, name: "Hostiles", column: "Ids").ShouldBe(expected: ["zombie-000001"]);
        Column(world: world, name: "Bodies", column: "Ids").ShouldBe(expected: ["zombie-000002"]);
        Column(world: world, name: "Bodies", column: "Targets").ShouldBe(expected:
                [deaths["zombie-000002"].CorpseId]);
        EquipmentProjectionFrame frame = FoundationEquipmentProjection.Read(revision: 1, world: world);
        frame.Actors.Single(predicate: row => row.Id is "stand-in").Archetype.ShouldBeNull();
        EquipmentProjectionSubject body = frame.Corpses.Single(predicate: row => row.Survivor is "survivor-06");
        (body.Archetype, body.Hostile).ShouldBe(expected: (null, false));
    }

    /// <summary>
    /// The core and the client hold the same 40 letters and the same archetypes. Every pair that a picture accepts
    /// has one letter, and no other pair of a slot and an item has one.
    /// </summary>
    [Fact]
    public void HostileRows_Tables_CoverEveryAllowedPair()
    {
        string.Concat(values: HostileProjections.Letters.Select(selector: row => row.letter)).ShouldBe(
                expected: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmn");
        HostileRows.Letters.Distinct().Count().ShouldBe(expected: 40);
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

    /// <summary>A guest reads every letter that the host can write as the layer of its slot and item.</summary>
    [Fact]
    public void HostileRows_EveryLetter_IsReadAsItsLayer()
    {
        for (int at = 0; at < HostileProjections.Letters.Length; at++)
        {
            JsonElement row = Changed(collection: "Bodies", path: "Looks/0",
                    value: $"\"{HostileProjections.Letters[at].letter}\"");
            HostileRows.Validate(collection: "Bodies", row: row);
            HostileRows.Read(collection: "Bodies", row: row, ground: 0)[0].Layers.Select(selector: layer =>
                    (layer.Slot, layer.Item, layer.Broken)).ShouldBe(expected: [(HostileRows.Letters[at].slot,
                            HostileRows.Letters[at].item, false)]);
        }
    }

    /// <summary>Two reads of one publication give the same document; a step gives a new one.</summary>
    [Fact]
    public void PublicWorld_SameRevision_BuildsOnce()
    {
        FoundationSession session = Opened();
        (FoundationSnapshot roster, JsonElement world) first = session.ReadRunPublic().ShouldNotBeNull();
        (FoundationSnapshot roster, JsonElement world) again = session.ReadRunPublic().ShouldNotBeNull();
        again.roster.ShouldBeSameAs(expected: first.roster);
        SameDocument(first: first.world, second: again.world).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 16);
        (FoundationSnapshot roster, JsonElement world) next = session.ReadRunPublic().ShouldNotBeNull();
        next.roster.Revision.ShouldBe(expected: first.roster.Revision + 1);
        SameDocument(first: first.world, second: next.world).ShouldBeFalse();
    }

    /// <summary>
    /// A guest with 41 waiting parts gets four of them with each of the next ten revisions and nothing is added. The
    /// other guest gets every one of these revisions. When the queue is empty, the slow guest gets the newest one.
    /// </summary>
    [Fact]
    public void PublicWorld_SlowGuest_KeepsOneWorldQueued()
    {
        var room = new SurvivorsPublicationTests.Room();
        _ = room.Join(sender: 2);
        _ = room.Join(sender: 3);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        (FoundationSnapshot roster, JsonElement world) = host.ReadRunPublic().ShouldNotBeNull();
        byte[] old = FoundationPublicWorld.Encode(roster: roster, world: world)[0];
        FoundationPeerBinding slow = room.Host.Link.Peers[2];
        slow.PublicParts = [.. Enumerable.Repeat(element: old, count: 41)];
        for (int pass = 1; pass <= 10; pass++)
        {
            room.HostPort.Sent.Clear();
            room.Receive(sender: 2, elapsed: 50);
            slow.PublicParts.Count().ShouldBe(expected: 41 - 4 * pass);
            Published(room: room, peer: 2).ShouldBe(expected: Enumerable.Repeat(element: roster.Revision, count: 4));
            Published(room: room, peer: 3).ShouldBe(expected: [host.Snapshot.Revision]);
        }

        room.HostPort.Sent.Clear();
        room.Receive(sender: 2, elapsed: 50);
        Published(room: room, peer: 2).ShouldBe(expected: [roster.Revision]);
        room.HostPort.Sent.Clear();
        room.Receive(sender: 2, elapsed: 50);
        Published(room: room, peer: 2).ShouldBe(expected: [host.Snapshot.Revision]);
    }

    /// <summary>
    /// The public world names no attempt, and a guest takes it. The same world with the attempt of another visit is
    /// refused and counted. Every other message without an attempt is refused, and the same one with the attempt of
    /// this visit is taken.
    /// </summary>
    [Fact]
    public void Attempt_OfAnotherVisit_IsRefused()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        host.Step(elapsedMilliseconds: 50);
        (FoundationSnapshot roster, JsonElement world) = host.ReadRunPublic().ShouldNotBeNull();
        byte[] state = FoundationPublicWorld.EncodeState(roster: roster, world: world).ShouldNotBeNull();
        Refused(room: room, guest: guest, data: Attempted(data: state, attempt: "another"));
        Taken(room: room, guest: guest, data: state);
        guest.ReadRunRender().ShouldNotBeNull().Roster.Revision.ShouldBe(expected: roster.Revision);

        host.Step(elapsedMilliseconds: 50);
        (roster, world) = host.ReadRunPublic().ShouldNotBeNull();
        byte[] part = FoundationPublicWorld.Encode(roster: roster, world: world).ShouldHaveSingleItem();
        Refused(room: room, guest: guest, data: Attempted(data: part, attempt: "another"));
        Taken(room: room, guest: guest, data: part);
        guest.ReadRunRender().ShouldNotBeNull().Roster.Revision.ShouldBe(expected: roster.Revision);

        FoundationEnvelope sent = room.HostPort.Sent.Last(predicate: row => row.Envelope.Kind is "view-part").Envelope;
        FoundationRunFrame view = sent.Game.ShouldNotBeNull() with { View = 1_000_000 };
        foreach ((string kind, long sequence, FoundationRunFrame? game) in new[]
        {
            ("view-part", 0L, view),
            ("view-revoke", 0L, new FoundationRunFrame { Scope = "camp", View = 1_000_001 }),
            ("action-result", 1L, new FoundationRunFrame
            {
                Action = "move", Status = "Applied", Epoch = 1, Survivor = "survivor-02",
            }),
            ("end", 0L, null),
        })
        {
            byte[] data = FoundationProtocol.Encode(envelope: new FoundationEnvelope(kind: kind,
                    sessionId: sent.SessionId, bindingId: sent.BindingId, playerId: sent.PlayerId,
                    actorId: sent.ActorId, attemptId: sent.AttemptId, revision: sent.Revision, sequence: sequence,
                    game: game));
            Refused(room: room, guest: guest, data: Attempted(data: data, attempt: ""));
            guest.Ready.ShouldBeTrue(customMessage: kind);
            Taken(room: room, guest: guest, data: data);
        }

        CheckBaseline(data: room.History.First(predicate: row => row.Peer == 2
                && FoundationProtocol.Decode(bytes: row.Payload).Kind is "baseline").Payload);
    }

    /// <summary>The number of this format is taken and the one before is refused.</summary>
    [Fact]
    public void Version_PreviousNumber_IsRefused()
    {
        FoundationProtocol.Version.ShouldBe(expected: 11);
        JsonNode hello = JsonNode.Parse(utf8Json: FoundationProtocol.Encode(envelope: new FoundationEnvelope(
                kind: "hello", playerId: "peer", label: "Guest"))).ShouldNotBeNull();
        FoundationProtocol.Decode(bytes: JsonSerializer.SerializeToUtf8Bytes(value: hello)).Kind.ShouldBe(
                expected: "hello");
        hello["ProtocolVersion"] = 10;
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(
                bytes: JsonSerializer.SerializeToUtf8Bytes(value: hello)));
    }

    /// <summary>
    /// One value of a good chunk is changed. The value at the limit is taken, and the next one outside is refused with
    /// the code of the collection. A path names the column and the places in it, <c>#128</c> is a text of 128
    /// characters, and an empty value removes the column.
    /// </summary>
    [Theory]
    [InlineData("Hostiles", "Extra", "", "1")]
    [InlineData("Hostiles", "Flinches", "[]", "")]
    [InlineData("Bodies", "Died", "[5,6,7]", "")]
    [InlineData("Hostiles", "Bits", "[1,2,3]", "[1,2]")]
    [InlineData("Hostiles", "X", "[1,2,3]", "[1,2,3,4]")]
    [InlineData("Bodies", "Targets", "[\"c1\",\"c2\",\"c3\"]", "[\"c1\",\"c2\"]")]
    [InlineData("Hostiles", "Ids", "[\"z1\",\"z2\",\"z3\"]", "\"z1\"")]
    [InlineData("Hostiles", "Id", "#128", "#129")]
    [InlineData("Hostiles", "Id", "#1", "#0")]
    [InlineData("Hostiles", "Ids/1", "#128", "#129")]
    [InlineData("Hostiles", "Ids/1", "#1", "#0")]
    [InlineData("Hostiles", "Ids/1", "\"z9\"", "\"z1\"")]
    [InlineData("Bodies", "Targets/1", "#128", "#129")]
    [InlineData("Bodies", "Targets/1", "\"c9\"", "\"c1\"")]
    [InlineData("Bodies", "Targets/1", "\"5\"", "5")]
    [InlineData("Hostiles", "X/0", "1000000", "1000001")]
    [InlineData("Bodies", "X/0", "-1000000", "-1000001")]
    [InlineData("Hostiles", "X/0", "5", "5.5")]
    [InlineData("Hostiles", "X/0", "6", "\"6\"")]
    [InlineData("Hostiles", "Heights/0/1", "1000000", "1000001")]
    [InlineData("Bodies", "Heights/0/1", "-3", "-3.5")]
    [InlineData("Hostiles", "Bits/0", "0", "-1")]
    [InlineData("Hostiles", "Bits/0", "247", "375")]
    [InlineData("Hostiles", "Bits/0", "759", "1024")]
    [InlineData("Hostiles", "Bits/1", "8", "136")]
    [InlineData("Hostiles", "Bits/1", "8", "264")]
    [InlineData("Hostiles", "Bits/2", "64", "192")]
    [InlineData("Bodies", "Bits/0", "119", "128")]
    [InlineData("Bodies", "Bits/0", "55", "56")]
    [InlineData("Hostiles", "Looks/0", "\"A!C!D!F!G!I!J!K!M!N!W!\"", "\"A!C!D!F!G!I!J!K!M!N!W!!\"")]
    [InlineData("Hostiles", "Looks/0", "\"Ve\"", "\"Vo\"")]
    [InlineData("Bodies", "Looks/0", "\"f!k\"", "\"Vf\"")]
    [InlineData("Hostiles", "Looks/0", "\"AC\"", "\"AB\"")]
    [InlineData("Bodies", "Looks/0", "\"A!\"", "\"!A\"")]
    [InlineData("Bodies", "Looks/0", "\"A!C\"", "\"A!!C\"")]
    [InlineData("Bodies", "Looks/0", "\"\"", "null")]
    [InlineData("Hostiles", "Heights", "[[0,1],[2,1]]", "[[2,1],[0,1]]")]
    [InlineData("Hostiles", "Heights", "[[0,1],[1,1]]", "[[0,1],[0,1]]")]
    [InlineData("Hostiles", "Flinches", "[[2,1]]", "[[3,1]]")]
    [InlineData("Bodies", "Heights", "[[0,1]]", "[[-1,1]]")]
    [InlineData("Bodies", "Heights", "[]", "null")]
    [InlineData("Hostiles", "Flinches/0", "[1,0]", "[1,0,0]")]
    [InlineData("Hostiles", "Flinches/0/1", "0", "-1")]
    [InlineData("Hostiles", "Flinches/0/1", "0.5", "1e999")]
    [InlineData("Hostiles", "Strikes/0", "[0,10,10,null,null,1]", "[0,10,9.5,null,null,1]")]
    [InlineData("Hostiles", "Strikes/0", "[0,0,1,null,null,1]", "[0,-1,1,null,null,1]")]
    [InlineData("Hostiles", "Strikes/0", "[0,1,2,1000000000,-1000000000,1]", "[0,1,2,1000000001,0,1]")]
    [InlineData("Hostiles", "Strikes/0", "[0,1,2,5,6,1]", "[0,1,2,5,null,1]")]
    [InlineData("Hostiles", "Strikes/0", "[0,1,2,null,null,1]", "[0,1,2,null,5,1]")]
    [InlineData("Hostiles", "Strikes/0", "[0,1,2,null,null,3]", "[0,1,2,null,null]")]
    [InlineData("Hostiles", "Strikes/0/5", "2147483647", "2147483648")]
    [InlineData("Hostiles", "Strikes/0/5", "-2147483648", "-2147483649")]
    [InlineData("Hostiles", "Strikes/0/5", "4", "4.5")]
    [InlineData("Hostiles", "Strikes/0/5", "4", "null")]
    [InlineData("Bodies", "Died/0", "0", "-1")]
    public void HostileRows_ChangedChunk_IsRefused(string collection, string path, string accepted, string refused)
    {
        JsonElement good = Changed(collection: collection, path: path, value: accepted);
        FoundationProtocol.ValidatePublicRow(collection: collection, row: good);
        HostileRows.Read(collection: collection, row: good, ground: 0).Length.ShouldBe(expected: 3);
        JsonElement bad = Changed(collection: collection, path: path, value: refused);
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidatePublicRow(collection: collection,
                row: bad)).Message.ShouldBe(expected: collection is "Bodies" ? "WIRE_BODIES" : "WIRE_HOSTILES");
    }

    /// <summary>
    /// A chunk with a column twice, with no entry and with 129 entries is refused; 1 and 128 entries are taken.
    /// </summary>
    [Fact]
    public void HostileRows_ChunkSize_IsBounded()
    {
        foreach ((int count, bool taken) in new[] { (0, false), (1, true), (128, true), (129, false) })
        {
            JsonElement row = JsonSerializer.SerializeToElement(value: new
            {
                Id = "h.0",
                Ids = Enumerable.Range(start: 0, count: count).Select(selector: index => $"z{index}"),
                X = new int[count],
                Bits = new int[count],
                Looks = Enumerable.Repeat(element: "", count: count),
                Strikes = Array.Empty<int>(),
                Flinches = Array.Empty<int>(),
                Heights = Array.Empty<int>(),
            });
            if (taken)
            {
                HostileRows.Validate(collection: "Hostiles", row: row);
            }
            else
            {
                Should.Throw<InvalidDataException>(actual: () => HostileRows.Validate(collection: "Hostiles",
                        row: row));
            }
        }

        string text = Changed(collection: "Hostiles", path: "Bits/0", value: "1").GetRawText();
        using var twice = JsonDocument.Parse(json: text[..^1] + ",\"Bits\":[1,2,3]}");
        Should.Throw<InvalidDataException>(actual: () => HostileRows.Validate(collection: "Hostiles",
                row: twice.RootElement));
    }

    /// <summary>
    /// A world whose second chunk repeats a zombie of the first one is refused as a whole: the guest counts it, keeps
    /// the world that it has, and installs the next good revision.
    /// </summary>
    [Fact]
    public void HostileRows_RefusedWorld_KeepsTheLastOne()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        Crowd(session: host, zombies: 129, corpses: 2, survivors: 8);
        Deliver(room: room, guest: guest);
        SameWorld(guest: guest, host: host);
        host.Step(elapsedMilliseconds: 16);
        (FoundationSnapshot roster, JsonElement world) = host.ReadRunPublic().ShouldNotBeNull();
        foreach ((string collection, int chunk, string column, string repeated) in new[]
        {
            ("Hostiles", 1, "Ids", "zombie-000001"), ("Bodies", 0, "Ids", "zombie-000002"),
            ("Bodies", 0, "Ids", "survivor-01"),
        })
        {
            JsonNode changed = JsonNode.Parse(json: world.GetRawText()).ShouldNotBeNull();
            changed[collection].ShouldNotBeNull()[chunk].ShouldNotBeNull()[column].ShouldNotBeNull()[0] = repeated;
            JsonElement wrong = JsonSerializer.SerializeToElement(value: changed);
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidateWorld(body: wrong)).Message
                    .ShouldBe(expected: "WIRE_PUBLIC_ID");
            if (collection is "Hostiles")
            {
                ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: wrong);
                foreach (byte[] part in parts[..^1])
                {
                    Taken(room: room, guest: guest, data: part);
                }

                Refused(room: room, guest: guest, data: parts[^1]);
            }
        }

        host.Step(elapsedMilliseconds: 16);
        Deliver(room: room, guest: guest);
        SameWorld(guest: guest, host: host);
    }

    /// <summary>Each number of living zombies gives full chunks and one rest, and every zombie arrives once.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(127, 1)]
    [InlineData(128, 1)]
    [InlineData(129, 2)]
    [InlineData(256, 2)]
    [InlineData(257, 3)]
    public void HostileRows_Counts_CrossTheChunkLimit(int zombies, int chunks)
    {
        FoundationSession session = Crowd(zombies: zombies, corpses: 0, survivors: 8);
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        Rows(world: world, name: "Hostiles").Length.ShouldBe(expected: chunks);
        FoundationEquipmentProjection.Read(revision: 1, world: world).Actors.Where(predicate: row =>
                row.Archetype is not null).Select(selector: row => row.Id).ShouldBe(expected: Enumerable.Range(
                        start: 1, count: zombies).Select(selector: ZombieId));
    }

    /// <summary>
    /// 300 and 600 living zombies with four items each arrive complete, together with 300 corpses and 100 survivors.
    /// Each part keeps the size limit, and the smaller world needs at most 8 parts.
    /// </summary>
    [Fact]
    public void HostileRows_LargeWorld_FitsTheLimits()
    {
        foreach (int zombies in new[] { 300, 600 })
        {
            (FoundationSnapshot roster, JsonElement world) = Crowd(zombies: zombies, corpses: 300, survivors: 100)
                    .ReadRunPublic().ShouldNotBeNull();
            ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world);
            parts.Max(selector: part => part.Length).ShouldBeLessThanOrEqualTo(expected:
                    FoundationProtocol.MaximumBytes);
            parts.Length.ShouldBeLessThanOrEqualTo(expected: zombies == 300 ? 8 : FoundationPublicWorld.MaximumParts);
            Assembled(parts: parts).GetRawText().ShouldBe(expected: world.GetRawText());
            Report(line: FormattableString.Invariant(formattable:
                    $"PUBLIC_WORLD size zombies={zombies} corpses=300 survivors=100 parts={parts.Length} ")
                    + FormattableString.Invariant(formattable: $"bytes={parts.Sum(selector: part => part.Length)} ")
                    + FormattableString.Invariant(formattable:
                            $"compressed={parts.Sum(selector: FoundationWireFrameTests.CheckPayload)}"));
        }
    }

    /// <summary>With four players in the roster the largest part passes the native frame and comes back.</summary>
    [Fact]
    public void HostileRows_FourPlayers_CompressAndReturn()
    {
        var room = new SurvivorsPublicationTests.Room();
        foreach (int sender in Enumerable.Range(start: 2, count: 3))
        {
            _ = room.Join(sender: sender);
        }

        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        Crowd(session: host, zombies: 300, corpses: 300, survivors: 100);
        (FoundationSnapshot roster, JsonElement world) = host.ReadRunPublic().ShouldNotBeNull();
        roster.Participants.Length.ShouldBe(expected: 4);
        byte[] largest = FoundationPublicWorld.Encode(roster: roster, world: world).MaxBy(keySelector: part =>
                part.Length).ShouldNotBeNull();
        largest.Length.ShouldBeGreaterThan(expected: FoundationProtocol.MaximumBytes / 2);
        FoundationWireFrameTests.CheckPayload(payload: largest).ShouldBeLessThan(expected: largest.Length / 2);
    }

    /// <summary>
    /// One build of a small world stays below 80 ms, ten times the target of the large one, so other programs do not
    /// fail the check. With <c>KZ_PUBLIC_WORLD_COST</c> set to a file the test also times 60 builds of the largest
    /// world after 8 warm-ups, each on a new revision, and writes the median and the worst time of the build, of the
    /// encoding and of all the work of a guest, and the median of each part of the build.
    /// </summary>
    [Fact]
    public void HostileRows_BuildCost_IsMeasured()
    {
        Timed(session: Crowd(zombies: 36, corpses: 40, survivors: 30), warm: 8, count: 1)["build"].Median
                .ShouldBeLessThan(expected: 80d);
        if (CostFile is null)
        {
            return;
        }

        FoundationSession session = Crowd(zombies: 300, corpses: 500, survivors: 100);
        Dictionary<string, (double Median, double Worst)> costs = Timed(session: session, warm: 8, count: 60);
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world);
        foreach ((string name, (double median, double worst)) in costs)
        {
            Report(line: FormattableString.Invariant(formattable:
                    $"PUBLIC_WORLD {name} median_ms={median:F2} worst_ms={worst:F2} parts={parts.Length} ")
                    + FormattableString.Invariant(formattable: $"bytes={parts.Sum(selector: part => part.Length)}"));
        }

        Split(root: CampCoherenceTests.Root(session: session), build: costs["build"].Median);
    }

    /// <summary>
    /// Opens an authored camp with the given numbers of living zombies, zombie corpses and survivors. The zombies stand
    /// 60 to 260 units and the corpses lie 20 to 140 units from the main building, by turns on both sides, with every
    /// archetype in turn. Each wears four items and carries 3 money. The survivors stand within 9 units.
    /// </summary>
    internal static FoundationSession Crowd(int zombies, int corpses, int survivors)
    {
        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: 1000);
        Crowd(session: session, zombies: zombies, corpses: corpses, survivors: survivors);
        return session;
    }

    /// <summary>
    /// Adds the same crowd to an open session and explores the whole map, so every row of it is public. A camp keeps at
    /// least the survivors that it has.
    /// </summary>
    internal static void Crowd(FoundationSession session, int zombies, int corpses, int survivors)
    {
        RunPublication root = CampCoherenceTests.Root(session: session);
        CampPeopleState people = root.Camp.People;
        people = new CampPeopleState(nextRecruitOrdinal: Math.Max(val1: people.NextRecruitOrdinal,
                val2: survivors + 1), activities: people.Activities, intents: people.Intents,
                reservations: people.Reservations, jobChanges: people.JobChanges);
        RunPopulation current = root.Population;
        var known = current.Survivors.Select(selector: row => row.Id).ToHashSet(comparer: StringComparer.Ordinal);
        var population = new RunPopulation(survivors: [.. current.Survivors.Concat(second: Enumerable.Range(start: 1,
                count: survivors).Select(selector: number => new RunSurvivor(id: RunPopulation.SurvivorId(
                        ordinal: number), positionSubunits: (number % 19 - 9) * RunWorld.SubunitsPerUnit, facing: 1,
                        health: root.Definitions.MaximumHealth, stamina: root.Definitions.MaximumStamina,
                        role: (number % 10) switch
                        {
                            < 4 => "melee-warrior",
                            < 7 => "warrior-archer",
                            7 => "gatherer",
                            8 => "hunter",
                            _ => "unassigned",
                        })).Where(predicate: row => !known.Contains(item: row.Id)))
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)], leases: current.Leases,
                issuedBindings: current.IssuedBindings, lastControlGeneration: current.LastControlGeneration);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: population,
                camp: root.Camp.WithPeople(people: people)).ShouldBeTrue();
        Explore(session: session);
        Enter(session: session, arrivals:
        [
            .. Enumerable.Range(start: 0, count: zombies).Select(selector: index => (Zombie(
                    definitions: root.Definitions, id: ZombieId(number: index + 1), role: HostileRows.Archetypes[
                            index: index % HostileRows.Archetypes.Length],
                    x: Spread(index: index, count: zombies, near: 60, far: 260)), _outfit)),
            .. Enumerable.Range(start: 0, count: corpses).Select(selector: index => (Zombie(
                    definitions: root.Definitions, id: $"corpse-{index + 1:D6}", role: HostileRows.Archetypes[
                            index: index % HostileRows.Archetypes.Length],
                    x: Spread(index: index, count: corpses, near: 20, far: 140)) with
            { Health = 0 }, _outfit)),
        ], money: 3);
    }

    internal static RunSurvivor Zombie(RunDefinitions definitions, string id, string role, long x)
    {
        return new RunSurvivor(id: id, positionSubunits: x, facing: x < 0 ? 1 : -1,
                health: definitions.Campaign.Zombies.Archetypes[role].Health, stamina: definitions.MaximumStamina,
                role: role) with
        { Hostile = true };
    }

    /// <summary>
    /// Publishes the given rows with their worn items; a row of a known ID replaces the old one. A row without health
    /// dies now and leaves a corpse with its items. Money goes into the trousers of each new row.
    /// </summary>
    internal static void Enter(FoundationSession session, IReadOnlyCollection<(RunSurvivor row,
            (string item, string slot, bool broken)[] outfit)> arrivals, int money = 0)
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
        ItemDefinition coins = root.Definitions.Items["IT-01"];
        items = [.. items, .. items.Where(predicate: item => money > 0 && item.DefinitionId is "IT-12").ToArray()
                .Select(selector: item => new InventoryItem(id: next++, definitionId: coins.Id, quantity: money,
                        condition: null, location: RunItemTransfer.Container(definition: coins, containerId: item.Id,
                                x: 0, y: 0), storageGrid: null))];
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

    /// <summary>Explores the whole map, so every zombie has a row.</summary>
    internal static void Explore(FoundationSession session)
    {
        RunPublication root = CampCoherenceTests.Root(session: session);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, campaign: root.Campaign.WithExplored(
                explored: [new ExploredSpan { From = -320_000, To = 320_000 }])).ShouldBeTrue();
    }

    private static readonly (string item, string slot, bool broken)[] _outfit =
    [
        ("IT-11", "torso-clothing", false), ("IT-12", "legs", false), ("IT-17", "boots", false),
        ("IT-04", "right-hand", false),
    ];

    private static string? CostFile => Environment.GetEnvironmentVariable(variable: "KZ_PUBLIC_WORLD_COST");

    private static void Report(string line)
    {
        TestContext.Current.TestOutputHelper?.WriteLine(message: line);
        if (CostFile is { } path)
        {
            File.AppendAllText(path: path, contents: line + "\n");
        }
    }

    private static string ZombieId(int number)
    {
        return FormattableString.Invariant(formattable: $"zombie-{number:D6}");
    }

    /// <summary>Spreads rows evenly between two distances from the main building, by turns on both sides.</summary>
    private static long Spread(int index, int count, int near, int far)
    {
        long distance = (near * RunWorld.SubunitsPerUnit) + ((far - near) * RunWorld.SubunitsPerUnit * index / count);
        return index % 2 == 0 ? distance : -distance;
    }

    /// <summary>
    /// Times the build of the public world, its encoding, and the decoding and the checks of a guest. A step of 16 ms
    /// before each build makes a new revision and is not timed.
    /// </summary>
    private static Dictionary<string, (double Median, double Worst)> Timed(FoundationSession session, int warm,
            int count)
    {
        var costs = new Dictionary<string, List<double>>(comparer: StringComparer.Ordinal)
        {
            ["build"] = [],
            ["encode"] = [],
            ["check"] = [],
        };
        for (int step = 0; step < warm + count; step++)
        {
            session.Step(elapsedMilliseconds: 16);
            long started = Stopwatch.GetTimestamp();
            (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
            long built = Stopwatch.GetTimestamp();
            ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world);
            long encoded = Stopwatch.GetTimestamp();
            _ = Assembled(parts: parts);
            long done = Stopwatch.GetTimestamp();
            if (step >= warm)
            {
                costs["build"].Add(item: Milliseconds(from: started, to: built));
                costs["encode"].Add(item: Milliseconds(from: built, to: encoded));
                costs["check"].Add(item: Milliseconds(from: encoded, to: done));
            }
        }

        return costs.ToDictionary(keySelector: row => row.Key, elementSelector: row => (Median(costs: row.Value),
                row.Value.Max()), comparer: StringComparer.Ordinal);
    }

    private static double Milliseconds(long from, long to)
    {
        return Stopwatch.GetElapsedTime(startingTimestamp: from, endingTimestamp: to).TotalMilliseconds;
    }

    private static double Median(IEnumerable<double> costs)
    {
        double[] sorted = [.. costs.Order()];
        return sorted[sorted.Length / 2];
    }

    /// <summary>Writes the median cost of each part of the build, by calls of the same methods on one root.</summary>
    private static void Split(RunPublication root, double build)
    {
        ILookup<string, InventoryItem> worn = HostileProjections.Worn(root: root);
        ILookup<string, InventoryItem> buried = HostileProjections.Buried(root: root);
        ImmutableArray<(LootDeath death, RunSurvivor zombie)> fallen = HostileProjections.Fallen(root: root);
        double rest = build;
        foreach ((string name, Action call) in new (string, Action)[]
        {
            ("worn", () => HostileProjections.Worn(root: root)),
            ("buried", () => HostileProjections.Buried(root: root)),
            ("fallen", () => HostileProjections.Fallen(root: root)),
            ("hostiles", () => HostileProjections.Alive(root: root, worn: worn)),
            ("bodies", () => HostileProjections.Dead(root: root, fallen: fallen, worn: buried)),
            ("sites", () => CampProjections.CampSites(root: root)),
            ("explored", () => CampaignProjections.Explored(root: root)),
            ("portals", () => CampProjections.CampPortals(root: root)),
            ("plants", () => CampProjections.CampPlants(root: root)),
            ("wildlife", () => CampProjections.CampWildlife(root: root)),
            ("people", () => CampProjections.CampPeople(root: root)),
            ("guards", () => CampProjections.CampGuards(root: root)),
            ("camp-events", () => CampProjections.CampEvents(root: root)),
        })
        {
            double cost = Median(costs: Enumerable.Range(start: 0, count: 41).Select(selector: _ =>
            {
                long started = Stopwatch.GetTimestamp();
                call();
                return Milliseconds(from: started, to: Stopwatch.GetTimestamp());
            }).ToArray().Skip(count: 10));
            rest -= cost;
            Report(line: FormattableString.Invariant(formattable: $"PUBLIC_WORLD part={name} median_ms={cost:F2}"));
        }

        Report(line: FormattableString.Invariant(formattable: $"PUBLIC_WORLD part=rest median_ms={rest:F2}"));
    }

    /// <summary>Does the work of a guest: decodes every part and gets the checked world.</summary>
    private static JsonElement Assembled(ImmutableArray<byte[]> parts)
    {
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? complete = null;
        foreach (byte[] part in parts)
        {
            complete = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        return complete.ShouldNotBeNull().world;
    }

    /// <summary>Makes a good chunk of three zombies with one changed value.</summary>
    private static JsonElement Changed(string collection, string path, string value)
    {
        JsonObject row = JsonNode.Parse(json: collection is "Bodies"
                ? "{\"Id\":\"b.0\",\"Ids\":[\"z1\",\"z2\",\"z3\"],\"Targets\":[\"c1\",\"c2\",\"c3\"],\"X\":[1,2,3],"
                        + "\"Bits\":[1,8,64],\"Looks\":[\"DFJP\",\"\",\"B!\"],\"Heights\":[[0,12]],\"Died\":[5,6,7]}"
                : "{\"Id\":\"h.0\",\"Ids\":[\"z1\",\"z2\",\"z3\"],\"X\":[1,2,3],\"Bits\":[1,8,64],"
                        + "\"Looks\":[\"DFJP\",\"\",\"B!\"],\"Strikes\":[[0,10,20,null,null,0],[2,10,20.5,1.5,2,7]],"
                        + "\"Flinches\":[[1,5]],\"Heights\":[[0,12]]}").ShouldNotBeNull().AsObject();
        string[] steps = path.Split(separator: '/');
        if (value.Length == 0)
        {
            _ = row.Remove(propertyName: steps[0]);
            return JsonSerializer.SerializeToElement(value: row);
        }

        JsonNode? changed = value[0] == '#' ? JsonValue.Create(value: new string(c: 'x', count: int.Parse(
                s: value.AsSpan(start: 1), provider: CultureInfo.InvariantCulture))) : JsonNode.Parse(json: value);
        if (steps.Length == 1)
        {
            row[steps[0]] = changed;
            return JsonSerializer.SerializeToElement(value: row);
        }

        JsonNode place = row[steps[0]].ShouldNotBeNull();
        foreach (string step in steps[1..^1])
        {
            place = place[int.Parse(s: step, provider: CultureInfo.InvariantCulture)].ShouldNotBeNull();
        }

        place[int.Parse(s: steps[^1], provider: CultureInfo.InvariantCulture)] = changed;
        return JsonSerializer.SerializeToElement(value: row);
    }

    /// <summary>A guest that waits for its baseline refuses one without an attempt and takes its own.</summary>
    private static void CheckBaseline(byte[] data)
    {
        var port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest2", label: "Guest", connection: port,
                nowMilliseconds: () => 0);
        guest.Join(address: "test-local", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        port.Raw(sender: 1, payload: Attempted(data: data, attempt: ""));
        guest.Update(elapsedMilliseconds: 0);
        (guest.RejectedPackets, guest.Snapshot).ShouldBe(expected: (1, null));
        port.Raw(sender: 1, payload: Attempted(data: data, attempt: port.Sent.First(predicate: row =>
                row.Envelope.Kind is "hello").Envelope.AttemptId));
        guest.Update(elapsedMilliseconds: 0);
        guest.RejectedPackets.ShouldBe(expected: 1);
        guest.Snapshot.ShouldNotBeNull();
    }

    private static byte[] Attempted(byte[] data, string attempt)
    {
        JsonNode root = JsonNode.Parse(utf8Json: data).ShouldNotBeNull();
        root["AttemptId"] = attempt;
        return JsonSerializer.SerializeToUtf8Bytes(value: root);
    }

    /// <summary>Gives the guest one payload and expects that it counts a refusal and keeps its world.</summary>
    private static void Refused(SurvivorsPublicationTests.Room room, FoundationCoordinator guest, byte[] data)
    {
        long rejected = guest.RejectedPackets;
        FoundationSnapshot before = guest.ReadRunRender().ShouldNotBeNull().Roster;
        room.ReceivePart(sender: 2, guest: guest, data: data);
        guest.RejectedPackets.ShouldBe(expected: rejected + 1);
        guest.ReadRunRender().ShouldNotBeNull().Roster.ShouldBeSameAs(expected: before);
    }

    private static void Taken(SurvivorsPublicationTests.Room room, FoundationCoordinator guest, byte[] data)
    {
        long rejected = guest.RejectedPackets;
        room.ReceivePart(sender: 2, guest: guest, data: data);
        guest.RejectedPackets.ShouldBe(expected: rejected);
    }

    /// <summary>Gets the revisions of the public worlds that the host sent to a guest.</summary>
    private static long[] Published(SurvivorsPublicationTests.Room room, int peer)
    {
        return [.. room.HostPort.Sent.Where(predicate: row => row.Peer == peer
                && row.Envelope.Kind is "state" or "world-part").Select(selector: row => row.Envelope.Revision)];
    }

    private static bool SameDocument(JsonElement first, JsonElement second)
    {
        return JsonMarshal.GetRawUtf8Value(element: first).Overlaps(other: JsonMarshal.GetRawUtf8Value(
                element: second));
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
        return new FoundationSession(sessionId: "crowd", playerId: "host", actorId: "actor", secret: "crowd",
                world: RunWorld.Foundation, authoredCamp: true);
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
