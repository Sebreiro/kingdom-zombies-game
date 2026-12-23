using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which campaign facts the host sends, that a guest gets each of them typed, that a wrong one is refused and
/// that no message tells what the camp has not seen.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignWireTests
{
    /// <summary>
    /// A run starts without a portal row. A portal at 100,000 has none while the nearest survivor stands at 75,999 and
    /// one for every peer from the publication on that brings it to 76,000, also after the way back.
    /// </summary>
    [Fact]
    public void Portal_ExploredByAWalk_AppearsForHostAndGuest()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationCoordinator guest = room.Join(sender: 2);
        foreach (decimal x in new[] { 0m, 75_999 })
        {
            Stand(session: host, x: x);
            Publish(room: room, guest: guest);
            SameWorld(guest: guest, host: host);
            Rows(guest: guest, name: "Portals").ShouldBeEmpty();
            Read(guest: guest).Portals.ShouldBeEmpty();
        }

        foreach (decimal x in new[] { 76_000m, 0 })
        {
            Stand(session: host, x: x);
            Publish(room: room, guest: guest);
            SameWorld(guest: guest, host: host);
            Rows(guest: guest, name: "Portals").ShouldBe(expected: ["{\"Id\":\"right.portal.1\",\"X\":100000,"
                    + "\"Health\":2500,\"Maximum\":2500,\"DestroyedAt\":null}"]);
            Read(guest: guest).Portals.ShouldBe(expected:
                    [new PortalRow { Id = "right.portal.1", X = 100_000, Health = 2500, Maximum = 2500 }]);
        }

        Read(guest: guest).Explored.ShouldNotBeNull()[^1].to.ShouldBe(expected: 100_000);
    }

    /// <summary>
    /// A known portal that falls keeps its row with health 0 and its time of destruction. Host and guest have the same
    /// row, also after 10 more seconds of updates.
    /// </summary>
    [Fact]
    public void Portal_KnownAndDestroyed_KeepsItsRow()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationCoordinator guest = room.Join(sender: 2);
        room.Exchange(sender: 2, guest: guest, elapsed: 500);
        Stand(session: host, x: 76_000);
        long at = Root(session: host).ElapsedMilliseconds;
        CampOrderTests.Seed(session: host, edit: root => Destroy(root: root, id: "right.portal.1", at: at));
        string row = FormattableString.Invariant(formattable: $"{{\"Id\":\"right.portal.1\",\"X\":100000,\"Health\":0,")
                + FormattableString.Invariant(formattable: $"\"Maximum\":2500,\"DestroyedAt\":{at}}}");
        for (int pass = 0; pass < 2; pass++)
        {
            Publish(room: room, guest: guest);
            SameWorld(guest: guest, host: host);
            Rows(guest: guest, name: "Portals").ShouldBe(expected: [row]);
            Read(guest: guest).Portals.ShouldHaveSingleItem().DestroyedAt.ShouldBe(expected: at);
            for (int pulse = 0; pulse < 20; pulse++)
            {
                guest.Update(elapsedMilliseconds: 500);
                room.Exchange(sender: 2, guest: guest, elapsed: 500);
            }
        }

        Root(session: host).ElapsedMilliseconds.ShouldBe(expected: at + 20_000);
    }

    /// <summary>
    /// With explored ground up to 24,000, a zombie and a corpse at 24,000 have a row and those at 24,001 have none. A
    /// tower and a camp survivor that aim at something hidden, or at a zombie that has left the run, name nobody.
    /// </summary>
    [Fact]
    public void Hostiles_AtTheEdge_FollowTheGround()
    {
        FoundationSession session = CampaignRootTests.Authored();
        long origin = Root(session: session).World.Origin.X;
        HostileRowsTests.Enter(session: session, arrivals: [.. Enumerable.Range(start: 1, count: 4).Select(
                selector: number => (HostileRowsTests.Zombie(definitions: session.Definitions,
                        id: FormattableString.Invariant(formattable: $"zombie-{number:D6}"), role: "shambler",
                        x: (number % 2 == 1 ? 24_000 : 24_001) - origin) with
                { Health = number < 3 ? 60 : 0 }, Array.Empty<(string, string, bool)>()))]);
        RunPublication root = Root(session: session);
        root.Campaign.Explored.ShouldBe(expected: [new ExploredSpan { From = -24_000, To = 24_000 }]);
        JsonElement world = World(root: root);
        Ids(world: world, collection: "Hostiles", column: "Ids").ShouldBe(expected: ["zombie-000001"]);
        Ids(world: world, collection: "Bodies", column: "Ids").ShouldBe(expected: ["zombie-000003"]);
        Ids(world: world, collection: "Corpses", column: null).ShouldBeEmpty();
        string near = root.Loot.Deaths["zombie-000003"].CorpseId;
        string far = root.Loot.Deaths["zombie-000004"].CorpseId;
        Ids(world: world, collection: "Bodies", column: "Targets").ShouldBe(expected: [near]);
        Ids(world: world, collection: "Loot", column: null).ShouldNotContain(elementPredicate: id =>
                StringComparer.Ordinal.Equals(x: id, y: far));

        RunCampaign campaign = root.Campaign.WithIssued(nextTrigger: 1, lastZombie: 9, lastOrder: 0);
        foreach ((string target, bool named) in new[]
        {
            ("zombie-000001", true), ("zombie-000002", false), ("zombie-000003", true), ("zombie-000004", false),
            ("zombie-000009", false), (near, true), (far, false), ("main", true), ("survivor-02", true),
        })
        {
            JsonElement aimed = World(root: With(root: root, campaign: campaign, camp: root.Camp
                    .WithGuards(guards: new CampGuardsState(slots: [new GuardSlot(id: "left.tower.1.guard-0",
                            structureId: "left.tower.1", readyAt: 0, targetId: target)], attackers: []))
                    .WithPeople(people: root.Camp.People.WithActivity(activity: new CampActivity(
                            survivorId: "survivor-05", kind: CampActivityKind.Defending, targetId: target, stage: 0,
                            reason: null, cargo: [], decidedAt: null)))));
            aimed.GetProperty(propertyName: "Guards")[index: 0].GetProperty(propertyName: "TargetId").GetString()
                    .ShouldBe(expected: named ? target : null, customMessage: target);
            aimed.GetProperty(propertyName: "People").EnumerateArray().Single(predicate: row =>
                    Text(row: row, name: "Id") is "survivor-05").GetProperty(propertyName: "TargetId").GetString()
                    .ShouldBe(expected: named ? target : null, customMessage: target);
        }
    }

    /// <summary>The clock names the stage of its day as its last member.</summary>
    [Fact]
    public void Clock_Stage_FollowsTheDay()
    {
        RunPublication root = Root(session: CampaignRootTests.Authored());
        foreach ((int day, int stage) in new[] { (1, 0), (3, 0), (4, 1), (13, 4), (40, 4) })
        {
            JsonProperty last = CampProjections.CampClock(root: With(root: root, camp: OnDay(root: root, day: day)))
                    .EnumerateObject().Last();
            (last.Name, last.Value.GetInt32()).ShouldBe(expected: ("Stage", stage), customMessage: $"day {day}");
        }
    }

    /// <summary>
    /// A host with a sixth row in its stage table sends stage 5 on day 16, and a guest shows it. A stage that is
    /// negative, not whole, a text or missing is refused, and the guest keeps the world that it has.
    /// </summary>
    [Fact]
    public void Clock_AddedStage_IsAcceptedByAGuest()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampaignDefinitionsTests.WithSixthStage);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationCoordinator guest = room.Join(sender: 2);
        RunPublication root = Root(session: host);
        host.Revisions.TryPublish(participants: root.Snapshot.Participants, camp: OnDay(root: root, day: 16))
                .ShouldBeTrue();
        Publish(room: room, guest: guest);
        SameWorld(guest: guest, host: host);
        Read(guest: guest).Stage.ShouldBe(expected: 5);
        Give(room: room, guest: guest, accepted: true, change: _ => { });
        foreach (JsonNode? stage in new JsonNode?[] { -1, 1.5, "5", null })
        {
            Give(room: room, guest: guest, accepted: false, change: world => Clock(world: world)["Stage"] = stage);
            Read(guest: guest).Stage.ShouldBe(expected: 5);
        }

        Give(room: room, guest: guest, accepted: false, change: world => Clock(world: world)
                .Remove(propertyName: "Stage").ShouldBeTrue());
        Read(guest: guest).Stage.ShouldBe(expected: 5);
        Give(room: room, guest: guest, accepted: true, change: world => Clock(world: world)["Stage"] = 40);
        Read(guest: guest).Stage.ShouldBe(expected: 40);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Gives the same root with another part. No rule and no check runs over it.</summary>
    private static RunPublication With(RunPublication root, RunCamp? camp = null, RunCampaign? campaign = null)
    {
        return new RunPublication(snapshot: root.Snapshot, world: root.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions,
                population: root.Population, inventory: root.Inventory, combat: root.Combat, loot: root.Loot,
                succession: root.Succession, camp: camp ?? root.Camp, campaign: campaign ?? root.Campaign);
    }

    private static RunCamp OnDay(RunPublication root, int day)
    {
        return root.Camp.WithClock(clock: root.Camp.Clock.WithPhase(day: day, night: false,
                phaseStartedAt: root.Camp.Clock.PhaseStartedAt, phaseEndsAt: root.Camp.Clock.PhaseEndsAt));
    }

    /// <summary>Puts the survivor of the host at a world place and settles there without a walk.</summary>
    private static void Stand(FoundationSession session, decimal x)
    {
        long origin = Root(session: session).World.Origin.X;
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root,
                id: SurvivorsMeleeTests.Owner, x: x - origin));
        session.Step(elapsedMilliseconds: 0);
    }

    private static void Destroy(JsonObject root, string id, long at)
    {
        JsonObject portal = CampaignRootTests.Rows(root: root, name: "Portals").Single(predicate: row =>
                Same(row: row, id: id)).ShouldNotBeNull().AsObject();
        portal["Health"] = 0;
        portal["DestroyedAt"] = at;
        CampSeamTests.Rows(root: root, section: "Territory", name: "Portals").Single(predicate: row =>
                Same(row: row, id: id)).ShouldNotBeNull()["Active"] = false;
    }

    private static bool Same(JsonNode? row, string id)
    {
        return StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(), y: id);
    }

    /// <summary>Lets the host publish without a step of the clock until the guest has the newest world.</summary>
    private static void Publish(SurvivorsPublicationTests.Room room, FoundationCoordinator guest)
    {
        for (int pass = 0; pass < 8; pass++)
        {
            room.Host.PendingPublication = true;
            room.Exchange(sender: 2, guest: guest);
        }
    }

    private static void SameWorld(FoundationCoordinator guest, FoundationSession host)
    {
        World(guest: guest).GetRawText().ShouldBe(expected: World(root: Root(session: host)).GetRawText());
    }

    private static JsonElement World(FoundationCoordinator guest)
    {
        return guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull();
    }

    private static JsonElement World(RunPublication root)
    {
        return RunProjections.Public(root: root).ShouldNotBeNull().world;
    }

    private static CampaignWorld Read(FoundationCoordinator guest)
    {
        return CampaignWorld.Read(readback: guest.ReadRunRender(), binding: guest.BindingId);
    }

    private static string[] Rows(FoundationCoordinator guest, string name)
    {
        return [.. World(guest: guest).GetProperty(propertyName: name).EnumerateArray().Select(selector: row =>
                row.GetRawText())];
    }

    /// <summary>Gets the ID of each row, or all entries of a column of chunks.</summary>
    private static string?[] Ids(JsonElement world, string collection, string? column)
    {
        JsonElement.ArrayEnumerator rows = world.GetProperty(propertyName: collection).EnumerateArray();
        return column is null ? [.. rows.Select(selector: row => Text(row: row, name: "Id"))]
                : [.. rows.SelectMany(selector: row => row.GetProperty(propertyName: column).EnumerateArray()
                        .Select(selector: id => id.GetString()))];
    }

    private static string? Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString();
    }

    private static JsonObject Clock(JsonObject world)
    {
        return world["Clock"].ShouldNotBeNull().AsObject();
    }

    /// <summary>
    /// Gives the guest its own world again as the next revision, with a change. A refused one counts as a rejected
    /// packet and leaves the old world.
    /// </summary>
    private static void Give(SurvivorsPublicationTests.Room room, FoundationCoordinator guest, bool accepted,
            Action<JsonObject> change)
    {
        FoundationRunReadback before = guest.ReadRunRender().ShouldNotBeNull();
        long rejected = guest.RejectedPackets;
        JsonObject world = JsonNode.Parse(json: World(guest: guest).GetRawText()).ShouldNotBeNull().AsObject();
        change(obj: world);
        var roster = new FoundationSnapshot(sessionId: before.Roster.SessionId, revision: before.Roster.Revision + 1,
                participants: before.Roster.Participants);
        room.ReceivePart(sender: 2, guest: guest, data: FoundationPublicWorld.EncodeState(roster: roster,
                world: JsonSerializer.SerializeToElement(value: world)).ShouldNotBeNull());
        (guest.RejectedPackets, guest.ReadRunRender().ShouldNotBeNull().Roster.Revision).ShouldBe(expected:
                (rejected + (accepted ? 0 : 1), before.Roster.Revision + (accepted ? 1 : 0)));
    }
}
