using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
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
    /// A host sets the discovery so low that a pile in reach lies on ground that nobody knows. The list of what is near
    /// leaves it out, as the public world does, and nobody can open it.
    /// </summary>
    [Fact]
    public void Nearby_PileOnUnknownGround_IsLeftOut()
    {
        FoundationSession session = CampaignRootTests.Authored();
        RunPublication root = Root(session: session);
        FoundationParticipantState player = root.Snapshot.Participants[0];
        long at = root.World.ActorContact(survivor: SurvivorsMeleeTests.Survivor(session: session)).X;
        WorldAnchor[] piles = [Pile(x: at), Pile(x: at + 1)];
        RunPublication near = With(root: root, loot: new LootState(targets: root.Loot.Targets.AddRange(pairs: piles
                .Select(selector: pile => KeyValuePair.Create(key: pile.Id, value: new LootTarget(anchor: pile,
                        generated: true)))), deaths: root.Loot.Deaths, lastTargetId: root.Loot.LastTargetId),
                world: root.World.WithAnchors(anchors: root.World.Anchors.AddRange(items: piles)),
                campaign: root.Campaign.WithExplored(explored: [new ExploredSpan { From = at - 10, To = at }]));
        RunExternalAccess.Nearby(current: near, participant: player).Where(predicate: target =>
                target.Kind == WorldAccess.Pile).Select(selector: target => target.Id).ShouldBe(
                        expected: [piles[0].Id]);
        piles.Select(selector: pile => RunExternalAccess.Allows(current: near, participant: player,
                target: new ExternalAccessTarget(kind: WorldAccess.Pile, id: pile.Id))).ShouldBe(
                        expected: [true, false]);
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
        WorldAnchor[] piles = [Pile(x: 24_000), Pile(x: 24_001)];
        Ids(world: World(root: With(root: root, loot: new LootState(targets: root.Loot.Targets.AddRange(pairs: piles
                .Select(selector: pile => KeyValuePair.Create(key: pile.Id, value: new LootTarget(anchor: pile,
                        generated: true)))), deaths: root.Loot.Deaths, lastTargetId: root.Loot.LastTargetId),
                world: root.World.WithAnchors(anchors: root.World.Anchors.AddRange(items: piles)))), collection: "Loot",
                column: null).Where(predicate: id => piles.Any(predicate: pile => StringComparer.Ordinal.Equals(
                        x: pile.Id, y: id))).ShouldBe(expected: [piles[0].Id]);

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

    /// <summary>
    /// Both rallies have a row with the values of the offer. An accepted order shows as out with its target, a recalled
    /// one as returning. While the next portal is unexplored, nothing in the row tells of a portal.
    /// </summary>
    [Fact]
    public void Rallies_BothSides_CarryTheOffer()
    {
        FoundationSession session = RallyOrderTests.Ready();
        CheckRallies(session: session);
        RallyRow left = Rallies(session: session)[0];
        (left.Id, left.Side, left.Stationed, left.Ready, left.Needed, left.Melee, left.Archers, left.Unarmed)
                .ShouldBe(expected: ("left.rally", "Left", 8, 8, 8, 4, 4, 0));
        Order(row: left).ShouldBe(expected: ("left.portal.1", "None", null, null, 0, 0));

        RallyOrderTests.Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        CheckRallies(session: session);
        Order(row: Rallies(session: session)[0]).ShouldBe(expected: ("left.portal.1", "Out", "assault.left.1",
                "left.portal.1", 8, 0));

        FoundationSession marching = RallyOrderTests.Marching(fighters: RallyOrderTests.Mixed(first: 2, melee: 4,
                archers: 4, x: -50_000));
        RallyOrderTests.Recall(session: marching, sequence: 2).status.ShouldBe(expected: CampActionStatus.Accepted);
        CheckRallies(session: marching);
        Order(row: Rallies(session: marching)[0]).ShouldBe(expected: ("left.portal.1", "Returning", "assault.left.1",
                "left.portal.1", 0, 8));

        FoundationSession unknown = RallyOrderTests.Ready(known: false);
        CheckRallies(session: unknown);
        Order(row: Rallies(session: unknown)[0]).ShouldBe(expected: (null, "None", null, null, 0, 0));
        World(root: Root(session: unknown)).GetProperty(propertyName: "Rallies").GetRawText().ShouldNotContain(
                expected: "portal");
    }

    /// <summary>
    /// Only the player at the left rally gets its two rows, with the price and the reason, also when the send is
    /// blocked. A player elsewhere gets none.
    /// </summary>
    [Fact]
    public void Offer_OnlyAtTheRally()
    {
        FoundationSession ready = RallyOrderTests.Ready();
        Offers(session: ready).ShouldBe(expected: [("camp-assault", "left.rally", 25, "Accepted"),
            ("camp-recall", "left.rally", 0, "SquadReturning")]);
        FoundationSession blocked = RallyOrderTests.Ready(known: false);
        Offers(session: blocked).ShouldBe(expected: [("camp-assault", "left.rally", 25, "NoTarget"),
            ("camp-recall", "left.rally", 0, "SquadReturning")]);
        Stand(session: ready, x: -40_000);
        Offers(session: ready).ShouldBeEmpty();
    }

    /// <summary>
    /// A squad that is still inside the border needs no way home: the publication of its recall has no order any more.
    /// </summary>
    [Fact]
    public void Recall_InsideTheBorder_EndsTheOrder()
    {
        FoundationSession session = RallyOrderTests.Ready();
        RallyOrderTests.Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        Offers(session: session)[1].ShouldBe(expected: ("camp-recall", "left.rally", 0, "Accepted"));
        long revision = Root(session: session).Snapshot.Revision;
        RallyOrderTests.Recall(session: session, sequence: 2).status.ShouldBe(expected: CampActionStatus.Accepted);
        Root(session: session).Snapshot.Revision.ShouldBe(expected: revision + 1);
        Order(row: Rallies(session: session)[0]).ShouldBe(expected: ("left.portal.1", "None", null, null, 0, 0));
        Offers(session: session)[1].ShouldBe(expected: ("camp-recall", "left.rally", 0, "SquadReturning"));
    }

    /// <summary>
    /// A spit has its row among the spits, and its end has one with the type for 1,000 ms, or for 3,000 ms in terrain.
    /// Every shot, whoever sent it, and every end of a shot has a row up to 1 u before the end of the explored ground.
    /// In this last strip only the end at a target with a row has one. The typed frame has both, each with its type.
    /// </summary>
    [Fact]
    public void Spits_AndImpacts_AreSplitAndFiltered()
    {
        FoundationSession session = CampaignRootTests.Authored();
        string zombie = ZombieArchetypeTests.Zombie(session: session, archetype: "archer",
                x: CampOrderTests.Relative(session: session, x: 200_000));
        RunPublication quiet = Root(session: session);
        quiet.Campaign.Explored.ShouldBe(expected: [new ExploredSpan { From = -24_000, To = 24_000 }]);
        ProjectileArrow[] shots =
        [
            Shot(id: 1, source: zombie, x: 23_000, spit: true),
            Shot(id: 2, source: zombie, x: 23_000.001m, spit: true), Shot(id: 3, source: zombie, x: 23_000),
            Shot(id: 4, source: zombie, x: 30_000),
            Shot(id: 5, source: "survivor-02", x: 30_000, hostile: false), Shot(id: 6, source: "stand-in", x: 30_000),
        ];
        RunPublication flying = With(root: quiet, combat: CombatState.Empty.WithFlight(arrows: [.. shots],
                impacts: []));
        Numbers(root: flying, collection: "Spits").ShouldBe(expected: [1]);
        Numbers(root: flying, collection: "Arrows").ShouldBe(expected: [3]);
        FoundationEquipmentProjection.Read(revision: 1, world: World(root: flying)).Arrows.Select(selector: row =>
                (row.Id, row.Type)).ShouldBe(expected: [(3, "Arrow"), (1, "Spit")]);

        ProjectileMark[] marks =
        [
            Mark(shot: shots[0], kind: ProjectileKind.Terrain, target: "ground"),
            Mark(shot: shots[1], kind: ProjectileKind.Terrain, target: "ground"),
            Mark(shot: shots[2], kind: ProjectileKind.Survivor, target: "survivor-02"),
            Mark(shot: shots[4], kind: ProjectileKind.Survivor, target: zombie),
            Mark(shot: Shot(id: 7, source: "survivor-02", x: 24_000, hostile: false), kind: ProjectileKind.Survivor,
                    target: zombie),
            Mark(shot: Shot(id: 10, source: zombie, x: 24_000), kind: ProjectileKind.Survivor, target: "survivor-02"),
            Mark(shot: Shot(id: 11, source: zombie, x: 24_001), kind: ProjectileKind.Survivor, target: "survivor-02"),
            Mark(shot: Shot(id: 12, source: "survivor-02", x: 23_000, hostile: false),
                    kind: ProjectileKind.Survivor, target: zombie),
            Mark(shot: Shot(id: 8, source: "survivor-02", x: 100_000, hostile: false), kind: ProjectileKind.Portal,
                    target: "right.portal.1"),
        ];
        RunPublication ended = With(root: quiet, combat: CombatState.Empty.WithFlight(arrows: [], impacts: [],
                marks: [.. marks]));
        FoundationEquipmentProjection.Read(revision: 1, world: World(root: ended)).Impacts.Select(selector: row =>
                (row.Id, row.Type, row.Kind, row.Target)).ShouldBe(expected: [(1, "Spit", "Terrain", "ground"),
                    (3, "Arrow", "Survivor", "survivor-02"), (10, "Arrow", "Survivor", "survivor-02"),
                    (12, "Arrow", "Survivor", "")]);
        FoundationEquipmentProjection.Read(revision: 1, world: World(root: With(root: ended, campaign: ended.Campaign
                .WithExplored(explored: [new ExploredSpan { From = 90_000, To = 100_000 }])))).Impacts
                .Select(selector: row => (row.Id, row.Type, row.Kind, row.Target)).ShouldBe(
                        expected: [(8, "Arrow", "Portal", "right.portal.1")]);

        session.Revisions.TryPublish(participants: quiet.Snapshot.Participants, combat: CombatState.Empty.WithFlight(
                arrows: [], impacts: [], marks: [marks[0], Mark(shot: Shot(id: 9, source: zombie, x: 0, spit: true),
                        kind: ProjectileKind.Survivor, target: "survivor-02")])).ShouldBeTrue();
        foreach ((long wait, long[] rows) in new (long, long[])[] { (0, [1, 9]), (999, [1, 9]), (1, [1]), (1999, [1]),
            (1, []) })
        {
            session.Step(elapsedMilliseconds: wait);
            Numbers(root: Root(session: session), collection: "Impacts").ShouldBe(expected: rows);
        }
    }

    /// <summary>
    /// A survivor shoots at the first right portal, whose front face is 1 u before its center. The face can be explored
    /// while the center is not. As long as the portal has no row, the arrow has one only up to 1 u before the border,
    /// and nothing says that it hit something. From 76 u on everybody knows the portal and the hit.
    /// </summary>
    [Theory]
    [InlineData(60_000, 6000, false)]
    [InlineData(75_000, 2000, false)]
    [InlineData(75_999, 2000, false)]
    [InlineData(76_000, 2000, true)]
    public void Arrow_AtAPortal_TellsNothingAboutAHiddenOne(int from, int rise, bool known)
    {
        FoundationSession session = CampaignRootTests.Authored();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: "survivor-02");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: "survivor-02");
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: "survivor-02", x: CampOrderTests.Relative(session: session, x: from));
            CampSafetyTests.Survivor(root: root, id: "survivor-02")["Facing"] = 1;
        });
        session.AttackUncontrolled(survivorId: "survivor-02", sequence: Root(session: session).Snapshot.Revision + 1,
                aim: new CombatAim(x: from + 10_000, y: 1500 + rise)).Status.ShouldBe(expected: CombatStatus.Accepted);
        List<string> ends = [];
        int flying = 0;
        while (ends.Count == 0 && Root(session: session).Combat.Arrows.Length > 0)
        {
            session.Step(elapsedMilliseconds: 16);
            RunPublication root = Root(session: session);
            JsonElement world = World(root: root);
            world.GetProperty(propertyName: "Portals").GetArrayLength().ShouldBe(expected: known ? 1 : 0);
            decimal border = root.Campaign.Explored[^1].To - 1000;
            foreach (JsonElement row in world.GetProperty(propertyName: "Arrows").EnumerateArray())
            {
                row.GetProperty(propertyName: "X").GetDecimal().ShouldBeLessThanOrEqualTo(expected: border);
                flying++;
            }

            ends.AddRange(collection: world.GetProperty(propertyName: "Impacts").EnumerateArray().Select(selector:
                    row => row.GetProperty(propertyName: "TargetId").GetString().ShouldNotBeNull()));
        }

        flying.ShouldBeGreaterThan(expected: 10);
        ends.ShouldBe(expected: known ? ["right.portal.1"] : []);
        PortalDefenseTests.Portal(root: Root(session: session), id: "right.portal.1").Health.ShouldBeLessThan(
                expected: 2500, customMessage: "the arrow hit the portal");
    }

    /// <summary>
    /// For everybody an arrow at a hidden portal or zombie ends exactly like the same arrow that meets nothing: with
    /// the target at every place up to 2 u behind the border, on both sides, and also when a gap parts the explored
    /// ground.
    /// As soon as the center of the target is explored, the hit has a row.
    /// </summary>
    [Theory]
    [InlineData("portal", 1)]
    [InlineData("portal", -1)]
    [InlineData("zombie", 1)]
    [InlineData("zombie", -1)]
    public void Arrow_AtAHiddenTarget_EndsLikeOneThatMeetsNothing(string kind, int side)
    {
        long place = kind is "portal" ? 100_000 : 60_000;
        RunPublication[] hits = Flight(kind: kind, side: side, target: true);
        RunPublication[] misses = Flight(kind: kind, side: side, target: false);
        hits[^1].Combat.Marks.ShouldHaveSingleItem().Kind.ShouldNotBe(expected: ProjectileKind.Terrain);
        (long behind, long gap)[] cases = [.. Enumerable.Range(start: 0, count: 17).SelectMany(selector: step =>
                new long[] { 0, 1, 700, 3000 }.Select(selector: gap => (step * 125L, gap)))];
        int rows = cases.AsParallel().Sum(selector: row =>
        {
            (long behind, long gap) = row;
            long border = place - behind;
            ExploredSpan[] spans = gap == 0 ? [Span(side: side, from: 0, to: border)]
                    : [Span(side: side, from: 0, to: border - 1500 - gap), Span(side: side, from: border - 1500,
                            to: border)];
            RunPublication Known(RunPublication root)
            {
                return With(root: root, campaign: root.Campaign.WithExplored(explored: [.. spans.OrderBy(
                        keySelector: span => span.From)]));
            }

            bool known = behind == 0;
            string[] hit = [.. hits.Select(selector: root => Flying(root: Known(root: root)))];
            string[] missed = [.. misses.Select(selector: root => Flying(root: Known(root: root)))];
            string.Equals(a: string.Join(separator: '\n', values: hit), b: string.Join(separator: '\n',
                    values: missed), comparisonType: StringComparison.Ordinal).ShouldBe(expected: !known,
                            customMessage: $"{behind} behind the border, gap {gap}");
            if (known)
            {
                hit[^1].ShouldContain(expected: "\"TargetId\":\"" + hits[^1].Combat.Marks[0].TargetId + "\"");
            }

            return hit.Count(predicate: text => text.Contains(value: "VelocityX",
                    comparisonType: StringComparison.Ordinal));
        });

        rows.ShouldBeGreaterThan(expected: 100);
    }

    /// <summary>
    /// At the edge of the map nothing can stand behind the border, so an arrow keeps its row to the end.
    /// </summary>
    [Fact]
    public void Arrow_AtTheEdgeOfTheMap_KeepsItsRow()
    {
        RunPublication root = Root(session: CampaignRootTests.Authored());
        long edge = root.Definitions.Camp.Sites.RightEdgeSubunits;
        RunPublication flying = With(root: root, combat: CombatState.Empty.WithFlight(arrows:
                [Shot(id: 1, source: "stand-in", x: edge), Shot(id: 2, source: "stand-in", x: -edge)], impacts: []));
        Numbers(root: With(root: flying, campaign: flying.Campaign.WithExplored(explored:
                [new ExploredSpan { From = -edge, To = edge }])), collection: "Arrows").ShouldBe(expected: [1, 2]);
        Numbers(root: With(root: flying, campaign: flying.Campaign.WithExplored(explored:
                [new ExploredSpan { From = 1 - edge, To = edge - 1 }])), collection: "Arrows").ShouldBeEmpty();
    }

    /// <summary>
    /// The arrow of a zombie that has left through its portal is still the arrow of a zombie: it has a row on explored
    /// ground and none elsewhere, and the missing shooter stops nothing.
    /// </summary>
    [Fact]
    public void Shots_OfAZombieThatLeft_AreFiltered()
    {
        RunPublication root = Root(session: ZombieRetreatTests.Leaving());
        ProjectileArrow arrow = root.Combat.Arrows.ShouldHaveSingleItem();
        root.Population.Survivors.ShouldNotContain(elementPredicate: row => StringComparer.Ordinal.Equals(x: row.Id,
                y: arrow.SourceId));
        Numbers(root: root, collection: "Arrows").ShouldBe(expected: [arrow.Id]);
        Numbers(root: With(root: root, campaign: root.Campaign.WithExplored(explored:
                [new ExploredSpan { From = 0, To = 90_000 }])), collection: "Arrows").ShouldBeEmpty();
    }

    /// <summary>A run without a camp has no explored ground and hides nothing: every flight has a row.</summary>
    [Fact]
    public void Runs_WithoutACampaign_HideNothing()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: 20_000);
        CampGuardTests.Hostile(session: session, id: "hostile-a", contactX: 26_000, bow: true);
        session.AttackUncontrolled(survivorId: "hostile-a", sequence: 1, aim: new CombatAim(x: 20_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        Root(session: session).Campaign.IsEmpty.ShouldBeTrue();
        Numbers(root: Root(session: session), collection: "Arrows").ShouldBe(expected: [1]);
        session.Step(elapsedMilliseconds: 1000);
        JsonElement world = World(root: Root(session: session));
        Ids(world: world, collection: "Actors", column: null).ShouldContain(elementPredicate: id =>
                StringComparer.Ordinal.Equals(x: id, y: "hostile-a"));
        world.GetProperty(propertyName: "Impacts").EnumerateArray().Single().GetProperty(propertyName: "Id").GetInt64()
                .ShouldBe(expected: 1);
        world.GetProperty(propertyName: "Rallies").GetArrayLength().ShouldBe(expected: 0);
    }

    /// <summary>
    /// The header is null in an open run. Without a portal the first publication has the victory, and a joining guest
    /// sees the card in its first world. The host closes it. A later defeat keeps the victory beside both of its
    /// causes. One message and the parts of a world carry the same value.
    /// </summary>
    [Fact]
    public void Outcome_Header_FollowsTheRun()
    {
        RunPublication open = Root(session: CampaignRootTests.Authored());
        CheckOutcome(root: open, text: "null", defeated: false, shown: false);
        CampaignOutcome lost = CampVictoryTests.Won(at: 0) with { DefeatAt = 7, DefeatDay = 1, NoSurvivors = true };
        CheckOutcome(root: With(root: open, campaign: open.Campaign.WithOutcome(outcome: lost)), text: Text(at: 0,
                dismissed: false, defeat: "7,\"DefeatDay\":1,\"MainDestroyed\":false,\"NoSurvivors\":true"),
                defeated: true, shown: false);

        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        CampOrderTests.Seed(session: host, edit: root =>
        {
            foreach (string id in CampVictoryTests.Five.Add(item: CampVictoryTests.Last))
            {
                Destroy(root: root, id: id, at: 0);
            }
        });
        FoundationCoordinator guest = room.Join(sender: 2);
        Read(guest: guest).VictoryShown.ShouldBeTrue();
        CheckOutcome(root: Root(session: host), text: Text(at: 0, dismissed: false), defeated: false, shown: true);
        room.Host.DismissVictory().ShouldBeTrue();
        CheckOutcome(root: Root(session: host), text: Text(at: 0, dismissed: true), defeated: false, shown: false);
        room.Exchange(sender: 2, guest: guest, elapsed: 500);
        RunPublication last = Root(session: host);
        host.Revisions.TryPublish(participants: last.Snapshot.Participants, world: CampDefeatTests.WithMain(
                world: last.World, health: 0), population: CampDefeatTests.Dead(population: last.Population))
                .ShouldBeTrue();
        CheckOutcome(root: Root(session: host), text: Text(at: 0, dismissed: true, defeat: "500,\"DefeatDay\":1,"
                + "\"MainDestroyed\":true,\"NoSurvivors\":true"), defeated: true, shown: false);
        Publish(room: room, guest: guest);
        OutcomeRow outcome = Read(guest: guest).Outcome.ShouldNotBeNull();
        outcome.ShouldBe(expected: new OutcomeRow
        {
            VictoryAt = 0,
            VictoryDay = 1,
            Dismissed = true,
            DefeatAt = 500,
            DefeatDay = 1,
            MainDestroyed = true,
            NoSurvivors = true,
        });
        Read(guest: guest).Defeated.ShouldBeTrue();
    }

    /// <summary>
    /// Only the host closes the card, only once and only after a victory. The call of a guest sends no packet and
    /// changes nothing. Host and guest get the closed card with the same revision.
    /// </summary>
    [Fact]
    public void Continue_OnlyTheHost()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationCoordinator guest = room.Join(sender: 2);
        Unchanged(room: room, call: room.Host.DismissVictory);
        CampOrderTests.Seed(session: host, edit: root =>
        {
            foreach (string id in CampVictoryTests.Five.Add(item: CampVictoryTests.Last))
            {
                Destroy(root: root, id: id, at: 0);
            }
        });
        Publish(room: room, guest: guest);
        Read(guest: guest).VictoryShown.ShouldBeTrue();
        Unchanged(room: room, call: guest.DismissVictory);
        Publish(room: room, guest: guest);
        Read(guest: guest).VictoryShown.ShouldBeTrue();

        room.Host.DismissVictory().ShouldBeTrue();
        room.Host.PendingPublication.ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        guest.ReadRunRender().ShouldNotBeNull().Roster.Revision.ShouldBe(
                expected: Root(session: host).Snapshot.Revision);
        SameWorld(guest: guest, host: host);
        Read(guest: guest).Outcome.ShouldNotBeNull().Dismissed.ShouldBeTrue();
        Read(guest: guest).VictoryShown.ShouldBeFalse();
        Unchanged(room: room, call: room.Host.DismissVictory);
        new FoundationCoordinator(playerId: "alone", label: "Alone").DismissVictory().ShouldBeFalse();
    }

    /// <summary>
    /// A campaign row with a missing or an added member, a wrong type, a number that is not finite or a value out of
    /// range is refused, in one message and in parts, and the guest keeps its last good world.
    /// </summary>
    [Fact]
    public void Rows_Malformed_AreRefused()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationCoordinator guest = room.Join(sender: 2);
        Stand(session: host, x: 76_000);
        ProjectileArrow spit = Shot(id: 1, source: "zombie-000001", x: 0, spit: true);
        host.Revisions.TryPublish(participants: Root(session: host).Snapshot.Participants, combat: CombatState.Empty
                .WithFlight(arrows: [spit], impacts: [], marks: [Mark(shot: Shot(id: 2, source: "zombie-000001",
                        x: 0, spit: true), kind: ProjectileKind.Terrain, target: "ground")])).ShouldBeTrue();
        Publish(room: room, guest: guest);
        Give(room: room, guest: guest, accepted: true, change: world => world["Outcome"] = JsonNode.Parse(
                json: Text(at: 0, dismissed: false)));
        string kept = World(guest: guest).GetRawText();
        foreach ((string place, string value) in _malformed)
        {
            Give(room: room, guest: guest, accepted: false, change: world => Spoil(world: world, place: place,
                    value: value), name: place + " " + value);
            World(guest: guest).GetRawText().ShouldBe(expected: kept);
        }

        foreach (string collection in new[] { "Explored", "Portals", "Rallies", "Spits", "Impacts" })
        {
            Give(room: room, guest: guest, accepted: false, change: world => world[collection].ShouldNotBeNull()
                    .AsArray().Add(item: world[collection].ShouldNotBeNull()[0].ShouldNotBeNull().DeepClone()),
                    name: "two " + collection);
            Give(room: room, guest: guest, accepted: false, change: world => world.Remove(propertyName: collection)
                    .ShouldBeTrue(), name: "no " + collection);
        }

        Give(room: room, guest: guest, accepted: false, change: world => world.Remove(propertyName: "Outcome")
                .ShouldBeTrue());
        Give(room: room, guest: guest, accepted: true, change: _ => { });
    }

    /// <summary>
    /// While a defender delay runs, one wave waits and two others send zombies, a guest gets every packet. None of
    /// them, and none of its private views, has a word about the seed, a wave, a hidden portal or a hidden zombie. The
    /// known portal and a zombie on explored ground are found by the same search.
    /// </summary>
    [Fact]
    public void Hidden_Facts_AreInNoByte()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationSession host = Begin(coordinator: room.Host);
        FoundationCoordinator guest = room.Join(sender: 2);
        CampOrderTests.Seed(session: host, edit: root =>
                root["Inventory"].ShouldNotBeNull()["NextItemId"] = 770_000_000);
        PortalDefenseTests.Blow(session: host, portal: "left.portal.1", id: "survivor-05");
        CampVictoryTests.Destroy(session: host, portal: "right.portal.1", id: "survivor-06");
        string[] waves = [.. Root(session: host).Campaign.Waves.Select(selector: wave => wave.Id)];
        waves.ShouldBe(expected: ["wave.defense.left.portal.1.1", "wave.retaliation.right.portal.1.left.portal.1",
            "wave.retaliation.right.portal.1.right.portal.2"]);
        Publish(room: room, guest: guest);
        for (int pulse = 0; pulse < 42; pulse++)
        {
            Root(session: host).Campaign.Waves.Select(selector: wave => wave.Id).ShouldBe(expected: waves);
            guest.Update(elapsedMilliseconds: 500);
            room.Exchange(sender: 2, guest: guest, elapsed: 500);
        }

        RunPublication root = Root(session: host);
        ZombieRecord[] hidden = [.. root.Campaign.Zombies.Where(predicate: row => row.SourceId is "right.portal.2")];
        hidden.Length.ShouldBe(expected: 3);
        string[] items = [.. hidden.SelectMany(selector: row => root.Inventory.CarriedBy(survivorId: row.Id)).Select(
                selector: item => FormattableString.Invariant(formattable: $"{item.Id}"))];
        items.ShouldNotBeEmpty();
        items.ShouldAllBe(elementPredicate: id => id.StartsWith(value: "77",
                comparisonType: StringComparison.Ordinal));
        root.Campaign.Zombies.Length.ShouldBe(expected: 6);
        IEnumerable<string> views = guest.ReadRunRender().ShouldNotBeNull().Views.Values.SelectMany(selector: view =>
                view.Rows.Append(element: view.Header)).Select(selector: row => row.GetRawText());
        string sent = string.Join(separator: '\n', values: room.History.Select(selector: packet =>
                Encoding.UTF8.GetString(bytes: packet.Payload)).Concat(second: views).Append(
                        element: World(guest: guest).GetRawText()));
        string seen = root.Campaign.Zombies.First(predicate: row => row.SourceId is "left.portal.1").Id;
        foreach (string known in new[] { "\"right.portal.1\"", "\"left.portal.1\"", "\"" + seen + "\"" })
        {
            sent.Contains(value: known, comparisonType: StringComparison.Ordinal).ShouldBeTrue(customMessage: known);
        }

        string[] seeds = Seeds(root: root);
        seeds.ShouldAllBe(elementPredicate: seed => seed.Length > 7);
        foreach (string secret in _secrets.Concat(second: waves).Concat(second: items).Concat(second: seeds).Concat(
                second: hidden.Select(selector: row => row.Id)))
        {
            sent.Contains(value: secret, comparisonType: StringComparison.OrdinalIgnoreCase).ShouldBeFalse(
                    customMessage: secret);
        }

        CheckPortalRows(room: room);
        string saved = Encoding.UTF8.GetString(bytes: host.CaptureRunSnapshot());
        saved.ShouldNotContain(expected: Secret);
        saved.ShouldContain(expected: root.Campaign.Secret);
    }

    /// <summary>
    /// A host draws a new secret for each run. So two runs share neither the secret of the campaign nor a seed, and
    /// none is the one that would follow from the session ID, which every guest has.
    /// </summary>
    [Fact]
    public void Host_EachRun_DrawsANewSecretAndNotItsSessionId()
    {
        var known = new HashSet<string>(comparer: StringComparer.Ordinal);
        for (int run = 0; run < 2; run++)
        {
            RunPublication root = Root(session: SurvivorsPublicationTests.Session(coordinator:
                    new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged).Host));
            string id = root.Snapshot.SessionId;
            string[] computed = Seeds(root: Root(session: FoundationSession.CreateFromResources(sessionId: id,
                    playerId: "host", actorId: "actor", secret: id, read: CampCoherenceTests.Packaged)));
            foreach (string seed in Seeds(root: root).Concat(second: computed))
            {
                known.Add(item: seed).ShouldBeTrue();
            }
        }
    }

    /// <summary>The secret of the run whose messages are searched.</summary>
    private const string Secret = "7C1E94D2B85F40A6936D0F2BE1A7C358";

    /// <summary>What no message may have, in any case of its letters: the members with their quotation marks.</summary>
    private static readonly string[] _secrets =
    [
        Secret, "\"Secret\"", "\"Waves\"", "\"ReadyAt\"", "\"TriggeredAt\"", "\"Released\"",
        "\"NextTrigger\"", "\"LastDefenseAt\"", "retaliation", "wave.", "left.portal.2", "left.portal.3",
        "right.portal.2", "right.portal.3",
    ];

    /// <summary>
    /// The place and the wrong JSON value of each refused world. An empty value removes the member.
    /// </summary>
    private static readonly (string place, string value)[] _malformed =
    [
        ("Explored/Spans", ""), ("Explored/Seen", "1"), ("Explored/Spans", "\"all\""), ("Explored/Spans", "[0,1e999]"),
        ("Explored/Spans", "[5,4]"), ("Explored/Spans", "[5]"), ("Explored/Spans", "[]"),
        ("Explored/Spans", "[0,10,10,20]"), ("Explored/Spans", "[0,1.5]"), ("Explored/Id", "\"other\""),
        ("Portals/DestroyedAt", ""), ("Portals/Defenses", "1"), ("Portals/Health", "\"full\""),
        ("Portals/Health", "1e999"), ("Portals/Health", "2501"), ("Portals/Health", "-1"), ("Portals/Maximum", "0"),
        ("Portals/DestroyedAt", "5"), ("Portals/DestroyedAt", "-1"), ("Portals/Id", "\"\""),
        ("Rallies/Next", ""), ("Rallies/Price", "25"), ("Rallies/Stationed", "\"8\""), ("Rallies/X", "1e999"),
        ("Rallies/Ready", "-1"), ("Rallies/Needed", "8.5"), ("Rallies/State", "\"Gone\""),
        ("Rallies/Side", "\"Center\""), ("Rallies/Target", "7"),
        ("Spits/VelocityY", ""), ("Spits/Type", "\"Spit\""), ("Spits/X", "null"), ("Spits/VelocityX", "1e999"),
        ("Spits/Y", "1e300"),
        ("Impacts/Type", ""), ("Impacts/Damage", "12"), ("Impacts/Type", "5"), ("Impacts/X", "1e999"),
        ("Impacts/Type", "\"Stone\""), ("Impacts/TargetId", "null"),
        ("Outcome/Dismissed", ""), ("Outcome/Portals", "6"), ("Outcome/MainDestroyed", "1"),
        ("Outcome/VictoryAt", "1e999"), ("Outcome/VictoryAt", "-1"), ("Outcome/VictoryDay", "0"),
        ("Outcome/VictoryDay", "null"), ("Outcome/DefeatDay", "2"), ("Outcome", "\"won\""),
        ("Outcome", "{\"VictoryAt\":null,\"VictoryDay\":null,\"Dismissed\":true,\"DefeatAt\":5,\"DefeatDay\":1,"
                + "\"MainDestroyed\":true,\"NoSurvivors\":false}"),
    ];

    /// <summary>Gives a new host its run, started in the ordinary way, but with a secret that the test knows.</summary>
    private static FoundationSession Begin(FoundationCoordinator coordinator)
    {
        FieldInfo field = typeof(FoundationCoordinator).GetField(name: "_session",
                bindingAttr: BindingFlags.NonPublic | BindingFlags.Instance).ShouldNotBeNull();
        var session = FoundationSession.CreateFromResources(sessionId: SurvivorsPublicationTests.Session(
                coordinator: coordinator).Snapshot.SessionId, playerId: "host", actorId: "actor", secret: Secret,
                read: CampCoherenceTests.Packaged);
        field.SetValue(obj: coordinator, value: session);
        return session;
    }

    /// <summary>Gives the secret of the campaign and the seeds of the wildlife and of the succession as text.</summary>
    private static string[] Seeds(RunPublication root)
    {
        return [root.Campaign.Secret, .. new[] { root.Camp.Resources.WildlifeSeed, root.Succession.Seed }.Select(
                selector: seed => seed.ToString(provider: CultureInfo.InvariantCulture))];
    }

    /// <summary>
    /// Asserts that each portal row in every packet has the five public members and no other one. The structures of the
    /// camp have the same name as the count of defences, so the search in the text cannot tell them apart.
    /// </summary>
    private static void CheckPortalRows(SurvivorsPublicationTests.Room room)
    {
        FoundationRunFrame[] frames = [.. room.History.Select(selector: packet => FoundationProtocol.Decode(
                bytes: packet.Payload).Game).OfType<FoundationRunFrame>()];
        JsonElement[] rows =
        [
            .. frames.Where(predicate: frame => frame.Body?.TryGetProperty(propertyName: "Portals", value: out _)
                    == true).SelectMany(selector: frame => frame.Body.ShouldNotBeNull().GetProperty(
                            propertyName: "Portals").EnumerateArray()),
            .. frames.SelectMany(selector: frame => frame.Rows).Where(predicate: row => row.TryGetProperty(
                    propertyName: "Collection", value: out JsonElement name) && name.GetString() is "Portals").Select(
                            selector: row => row.GetProperty(propertyName: "Row")),
        ];
        rows.Length.ShouldBeGreaterThan(expected: 8);
        foreach (JsonElement row in rows)
        {
            row.EnumerateObject().Select(selector: member => member.Name).ShouldBe(
                    expected: ["Id", "X", "Health", "Maximum", "DestroyedAt"]);
        }
    }

    /// <summary>Writes a wrong value into the first row of a collection or into the outcome.</summary>
    private static void Spoil(JsonObject world, string place, string value)
    {
        string[] steps = place.Split(separator: '/');
        JsonObject target = steps.Length == 1 ? world : (world[steps[0]] is JsonArray rows ? rows[0] : world[steps[0]])
                .ShouldNotBeNull().AsObject();
        if (value.Length == 0)
        {
            target.Remove(propertyName: steps[^1]).ShouldBeTrue();
            return;
        }

        target[steps[^1]] = JsonNode.Parse(json: value);
    }

    /// <summary>Calls Continue where it must do nothing: no answer, no packet and no new revision.</summary>
    private static void Unchanged(SurvivorsPublicationTests.Room room, Func<bool> call)
    {
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        RunPublication before = Root(session: host);
        (int, int) sent = (room.HostPort.Sent.Count, room.GuestPort(sender: 2).Sent.Count);
        call().ShouldBeFalse();
        Root(session: host).ShouldBeSameAs(expected: before);
        (room.HostPort.Sent.Count, room.GuestPort(sender: 2).Sent.Count).ShouldBe(expected: sent);
        room.Host.PendingPublication.ShouldBeFalse();
    }

    /// <summary>Gives the outcome header with a victory on day 1, and with the text of a defeat.</summary>
    private static string Text(long at, bool dismissed, string defeat = "null,\"DefeatDay\":null,"
            + "\"MainDestroyed\":false,\"NoSurvivors\":false")
    {
        return FormattableString.Invariant(formattable: $"{{\"VictoryAt\":{at},\"VictoryDay\":1,\"Dismissed\":")
                + (dismissed ? "true" : "false") + ",\"DefeatAt\":" + defeat + "}";
    }

    /// <summary>
    /// Checks the outcome in the world of the host, in one state message and in the parts of the world, and what a view
    /// makes of it.
    /// </summary>
    private static void CheckOutcome(RunPublication root, string text, bool defeated, bool shown)
    {
        JsonElement world = World(root: root);
        world.EnumerateObject().Select(selector: member => member.Name).Skip(count: 5).Take(count: 2).ShouldBe(
                expected: ["Clock", "Outcome"]);
        JsonElement? state = FoundationProtocol.Decode(bytes: FoundationPublicWorld.EncodeState(roster: root.Snapshot,
                world: world).ShouldNotBeNull()).Game.ShouldNotBeNull().Body;
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: root.Snapshot, world: world))
        {
            received = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        foreach (JsonElement view in new[] { world, state.ShouldNotBeNull(), received.ShouldNotBeNull().world })
        {
            view.GetProperty(propertyName: "Outcome").GetRawText().ShouldBe(expected: text);
            CampaignWorld read = Typed(root: root, world: view);
            (read.Defeated, read.VictoryShown, read.Outcome is null).ShouldBe(expected:
                    (defeated, shown, text is "null"));
        }
    }

    private static CampaignWorld Typed(RunPublication root, JsonElement world)
    {
        return CampaignWorld.Read(readback: new FoundationRunReadback(roster: root.Snapshot, world: world,
                views: [], feedback: null), binding: "local");
    }

    private static ImmutableArray<RallyRow> Rallies(FoundationSession session)
    {
        RunPublication root = Root(session: session);
        return Typed(root: root, world: World(root: root)).Rallies;
    }

    /// <summary>Compares the typed rows of both sides with the offers of the core, member by member.</summary>
    private static void CheckRallies(FoundationSession session)
    {
        FoundationProtocol.ValidateWorld(body: World(root: Root(session: session))).ShouldBeTrue();
        Rallies(session: session).ShouldBe(expected: [.. new[] { SiteSide.Left, SiteSide.Right }.Select(
                selector: side => RallyOrderTests.Offer(session: session, side: side)).Select(selector: offer =>
                        new RallyRow
                        {
                            Id = offer.Id,
                            Side = offer.Side.ToString(),
                            X = offer.X,
                            Stationed = offer.Stationed,
                            Ready = offer.Ready,
                            Needed = offer.Needed,
                            Melee = offer.Melee,
                            Archers = offer.Archers,
                            Unarmed = offer.Unarmed,
                            Next = offer.Next,
                            State = offer.State.ToString(),
                            Order = offer.Order?.Id,
                            Target = offer.Target,
                            Out = offer.Out,
                            OnTheWay = offer.OnTheWay,
                        })]);
    }

    private static (string? next, string state, string? order, string? target, int gone, int returning) Order(
            RallyRow row)
    {
        return (row.Next, row.State, row.Order, row.Target, row.Out, row.OnTheWay);
    }

    /// <summary>Gets the rows of the two rally commands in the private camp scope of the host's player.</summary>
    private static (string? kind, string? target, int price, string? status)[] Offers(FoundationSession session)
    {
        return [.. CampProjections.CampView(root: Root(session: session), actor: SurvivorsMeleeTests.Survivor(
                session: session), generation: 1).rows.Where(predicate: row => Text(row: row, name: "Kind") is
                        "camp-assault" or "camp-recall").Select(selector: row => (Text(row: row, name: "Kind"),
                                Text(row: row, name: "TargetId"), row.GetProperty(propertyName: "Price").GetInt32(),
                                Text(row: row, name: "Status")))];
    }

    /// <summary>Gives a shot that is at the place at the time 0 and does not move.</summary>
    private static ProjectileArrow Shot(long id, string source, decimal x, bool spit = false, bool hostile = true)
    {
        return new ProjectileArrow(id: id, sourceId: source, hostile: hostile, damage: 10, launchedAt: 0,
                expiresAt: 3000, position: (x, 1000), velocity: (0, 0), aim: new CombatAim(x: 0, y: 0),
                type: spit ? ProjectileType.Spit : ProjectileType.Arrow);
    }

    private static ExploredSpan Span(int side, long from, long to)
    {
        return new ExploredSpan
        {
            From = Math.Min(val1: side * from, val2: side * to),
            To = Math.Max(val1: side * from, val2: side * to),
        };
    }

    /// <summary>
    /// Shoots at the nearest portal of a side, or level at a zombie 60 u from the camp, and gives the run after each
    /// step from 4 u before the target to 200 ms after the hit. Without the target the same arrow meets nothing there.
    /// </summary>
    private static RunPublication[] Flight(string kind, int side, bool target)
    {
        bool portal = kind is "portal";
        long place = side * (portal ? 100_000 : 60_000);
        long from = place - (side * (portal ? 24_500 : 12_000));
        FoundationSession session = CampaignRootTests.Authored(destroyed: portal && !target ? [side < 0
                ? "left.portal.1" : "right.portal.1"] : []);
        if (!portal && target)
        {
            _ = ZombieArchetypeTests.Zombie(session: session, archetype: "brute", x: CampOrderTests.Relative(
                    session: session, x: place));
            CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Rows(root: root, name: "Zombies")
                    .Clear());
        }

        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: "survivor-02");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: "survivor-02");
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: "survivor-02", x: CampOrderTests.Relative(session: session, x: from));
            CampSafetyTests.Survivor(root: root, id: "survivor-02")["Facing"] = side;
        });
        session.AttackUncontrolled(survivorId: "survivor-02", sequence: Root(session: session).Snapshot.Revision + 1,
                aim: portal ? new CombatAim(x: from + (side * 10_000), y: 3500) : new CombatAim(x: place, y: 1500))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        List<RunPublication> roots = [];
        int after = 0;
        while (after < 12)
        {
            session.Step(elapsedMilliseconds: 16);
            RunPublication root = Root(session: session);
            decimal? x = root.Combat.Arrows.IsEmpty ? null : root.Combat.Arrows[0].At(now: root.ElapsedMilliseconds).x;
            if (x is null || Math.Abs(value: x.Value) > Math.Abs(value: place) - 4000)
            {
                roots.Add(item: root);
                after += x is null || Math.Abs(value: x.Value) > Math.Abs(value: place) - 1000 ? 1 : 0;
            }
        }

        return [.. roots];
    }

    /// <summary>Gives the public rows of the flying arrows and of their ends as text.</summary>
    private static string Flying(RunPublication root)
    {
        JsonElement world = World(root: root);
        return world.GetProperty(propertyName: "Arrows").GetRawText() + world.GetProperty(propertyName: "Impacts")
                .GetRawText();
    }

    private static ProjectileMark Mark(ProjectileArrow shot, ProjectileKind kind, string target)
    {
        return new ProjectileMark(contact: new ProjectileContact(arrow: shot, targetId: target, kind: kind, at: 0));
    }

    private static long[] Numbers(RunPublication root, string collection)
    {
        return [.. World(root: root).GetProperty(propertyName: collection).EnumerateArray().Select(selector: row =>
                row.GetProperty(propertyName: "Id").GetInt64())];
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Gives the same root with another part. No rule and no check runs over it.</summary>
    private static RunPublication With(RunPublication root, RunCamp? camp = null, RunCampaign? campaign = null,
            CombatState? combat = null, LootState? loot = null, RunWorld? world = null)
    {
        return new RunPublication(snapshot: root.Snapshot, world: world ?? root.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions,
                population: root.Population, inventory: root.Inventory, combat: combat ?? root.Combat,
                loot: loot ?? root.Loot, succession: root.Succession, camp: camp ?? root.Camp,
                campaign: campaign ?? root.Campaign);
    }

    private static WorldAnchor Pile(long x)
    {
        return new WorldAnchor(id: FormattableString.Invariant(formattable: $"pile-{x}"),
                contact: new WorldPoint(x: x, y: 0), kind: WorldAccess.Pile);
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
    /// packet and leaves the old world, and as parts the same world is refused as well.
    /// </summary>
    private static void Give(SurvivorsPublicationTests.Room room, FoundationCoordinator guest, bool accepted,
            Action<JsonObject> change, string name = "")
    {
        FoundationRunReadback before = guest.ReadRunRender().ShouldNotBeNull();
        long rejected = guest.RejectedPackets;
        JsonObject world = JsonNode.Parse(json: World(guest: guest).GetRawText()).ShouldNotBeNull().AsObject();
        change(obj: world);
        var roster = new FoundationSnapshot(sessionId: before.Roster.SessionId, revision: before.Roster.Revision + 1,
                participants: before.Roster.Participants);
        JsonElement body = JsonSerializer.SerializeToElement(value: world);
        room.ReceivePart(sender: 2, guest: guest, data: FoundationPublicWorld.EncodeState(roster: roster, world: body)
                .ShouldNotBeNull());
        Exception? failure = Record.Exception(testCode: () =>
        {
            var assembler = new FoundationPublicWorld();
            foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: body))
            {
                _ = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
            }
        });
        (failure is null).ShouldBe(expected: accepted, customMessage: name + " in parts");
        (guest.RejectedPackets, guest.ReadRunRender().ShouldNotBeNull().Roster.Revision).ShouldBe(expected:
                (rejected + (accepted ? 0 : 1), before.Roster.Revision + (accepted ? 1 : 0)), customMessage: name);
    }
}
