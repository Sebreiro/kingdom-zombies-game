using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks how the wood of the sawmill comes to the stash in the evening (specification 17.9, Sawmill and Making room).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampSawmillCarryTests
{
    /// <summary>
    /// The carry starts exactly when 45 seconds of daylight are left. One millisecond earlier the lumberjack is still
    /// inside. The wood travels as real wood, and the begun one stays in the store.
    /// </summary>
    [Fact]
    public void Evening_StartsTheCarryFortyFiveSecondsBeforeNight()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Store(session: session, wood: 3, work: 500);
        (Inside(session: session, id: Second), Carried(session: session, id: Second, definition: Wood))
                .ShouldBe(expected: (Sawmill, 0));
        CampHuntTests.Stepped(session: session, elapsed: 1);
        (Inside(session: session, id: Second), Carried(session: session, id: Second, definition: Wood))
                .ShouldBe(expected: (null, 3));
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Delivering, RunWorld.StashId, 0));
        Stored(session: session).ShouldBe(expected: (0, 501));
    }

    /// <summary>
    /// A lumberjack carries five wood at most and comes again until the store is empty: twelve wood are three trips.
    /// </summary>
    [Fact]
    public void Carry_TwelveWood_AreThreeTrips()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Store(session: session, wood: 12);
        Loads(session: session, limit: 40, ids: Second).ShouldBe(expected: [5, 5, 2]);
        Stock(session: session, definition: Wood).ShouldBe(expected: 5 + 12);
    }

    /// <summary>In the evening a lumberjack without a place in the sawmill carries wood too.</summary>
    [Fact]
    public void Carry_LumberjackWithoutAPlace_Helps()
    {
        FoundationSession session = Sawing(tier: 1, ids: [Second, Third]);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Fourth);
        CampReservesTests.Place(session: session, survivorId: Fourth, x: 13_000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Inside(session: session, id: Fourth).ShouldBeNull();
        Store(session: session, wood: 20);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        foreach (string id in (string[])[Second, Third, Fourth])
        {
            Carried(session: session, id: id, definition: Wood).ShouldBe(expected: 5, customMessage: id);
        }

        Stored(session: session).wood.ShouldBe(expected: 5);
    }

    /// <summary>
    /// One whole day of two lumberjacks from the fire. The walk takes about five seconds, so each saws about 549 of
    /// the 555 seconds before the evening: together 1098 seconds, which is 18 wood of the 20 that the store holds and
    /// a begun one. Four trips of 5, 5, 5 and 3 bring them to the 5 wood in the stash.
    /// </summary>
    [Fact]
    public void FullDay_TwoLumberjacks_MakeEighteenWoodAndBringThemInFourTrips()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: [Second, Third]);
        CampHuntTests.Until(session: session, done: () => CampShelter.Inside(population: session.Population,
                buildingId: Sawmill) == 2, limit: 10);
        long start = CampSafetyTests.Root(session: session).ElapsedMilliseconds;
        start.ShouldBeInRange(from: 4000, to: 8000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Stored(session: session).ShouldBe(expected: (18, 2 * (Evening - 1 - start) - 18 * 60_000));
        Loads(session: session, limit: 20, ids: [Second, Third]).Order().ShouldBe(expected: [3, 5, 5, 5]);
        Stock(session: session, definition: Wood).ShouldBe(expected: 5 + 18);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Stored(session: session).wood.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A lumberjack whose pockets are full of loot makes room first: the loot goes to the stash, then the wood. Nothing
    /// is lost.
    /// </summary>
    [Fact]
    public void PocketsFullOfLoot_AreEmptiedAtTheStashFirst()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Store(session: session, wood: 6);
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        Stored(session: session).wood.ShouldBe(expected: 6);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Wood) == 5 + 6,
                limit: 40);
        Stock(session: session, definition: Scraps).ShouldBe(expected: 5 + 60);
    }

    /// <summary>
    /// A lumberjack without any pocket cannot take the wood and cannot make room. It waits outside at the sawmill, and
    /// the building says that there is no room. When a bag comes into the stash, it takes the bag and carries the wood.
    /// </summary>
    [Fact]
    public void NoRoomAtAll_WaitsUntilTheStashHasABag()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        string bare = Bare(session: session, role: "lumberjack");
        _ = CampCrew.Give(session: session, survivorId: bare, item: Axe);
        CampReservesTests.Place(session: session, survivorId: bare, x: 13_000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        Store(session: session, wood: 9);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: bare).ShouldBe(expected: (CampActivityKind.Sawing, Sawmill,
                    SawDuty.NoRoomStage));
            Inside(session: session, id: bare).ShouldBeNull();
            Row(session: session, id: Sawmill).Waiting.ShouldBe(expected: WorksWaiting.Room);
        }

        Stored(session: session).wood.ShouldBe(expected: 9);
        CampRolesTests.Stock(session: session, definition: "IT-23", quantity: 1);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Wood) == 5 + 9,
                limit: 38);
        session.Inventory.Equipped(survivorId: bare, slot: "backpack").ShouldNotBeNull();
        Row(session: session, id: Sawmill).Waiting.ShouldBeNull();
    }

    /// <summary>
    /// The lumberjack that waits without room looks to the sawmill, from both sides, and does not move for it. A
    /// hostile that comes too far away to frighten it, but so near to the sawmill that nobody may walk there, changes
    /// nothing for one that already waits: it keeps its record.
    /// </summary>
    [Theory]
    [InlineData(-2000, 1, false)]
    [InlineData(2000, -1, false)]
    [InlineData(-2000, 1, true)]
    public void NoRoomAtAll_LooksToTheSawmill(int offset, int side, bool hostile)
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        string bare = Bare(session: session, role: "lumberjack");
        _ = CampCrew.Give(session: session, survivorId: bare, item: Axe);
        long x = CampOrderTests.Structure(session: session, id: Sawmill).X;
        CampReservesTests.Place(session: session, survivorId: bare, x: x + offset);
        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        Store(session: session, wood: 9);
        CampReservesTests.Place(session: session, survivorId: bare, x: x + offset);
        session.Step(elapsedMilliseconds: 50);
        if (hostile)
        {
            CampSafetyTests.Threat(session: session, id: "zombie", x: x + offset + 12_500);
            RunPublication root = CampSafetyTests.Root(session: session);
            RunCampSafety.Permit(camp: root.Camp, world: root.World, fromX: x + offset, toX: x)
                    .ShouldBe(expected: SiteWaiting.Danger);
        }

        for (int step = 0; step < 3; step++)
        {
            CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Survivor(root: root, id: bare)
                    ["Facing"] = -side);
            session.Step(elapsedMilliseconds: 50);
            Doing(session: session, id: bare).ShouldBe(expected: (CampActivityKind.Sawing, Sawmill,
                    SawDuty.NoRoomStage));
            CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: bare).Facing
                    .ShouldBe(expected: side);
            CampSafetyTests.Position(session: session, id: bare).ShouldBe(expected: x + offset);
        }
    }

    /// <summary>
    /// While the way to the stash is not safe, the wood stays in the sawmill and the building says why. Then the
    /// lumberjack brings it.
    /// </summary>
    [Fact]
    public void WayToTheStashIsNotSafe_WoodStaysInTheSawmill()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Store(session: session, wood: 4);
        CloseTheWay(session: session, ids: [Third, Fourth, Fifth, Sixth]);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            Stored(session: session).wood.ShouldBe(expected: 4);
            Carried(session: session, id: Second, definition: Wood).ShouldBe(expected: 0);
            Row(session: session, id: Sawmill).Waiting.ShouldBe(expected: WorksWaiting.Danger);
        }

        Leave(session: session, hostile: "zombie");
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Wood) == 5 + 4,
                limit: 10);
    }

    /// <summary>
    /// A zombie stands at the sawmill when the evening starts. The lumberjack stays inside, unseen and unharmed, and
    /// the saw goes on until night. When the zombie leaves in the evening, the wood goes to the stash. When it leaves
    /// at night, the lumberjack goes to bed and the wood stays.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evening_ZombieAtTheSawmill_TheCrewStaysInsideUntilItIsGone(bool night)
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1000);
        Store(session: session, wood: 3);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 14_000);
        CampSafetyTests.StepTo(session: session, elapsed: night ? Dusk + 5000 : Evening + 5000);
        (Inside(session: session, id: Second), Doing(session: session, id: Second)).ShouldBe(expected: (Sawmill,
                (CampActivityKind.Sawing, Sawmill, 1)));
        Row(session: session, id: Sawmill).Working.ShouldBe(expected: !night);
        SurvivorsMeleeTests.Survivor(session: session, id: Second).Health.ShouldBe(expected: 100);
        int wood = Stored(session: session).wood;
        wood.ShouldBe(expected: 3);
        session.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
        Leave(session: session, hostile: "zombie");
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: Second).ShouldBeNull();
        if (night)
        {
            Sleep(session: session, ids: Second);
            Inside(session: session, id: Second).ShouldBe(expected: Main);
            Stored(session: session).wood.ShouldBe(expected: wood);
            return;
        }

        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Wood) == 5 + wood,
                limit: 15);
    }

    /// <summary>
    /// A full store stops the saw, and by day the crew waits for the evening. When a zombie then keeps the crew inside,
    /// the sawmill says that danger is the reason, because nobody carries the wood.
    /// </summary>
    [Fact]
    public void Evening_FullStoreAndAZombie_TheSawmillNamesTheDanger()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 2000);
        Store(session: session, wood: 20);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 14_000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1000);
        (Row(session: session, id: Sawmill).Working, Row(session: session, id: Sawmill).Waiting).ShouldBe(
                expected: (false, null));
        CampSafetyTests.StepTo(session: session, elapsed: Evening + 2000);
        Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
        (Row(session: session, id: Sawmill).Working, Row(session: session, id: Sawmill).Waiting).ShouldBe(
                expected: (false, WorksWaiting.Danger));
        Leave(session: session, hostile: "zombie");
        CampHuntTests.Stepped(session: session);
        Row(session: session, id: Sawmill).Waiting.ShouldBeNull();
        Carried(session: session, id: Second, definition: Wood).ShouldBe(expected: 5);
    }

    /// <summary>
    /// The bell brings out a crew that a zombie keeps inside after the evening, and the crew fights.
    /// </summary>
    [Fact]
    public void Evening_BellWhileTheCrewIsHeld_ItComesOut()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1000);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 14_000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening + 2000);
        Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: Second).ShouldBeNull();
        Doing(session: session, id: Second).kind.ShouldBeOneOf(expected: [CampActivityKind.Defending,
            CampActivityKind.Mustering]);
    }

    /// <summary>
    /// Nightfall ends the carry. The wood that a lumberjack has in its pockets still goes to the stash. The rest stays
    /// in the store with the begun one, and nobody takes it in the night or in the morning.
    /// </summary>
    [Fact]
    public void Nightfall_LeftOverWoodStaysInTheStore()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 2000);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: 13_000);
        Store(session: session, wood: 12, work: 500);
        CampHuntTests.Stepped(session: session);
        Carried(session: session, id: Second, definition: Wood).ShouldBe(expected: 5);
        CampHuntTests.Stepped(session: session);
        Sleep(session: session, ids: Second);
        Stock(session: session, definition: Wood).ShouldBe(expected: 5 + 5);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        Stored(session: session).ShouldBe(expected: (7, 500));
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 10);
        Stored(session: session).ShouldBe(expected: (7, 500));
        Stock(session: session, definition: Wood).ShouldBe(expected: 5 + 5);
    }

    /// <summary>
    /// When not all goods fit into the pack, the largest amount that fits is taken, and the goods list exactly the new
    /// items.
    /// </summary>
    [Fact]
    public void Place_MoreThanFits_TakesTheLargestAmount()
    {
        FoundationSession session = Yard();
        CampBundle bundle = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        (RunInventory inventory, ImmutableArray<long> cargo, int placed) = StoreCarry.Place(bundle: bundle,
                definitions: session.Definitions, survivorId: Second, definitionId: Wood, quantity: 40, cargo: []);
        placed.ShouldBeInRange(from: 1, to: 39);
        StoreCarry.Fitting(bundle: bundle, definitions: session.Definitions, survivorId: Second, definitionId: Wood,
                quantity: placed + 1, cargo: []).ShouldBeNull();
        InventoryItem[] wood = [.. inventory.CarriedBy(survivorId: Second).Where(predicate: item =>
                CampSafetyTests.Same(left: item.DefinitionId, right: Wood)).OrderBy(keySelector: item => item.Id)];
        wood.Sum(selector: item => item.Quantity).ShouldBe(expected: placed);
        cargo.ShouldBe(expected: wood.Select(selector: item => item.Id));
    }

    /// <summary>
    /// Goes on until the store is empty and everybody put the wood down, and lists the size of every load. A
    /// lumberjack with wood is on its way with a record of its own kind.
    /// </summary>
    private static List<int> Loads(FoundationSession session, int limit, params string[] ids)
    {
        List<int> loads = [];
        Dictionary<string, int> before = ids.ToDictionary(keySelector: id => id, elementSelector: _ => 0,
                comparer: StringComparer.Ordinal);
        CampHuntTests.Until(session: session, done: () =>
        {
            foreach (string id in ids)
            {
                int wood = Carried(session: session, id: id, definition: Wood);
                if (wood > before[id])
                {
                    loads.Add(item: wood);
                }

                if (wood > 0)
                {
                    Doing(session: session, id: id).kind.ShouldBe(expected: CampActivityKind.Delivering);
                }

                before[id] = wood;
            }

            return loads.Count > 0 && Stored(session: session).wood == 0 && before.Values.Sum() == 0;
        }, limit: limit);
        return loads;
    }
}
