using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the hammer and the axe as weapons and as tools in a hand (specification 17.9, Items and Jobs).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampToolTests
{
    /// <summary>
    /// Both tools strike with their own attack row, and a hit takes one point of condition. A swing that hits nobody
    /// takes none. The stamina of a swing is the one of the row.
    /// </summary>
    [Theory]
    [InlineData("IT-25", 14, 5, 150)]
    [InlineData("IT-26", 22, 8, 180)]
    public void Tool_InAFight_StrikesWithItsOwnRowAndWearsOnAHit(string tool, int damage, int stamina, int condition)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem held = SurvivorsMeleeTests.Equip(session: session, id: tool, slot: "right-hand");
        CombatOutcome missed = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1);
        (missed.Status, missed.Hits.IsDefaultOrEmpty).ShouldBe(expected: (CombatStatus.Accepted, true));
        session.Inventory.Find(itemId: held.Id).ShouldNotBeNull().Condition.ShouldBe(expected: condition);
        FoundationSession second = SurvivorsMeleeTests.Start();
        held = SurvivorsMeleeTests.Equip(session: second, id: tool, slot: "right-hand");
        SurvivorsMeleeTests.Enemy(session: second, id: "zombie", x: -7500);
        CombatOutcome strike = second.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1);
        strike.Hits.Single().Damage.ShouldBe(expected: damage);
        SurvivorsMeleeTests.Survivor(session: second, id: "zombie").Health.ShouldBe(expected: 100 - damage);
        SurvivorsMeleeTests.Survivor(session: second).Stamina.ShouldBe(expected: 100 - stamina);
        second.Inventory.Find(itemId: held.Id).ShouldNotBeNull().Condition.ShouldBe(expected: condition - 1);
    }

    /// <summary>
    /// A melee warrior without a weapon takes an axe from the stash when nothing better lies there. A hammer is no
    /// weapon for it: with only hammers it waits for its equipment.
    /// </summary>
    [Fact]
    public void MeleeWarrior_WithToolsInTheStash_TakesAnAxeAndNeverAHammer()
    {
        FoundationSession session = Warrior();
        CampRolesTests.Withdraw(session: session, definitions: ["IT-26"]);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            Hands(session: session, id: Second).ShouldBeEmpty();
            CampRolesTests.ExpectWaiting(session: session, id: Second);
        }

        Stock(session: session, definition: "IT-25").ShouldBeGreaterThan(expected: 0);
        CampRolesTests.Stock(session: session, definition: "IT-26", quantity: 1);
        CampHuntTests.Until(session: session, done: () => Hands(session: session, id: Second).Length > 0, limit: 10);
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-26"]);
    }

    /// <summary>
    /// The tool goes into the hand that can spare its thing best, and what it takes the place of goes to the stash.
    /// A bow cannot stay beside a tool. A second visit changes nothing, so a worker never fetches without end. A
    /// question mark is a broken item.
    /// </summary>
    [Theory]
    [InlineData("", "", "IT-25", "")]
    [InlineData("IT-07", "", "IT-25", "")]
    [InlineData("", "IT-07", "", "IT-25")]
    [InlineData("IT-02", "IT-07", "IT-02", "IT-25")]
    [InlineData("IT-07", "IT-02", "IT-25", "IT-02")]
    [InlineData("IT-25?", "", "IT-25", "")]
    [InlineData("", "IT-25?", "", "IT-25")]
    [InlineData("IT-04", "IT-25?", "IT-04", "IT-25")]
    [InlineData("IT-04", "", "IT-04", "IT-25")]
    [InlineData("IT-04", "IT-03", "IT-25", "IT-03")]
    [InlineData("IT-04", "IT-02", "IT-04", "IT-25")]
    public void Hammer_ForAWorker_GoesIntoTheHandThatCanSpareItsThing(string left, string right, string leftAfter,
            string rightAfter)
    {
        FoundationSession session = Camp();
        CampRolesTests.NoUpgrades(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX, role: "worker");
        Hold(session: session, slot: "left-hand", item: left);
        Hold(session: session, slot: "right-hand", item: right);
        CampBundle bundle = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        RunInventory after = Fetched(session: session, bundle: bundle);
        (Held(inventory: after, slot: "left-hand"), Held(inventory: after, slot: "right-hand")).ShouldBe(
                expected: (leftAfter, rightAfter));
        after.Items.Sum(selector: item => item.Quantity).ShouldBe(
                expected: bundle.Inventory.Items.Sum(selector: item => item.Quantity));
        Fetched(session: session, bundle: bundle.WithInventory(inventory: after)).ShouldBeSameAs(expected: after);
    }

    /// <summary>
    /// A worker that gets another job brings its hammer to the stash, and so does a worker that gets no job. The
    /// unemployed takes nothing in its place.
    /// </summary>
    [Theory]
    [InlineData("unassigned", 0)]
    [InlineData("gatherer", 8)]
    public void Worker_GetsAnotherJob_BringsTheHammerBack(string role, int price)
    {
        FoundationSession session = Camp();
        int hammers = Stock(session: session, definition: "IT-25");
        CampCrew.Workers(session: session, ids: Second);
        Stock(session: session, definition: "IT-25").ShouldBe(expected: hammers - 1);
        CampReservesTests.Place(session: session, survivorId: Second, x: 9000);
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: role, price: price).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-25"]);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: "IT-25") == hammers,
                limit: 15);
        Hands(session: session, id: Second).ShouldBeEmpty();
    }

    /// <summary>
    /// A change of gear that the stash refuses is tried once in 20 seconds and not on every step. A missing tool does
    /// not wait for this time: it is fetched at once.
    /// </summary>
    [Fact]
    public void Equipment_RefusedAtTheStash_IsTriedOnceIn20Seconds()
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX, role: "gatherer");
        Hold(session: session, slot: "left-hand", item: "IT-03?");
        CampBundle refusing = Refusing(session: session);
        CampPolicyOutcome tried = Asked(session: session, bundle: refusing, now: 1000, decidedAt: null)
                .ShouldNotBeNull();
        (tried.Activity.Kind, tried.Activity.DecidedAt).ShouldBe(expected: (CampActivityKind.Idle, 1000L));
        tried.Candidate.Inventory.ShouldBeSameAs(expected: refusing.Inventory);
        Asked(session: session, bundle: refusing, now: 20_999, decidedAt: 1000).ShouldBeNull();
        Asked(session: session, bundle: refusing, now: 21_000, decidedAt: 1000).ShouldNotBeNull();
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX, role: "worker");
        CampBundle stocked = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        CampPolicyOutcome fetched = Asked(session: session, bundle: stocked, now: 2000, decidedAt: 1000)
                .ShouldNotBeNull();
        fetched.Activity.Kind.ShouldBe(expected: CampActivityKind.CollectingEquipment);
    }

    /// <summary>Asks survivor-02, idle since its last decision, whether it changes its gear now.</summary>
    private static CampPolicyOutcome? Asked(FoundationSession session, CampBundle bundle, long now, long? decidedAt)
    {
        var interval = new CampInterval(previous: now - 1000, now: now, definitions: session.Definitions);
        var idle = new CampActivity(survivorId: Second, kind: CampActivityKind.Idle, targetId: null, stage: 0,
                reason: null, cargo: [], decidedAt: decidedAt);
        return UpkeepDuty.Equipment(context: new CampPolicyContext(candidate: bundle, interval: interval,
                night: false, nightfallAt: null), survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second),
                activity: idle);
    }

    /// <summary>
    /// Starts a camp in which survivor-02 is a melee warrior with empty hands at the stash. The stash holds tools and
    /// no other melee weapon.
    /// </summary>
    private static FoundationSession Warrior()
    {
        FoundationSession session = Camp();
        CampRolesTests.NoUpgrades(session: session);
        CampRolesTests.Withdraw(session: session, definitions: ["IT-03", "IT-04", "IT-05", "IT-06"]);
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX, role: "melee-warrior");
        return session;
    }

    private static void Hold(FoundationSession session, string slot, string item)
    {
        if (item.Length > 0)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: item.TrimEnd(trimChar: '?'), slot: slot, owner: Second,
                    condition: item.EndsWith(value: '?') ? 0 : null);
        }
    }

    private static RunInventory Fetched(FoundationSession session, CampBundle bundle)
    {
        return CampEquipmentTransfers.Fetch(inventory: bundle.Inventory, definitions: session.Definitions,
                population: bundle.Population, survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second),
                cargo: [], atStash: true);
    }

    private static string Held(RunInventory inventory, string slot)
    {
        return inventory.Equipped(survivorId: Second, slot: slot)?.DefinitionId ?? string.Empty;
    }
}
