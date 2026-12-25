using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the public collection Works of a real host (specification 17.9): what the row of each kind of building says,
/// and that the check of a guest and the reader of the client take every such row with the same values. Malformed rows
/// are in <see cref="CampWorksWireTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorksStateTests
{
    /// <summary>
    /// A camp with all three buildings has four rows in the order of their ids. Each row has the same fifteen members,
    /// and a member that its kind of building does not use is null.
    /// </summary>
    [Fact]
    public void Rows_AllKinds_SetExactlyTheirMembers()
    {
        FoundationSession session = Busy();
        CampWorksRows.Public(root: CampSafetyTests.Root(session: session)).Select(selector: row => row.GetRawText())
                .ShouldBe(expected:
        [
            """{"Id":"left.barracks.1","Inside":0,"Places":20,"Alarm":null,"Workers":null,"WorkerLimit":null"""
                    + ""","Working":null,"Wood":null,"WoodLimit":null,"Queue":null,"QueueMoves":null"""
                    + ""","Products":null,"Progress":null,"StashWood":null,"Waiting":null}""",
            """{"Id":"main","Inside":0,"Places":8,"Alarm":false,"Workers":null,"WorkerLimit":null"""
                    + ""","Working":null,"Wood":null,"WoodLimit":null,"Queue":null,"QueueMoves":null"""
                    + ""","Products":null,"Progress":null,"StashWood":null,"Waiting":null}""",
            """{"Id":"right.sawmill.1","Inside":2,"Places":null,"Alarm":null,"Workers":2,"WorkerLimit":4"""
                    + ""","Working":true,"Wood":7,"WoodLimit":40,"Queue":null,"QueueMoves":null"""
                    + ""","Products":null,"Progress":null,"StashWood":null,"Waiting":null}""",
            """{"Id":"right.workshop.1","Inside":null,"Places":null,"Alarm":null,"Workers":1,"WorkerLimit":1"""
                    + ""","Working":true,"Wood":7,"WoodLimit":10,"Queue":["IT-25","IT-02","IT-25"],"QueueMoves":6"""
                    + ""","Products":[{"DefinitionId":"IT-02","Quantity":20},{"DefinitionId":"IT-25","Quantity":1}]"""
                    + ""","Progress":25,"StashWood":5,"Waiting":null}""",
        ]);
    }

    /// <summary>
    /// The row of the main building and of a barracks counts the people that sleep there now, and the flag of the bell
    /// is true from the ring until the alarm is over.
    /// </summary>
    [Fact]
    public void Rows_PeopleInsideAndTheBell_FollowTheCamp()
    {
        FoundationSession session = Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        CampReservesTests.Place(session: session, survivorId: Second, x: -7000);
        CampReservesTests.Place(session: session, survivorId: Third, x: -7000);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: [Second, Third, Fourth, Fifth, Sixth]);
        int barracks = session.Population.Ordinary().Count(predicate: row => CampSafetyTests.Same(left: row.InsideId,
                right: Barracks));
        barracks.ShouldBeGreaterThanOrEqualTo(expected: 2);
        Row(session: session, id: Barracks).Inside.ShouldBe(expected: barracks);
        Row(session: session, id: Main).Inside.ShouldBe(expected: 5 - barracks);
        Row(session: session, id: Main).Alarm.ShouldBe(expected: false);
        Alarm(session: session);
        Row(session: session, id: Main).Alarm.ShouldBe(expected: true);
        Row(session: session, id: Barracks).Alarm.ShouldBeNull();
        Calm(session: session);
        Row(session: session, id: Main).Alarm.ShouldBe(expected: false);
    }

    /// <summary>
    /// A building that was destroyed gives no places and has the limits 0. Its store and its bench read empty from the
    /// first moment, but the people keep their job and the wood in the stash is what it is.
    /// </summary>
    [Fact]
    public void Rows_DestroyedBuildings_HaveNothing()
    {
        FoundationSession session = Busy();
        foreach (string id in (string[])[Barracks, Sawmill, Workshop])
        {
            Fall(session: session, id: id);
        }

        Row(session: session, id: Barracks).Places.ShouldBe(expected: 0);
        Numbers(row: Row(session: session, id: Sawmill)).ShouldBe(expected: (2, 0, false, 0, 0));
        Row(session: session, id: Sawmill).Inside.ShouldBe(expected: 0);
        Empty(session: session, workers: 1);
    }

    /// <summary>A frame has no level yet, so its row reads like that of a destroyed building.</summary>
    [Fact]
    public void Rows_Frames_HaveNothing()
    {
        FoundationSession session = Camp();
        foreach ((string id, SiteKind _) in _buildings)
        {
            (SiteKind _, long x) = CampRepairTests.Locate(session: session, id: id);
            CampRepairTests.Seat(session: session, id: id, tier: 0, last: 0, order: CampOrderTests.OrderJson(
                    kind: SiteOrderKind.Construction, tier: 1, paid: 60, total: 40, done: 10),
                    body: CampRepairTests.Body(id: id, x: x, completed: false, living: true, health: 75,
                            maximum: 300));
        }

        Row(session: session, id: Barracks).Places.ShouldBe(expected: 0);
        Numbers(row: Row(session: session, id: Sawmill)).ShouldBe(expected: (0, 0, false, 0, 0));
        Empty(session: session, workers: 0);
    }

    /// <summary>
    /// The row of a level gives its places, its workers and the size of its store. A level in upgrade still has the
    /// numbers of the old one.
    /// </summary>
    [Theory]
    [InlineData(1, 10, 2, 20)]
    [InlineData(2, 20, 4, 40)]
    [InlineData(3, 30, 6, 60)]
    public void Rows_Levels_GiveTheirLimits(int tier, int places, int workers, int wood)
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: tier);
        _ = CampCrew.Building(session: session, kind: SiteKind.Barracks, tier: tier);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: tier);
        if (tier < 3)
        {
            foreach (string id in (string[])[Barracks, Sawmill])
            {
                (SiteKind _, long x) = CampRepairTests.Locate(session: session, id: id);
                CampRepairTests.Seat(session: session, id: id, tier: tier, last: tier, order: CampOrderTests.OrderJson(
                        kind: SiteOrderKind.Upgrade, tier: tier + 1, paid: 100, total: 60, done: 50),
                        body: CampRepairTests.Body(id: id, x: x, completed: true, living: true, health: 250,
                                maximum: 250));
            }
        }

        WorksRow sawmill = Row(session: session, id: Sawmill);
        (Row(session: session, id: Barracks).Places, sawmill.WorkerLimit, sawmill.WoodLimit).ShouldBe(expected: (
                places, workers, wood));
    }

    /// <summary>
    /// The wood in the stash of the row is what the master may still fetch: wood that it carries already is not
    /// counted, and it is not on the bench yet.
    /// </summary>
    [Fact]
    public void Row_WoodOnTheWay_IsNeitherInTheStashNorOnTheBench()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 0, queue: [Axe]);
        Row(session: session, id: Workshop).StashWood.ShouldBe(expected: 5);
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: Wood) == 5,
                limit: 3);
        WorksRow row = Row(session: session, id: Workshop);
        (row.StashWood, row.Wood, row.Working).ShouldBe(expected: (0, 0, false));
        CampHuntTests.Until(session: session, done: () => Bench(session: session).Wood == 5, limit: 3);
        row = Row(session: session, id: Workshop);
        (row.StashWood, row.Wood, row.Working).ShouldBe(expected: (0, 5, true));
    }

    /// <summary>
    /// A row says a reason only when it stops all people of the building. One that waits for its tool or that a player
    /// controls does not count, and one that can work takes the reason away. An alarm is a line of its own.
    /// </summary>
    [Fact]
    public void Waiting_IsSaidOnlyWhenAllPeopleAreStopped()
    {
        FoundationSession session = Camp();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        Waiting(session: session).ShouldBeNull(customMessage: "nobody has the job");
        CampCrew.Employ(session: session, role: "lumberjack", ids: [Second, Third]);
        Record(session: session, id: Second, kind: CampActivityKind.Sawing, target: Sawmill,
                stage: SawDuty.NoRoomStage);
        Waiting(session: session).ShouldBeNull(customMessage: "the other one can go");
        Record(session: session, id: Third, kind: CampActivityKind.WaitingForEquipment);
        Waiting(session: session).ShouldBe(expected: WorksWaiting.Room);
        Record(session: session, id: Third, kind: CampActivityKind.Fleeing);
        Waiting(session: session).ShouldBe(expected: WorksWaiting.Room, customMessage: "both are stopped");
        Record(session: session, id: Second, kind: CampActivityKind.Fleeing);
        Waiting(session: session).ShouldBe(expected: WorksWaiting.Danger);
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: Second).ShouldBeTrue();
        Waiting(session: session).ShouldBe(expected: WorksWaiting.Danger, customMessage: "only the free one counts");
        Alarm(session: session);
        Waiting(session: session).ShouldBeNull(customMessage: "the alarm");
    }

    /// <summary>
    /// A lumberjack behind an active portal has no way to the sawmill, and the row says that. The row never gives the
    /// reason of the night.
    /// </summary>
    [Fact]
    public void Waiting_PortalInTheWay_SaysThatThereIsNoWay()
    {
        FoundationSession session = Camp();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: 120_000);
        Record(session: session, id: Second, kind: CampActivityKind.Idle);
        Waiting(session: session).ShouldBe(expected: WorksWaiting.Route);
        session = Asleep();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        Record(session: session, id: Second, kind: CampActivityKind.Idle);
        Waiting(session: session).ShouldBeNull(customMessage: "the night");
    }

    /// <summary>
    /// In every state of the three buildings the check of a guest takes each row of the host, and the reader of the
    /// client gives the same fifteen values with the kind of the building. A building that is not built has its row
    /// too.
    /// </summary>
    [Fact]
    public void Rows_EveryState_AreTheSameOnTheClient()
    {
        FoundationSession session = Busy();
        Agree(session: session, count: 4, state: "all buildings work");
        Alarm(session: session);
        Agree(session: session, count: 4, state: "alarm");
        Fall(session: session, id: Sawmill);
        Fall(session: session, id: Workshop);
        Agree(session: session, count: 4, state: "destroyed");
        session = Asleep();
        Sleep(session: session, ids: [Second, Third, Fourth, Fifth, Sixth]);
        Agree(session: session, count: 4, state: "night");
        session = Camp();
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampCrew.Employ(session: session, role: "workshop-master", ids: Second);
        Record(session: session, id: Second, kind: CampActivityKind.Crafting, target: Workshop,
                stage: CraftDuty.NoRoomStage);
        Row(session: session, id: Workshop).Waiting.ShouldBe(expected: WorksWaiting.Room);
        Agree(session: session, count: 4, state: "no room");
    }

    private static readonly ImmutableArray<(string id, SiteKind kind)> _buildings =
            [(Barracks, SiteKind.Barracks), (Sawmill, SiteKind.Sawmill), (Workshop, SiteKind.Workshop)];

    /// <summary>
    /// A camp by day with a main building, a barracks and a sawmill of level 2 and a workshop. Two lumberjacks saw
    /// with 7 wood in the store. The master at the bench has done 10 of the 40 seconds of a hammer.
    /// </summary>
    private static FoundationSession Busy()
    {
        FoundationSession session = Sawing(tier: 2, ids: [Second, Third]);
        _ = CampCrew.Building(session: session, kind: SiteKind.Barracks, tier: 2);
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampReservesTests.Place(session: session, survivorId: Fourth, x: 6000, role: "workshop-master");
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Fourth).stage.ShouldBe(expected: CraftDuty.BenchStage);
        Store(session: session, wood: 7);
        Put(session: session, wood: 7, queue: [Hammer, Arrows, Hammer], work: 10_000,
                products: [(Arrows, 10), (Hammer, 1), (Arrows, 10)]);
        Moved(session: session, moves: 6);
        return session;
    }

    private static WorksWaiting? Waiting(FoundationSession session)
    {
        return Row(session: session, id: Sawmill).Waiting;
    }

    private static (int? workers, int? limit, bool? working, int? wood, int? store) Numbers(WorksRow row)
    {
        return (row.Workers, row.WorkerLimit, row.Working, row.Wood, row.WoodLimit);
    }

    /// <summary>The row of a workshop that does not stand: an empty bench, and 5 wood in the stash.</summary>
    private static void Empty(FoundationSession session, int workers)
    {
        WorksRow row = Row(session: session, id: Workshop);
        Numbers(row: row).ShouldBe(expected: (workers, 0, false, 0, 0));
        row.Queue.ShouldNotBeNull().ShouldBeEmpty();
        row.Products.ShouldNotBeNull().ShouldBeEmpty();
        (row.Progress, row.StashWood, row.Waiting).ShouldBe(expected: (0, 5, null));
    }

    /// <summary>Compares every row of the host with what a guest reads from the public world.</summary>
    private static void Agree(FoundationSession session, int count, string state)
    {
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        ImmutableArray<WorksRow> host = CampWorksRows.Rows(root: CampSafetyTests.Root(session: session));
        foreach (JsonElement row in world.GetProperty(propertyName: "Works").EnumerateArray())
        {
            Should.NotThrow(action: () => FoundationCampProtocol.ValidateRow(collection: "Works", row: row),
                    customMessage: state);
        }

        ImmutableArray<CampWorksRow> client = CampWorksReader.Read(world: world,
                items: session.Definitions.Items.Keys.ToImmutableHashSet(equalityComparer: StringComparer.Ordinal));
        client.Length.ShouldBe(expected: count, customMessage: state);
        host.Length.ShouldBe(expected: count, customMessage: state);
        foreach ((WorksRow sent, CampWorksRow read) in host.Zip(second: client))
        {
            string about = state + " " + sent.Id;
            read.Kind.ShouldBe(expected: _buildings.Where(predicate: row => CampSafetyTests.Same(left: row.id,
                    right: sent.Id)).Select(selector: row => row.kind).DefaultIfEmpty(defaultValue: SiteKind.Main)
                    .Single().ToString(), customMessage: about);
            (read.Id, read.Inside, read.Places, read.Alarm).ShouldBe(expected: (sent.Id, sent.Inside, sent.Places,
                    sent.Alarm), customMessage: about);
            (read.Workers, read.WorkerLimit, read.Working, read.Wood, read.WoodLimit).ShouldBe(expected: Numbers(
                    row: sent), customMessage: about);
            read.Queue.ShouldBe(expected: sent.Queue ?? [], customMessage: about);
            read.QueueMoves.ShouldBe(expected: sent.QueueMoves, customMessage: about);
            read.Products.ShouldBe(expected: sent.Products ?? [], customMessage: about);
            (read.Progress, read.StashWood, read.Waiting).ShouldBe(expected: (sent.Progress, sent.StashWood,
                    sent.Waiting?.ToString()), customMessage: about);
        }
    }
}
