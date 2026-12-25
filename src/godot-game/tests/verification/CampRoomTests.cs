using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what a survivor with a full pack brings to the stash, what it never gives away, and who makes room for what
/// (specification 17.9, Making room).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampRoomTests
{
    /// <summary>
    /// The spare things leave in three groups: first loot, broken things and spare clothes, then spare weapons, arrows
    /// and armor, then the food above the reserve of three. The hammer of a worker, its best weapon, its worn helmet
    /// and the reserve are in no group.
    /// </summary>
    [Fact]
    public void Spares_LeaveInThreeGroups()
    {
        FoundationSession session = Packed(role: "worker");
        CampCrew.Workers(session: session, ids: Second);
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "headwear", definitionId: "IT-18");
        _ = Carry(session: session, definition: "IT-06");
        long scraps = Carry(session: session, definition: Scraps, quantity: 5);
        long broken = Carry(session: session, definition: "IT-03");
        CampEquipmentTests.Condition(session: session, itemId: broken, condition: 0);
        long knife = Carry(session: session, definition: "IT-03");
        long arrows = Carry(session: session, definition: Arrows, quantity: 10);
        long helmet = Carry(session: session, definition: "IT-18");
        _ = Carry(session: session, definition: "IT-08", quantity: 5);
        long fruit = Carry(session: session, definition: "IT-10", quantity: 2);
        long shirt = Carry(session: session, definition: "IT-11");
        Spares(session: session).ShouldBe(expected: [[scraps, broken, shirt], [knife, arrows, helmet], [fruit]]);
    }

    /// <summary>
    /// A bow that is the best weapon stays with the arrows it needs. Only the arrows above twenty are spare.
    /// </summary>
    [Fact]
    public void BestWeapon_IsABow_KeepsItsArrows()
    {
        FoundationSession session = Packed(role: "unassigned");
        _ = Carry(session: session, definition: Bow);
        long first = Carry(session: session, definition: Arrows, quantity: 40);
        InventoryItem[] stacks = [.. session.Inventory.CarriedBy(survivorId: Second).Where(predicate: item =>
                CampSafetyTests.Same(left: item.DefinitionId, right: Arrows)).OrderBy(keySelector: item => item.Id)];
        stacks.Select(selector: item => (item.Id, item.Quantity)).ShouldBe(expected: [(first, 30), (first + 1, 10)]);
        Spares(session: session).ShouldBe(expected: [[], [first + 1], []]);
    }

    /// <summary>
    /// Spare clothes go to the stash together with the loot in them. With something needed inside they stay, and a bag
    /// that gives more room than it takes always stays.
    /// </summary>
    [Fact]
    public void SpareClothes_LeaveWithTheirContentUnlessItIsNeeded()
    {
        FoundationSession session = Packed(role: "unassigned");
        long shirt = Carry(session: session, definition: "IT-11");
        _ = Carry(session: session, definition: "IT-22");
        long scraps = CampEquipmentTests.Into(session: session, containerId: shirt, definitionId: Scraps, x: 0, y: 0);
        Spares(session: session)[0].ShouldBe(expected: [shirt, scraps]);
        _ = CampEquipmentTests.Into(session: session, containerId: shirt, definitionId: "IT-08", x: 1, y: 0);
        Spares(session: session).ShouldBe(expected: [[scraps], [], []]);
    }

    /// <summary>
    /// For goods that need a free hand a worker can put its knife away, but never its hammer.
    /// </summary>
    [Fact]
    public void FreeHand_IsNeverTheHandWithTheTool()
    {
        FoundationSession session = Yard();
        CampCrew.Workers(session: session, ids: Second);
        string free = session.Inventory.Equipped(survivorId: Second, slot: "left-hand") is null ? "left-hand"
                : "right-hand";
        long knife = CampReservesTests.Wear(session: session, survivorId: Second, slot: free, definitionId: "IT-03");
        PackSpares.Held(inventory: session.Inventory, definitions: session.Definitions,
                survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second), cargo: [])
                .ShouldBe(expected: [knife]);
    }

    /// <summary>
    /// With full pockets a survivor without a job and a worker bring their own loot to the stash to make room for new
    /// loot.
    /// </summary>
    [Theory]
    [InlineData("unassigned")]
    [InlineData("worker")]
    public void Loot_UnemployedAndWorkers_MakeRoom(string role)
    {
        FoundationSession session = FullBesideLoot(role: role);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Scraps) == 5 + 60,
                limit: 6);
    }

    /// <summary>
    /// Of all jobs only the unemployed and the workers make room for loot. This asks the hauling alone with the same
    /// survivor in every job, because a gatherer and a hunter also empty their pockets for their own work
    /// (<see cref="CampForagingTests.Trip_FullPockets_AreEmptiedFirst"/>).
    /// </summary>
    [Fact]
    public void Loot_EveryJob_OnlyTheUnemployedAndWorkersMakeRoom()
    {
        FoundationSession session = FullBesideLoot(role: "unassigned");
        CampActivity activity = CampReservesTests.Activity(session: session, survivorId: Second);
        string[] makers = [.. session.Definitions.Camp.Jobs.Roles.Select(selector: job => job.Id).Where(
                predicate: job => HaulDuty.Decide(context: CampHuntTests.Context(session: session),
                        survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second) with { Role = job },
                        activity: activity) is { Activity: { Kind: CampActivityKind.Hauling, Stage: RoomWalk.Stage,
                            TargetId: RunWorld.StashId } })];
        makers.ShouldBe(expected: ["unassigned", "worker"]);
    }

    /// <summary>
    /// The other jobs make no room for loot, also when they have nothing else to do: they leave it where it is.
    /// </summary>
    [Theory]
    [InlineData("lumberjack")]
    [InlineData("workshop-master")]
    [InlineData("melee-warrior")]
    public void Loot_OtherJobs_MakeNoRoom(string role)
    {
        FoundationSession session = FullBesideLoot(role: role);
        for (int step = 0; step < 10; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).kind.ShouldNotBe(expected: CampActivityKind.Hauling);
            Carried(session: session, id: Second, definition: Scraps).ShouldBe(expected: 60);
        }
    }

    /// <summary>
    /// A hungry guard with full pockets leaves its post, brings its loot to the stash and gets something to eat there.
    /// </summary>
    [Fact]
    public void Food_GuardLeavesItsPostToMakeRoom()
    {
        FoundationSession session = Yard();
        Guard(session: session, id: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: -10_000);
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        CampRolesTests.Stock(session: session, definition: "IT-08", quantity: 10);
        CampReservesTests.Exhaust(session: session, survivorId: Second, health: 50, stamina: 100);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: "IT-08") < 10,
                limit: 10);
        Stock(session: session, definition: Scraps).ShouldBe(expected: 5 + 60);
    }

    /// <summary>
    /// Nobody walks to the stash for food that does not fit: a hungry survivor without any pocket stays where it works
    /// or waits. The bags in the stash do not help it, because it has no job.
    /// </summary>
    [Fact]
    public void Food_ThatCannotFit_IsNoReasonToWalk()
    {
        FoundationSession session = Yard();
        string bare = Bare(session: session, role: "unassigned");
        CampRolesTests.Stock(session: session, definition: "IT-08", quantity: 10);
        CampRolesTests.Stock(session: session, definition: "IT-23", quantity: 1);
        CampReservesTests.Exhaust(session: session, survivorId: bare, health: 50, stamina: 100);
        for (int step = 0; step < 10; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: bare).kind.ShouldBeOneOf(expected: [CampActivityKind.Idle,
                CampActivityKind.Returning]);
        }

        session.Inventory.CarriedBy(survivorId: bare).ShouldBeEmpty();
        Stock(session: session, definition: "IT-23").ShouldBe(expected: 1);
    }

    /// <summary>
    /// While the way to the stash is not safe, the plan says that the way is closed and gives no walk. After that the
    /// same survivor walks.
    /// </summary>
    [Fact]
    public void WayToTheStashIsNotSafe_NobodyWalks()
    {
        FoundationSession session = Yard();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        CloseTheWay(session: session, ids: [Second, Third, Fourth, Fifth, Sixth]);
        RoomPlan closed = ForWood(session: session);
        (closed.Closed, closed.Fits, closed.Walk).ShouldBe(expected: (true, false, null));
        Leave(session: session, hostile: "zombie");
        RoomPlan open = ForWood(session: session);
        (open.Closed, open.Fits).ShouldBe(expected: (false, false));
        open.Walk.ShouldNotBeNull().Activity.TargetId.ShouldBe(expected: RunWorld.StashId);
    }

    /// <summary>The yard with survivor-02 in this job, who wears an empty backpack.</summary>
    private static FoundationSession Packed(string role)
    {
        FoundationSession session = Yard();
        CampReservesTests.Place(session: session, survivorId: Second, x: 6000, role: role);
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "backpack", definitionId: "IT-24");
        return session;
    }

    private static long Carry(FoundationSession session, string definition, int quantity = 1)
    {
        return CampReservesTests.Carry(session: session, survivorId: Second, definitionId: definition,
                quantity: quantity);
    }

    /// <summary>Lists the three groups of the things that survivor-02 can give away.</summary>
    private static long[][] Spares(FoundationSession session)
    {
        return [.. PackSpares.Of(inventory: session.Inventory, definitions: session.Definitions,
                survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second), cargo: [])
                .Select(selector: group => group.ToArray())];
    }

    /// <summary>
    /// The yard with survivor-02 in this job and its tool, with its pockets full of scraps, beside a pile of money.
    /// </summary>
    private static FoundationSession FullBesideLoot(string role)
    {
        FoundationSession session = Yard();
        if (role is "melee-warrior")
        {
            Guard(session: session, id: Second);
        }
        else
        {
            CampCrew.Employ(session: session, role: role, ids: Second);
        }

        CampReservesTests.Place(session: session, survivorId: Second, x: 6000);
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        _ = CampHaulTests.Pile(session: session, pileId: "loot", x: 8000, items: [("IT-01", 5)]);
        return session;
    }

    /// <summary>Asks how survivor-02 can make room for five wood.</summary>
    private static RoomPlan ForWood(FoundationSession session)
    {
        return PackRoom.Plan(context: CampHuntTests.Context(session: session), survivor: SurvivorsMeleeTests.Survivor(
                session: session, id: Second), activity: CampReservesTests.Activity(session: session,
                        survivorId: Second), goods: "wood", fits: inventory => StoreCarry.Fitting(
                                bundle: RunCampPolicy.Of(root: CampSafetyTests.Root(session: session)).WithInventory(
                                        inventory: inventory), definitions: session.Definitions, survivorId: Second,
                                definitionId: Wood, quantity: 5, cargo: []) is not null);
    }
}
