using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a guard leaves its post for the stash when the stash has something for it (specification 7.2), that it
/// comes back, and that it never walks for nothing. The stash stands at its real place, out of the reach of every post.
/// </summary>
[Trait("Tier", "1")]
public sealed class GuardErrandTests
{
    /// <summary>
    /// A guard fetches better gear, an archer with less than half of its reserve fetches arrows, and a guard without
    /// food fetches some, at the edge of the refuge and behind a wall. It walks once, comes back to its post and stays.
    /// </summary>
    [Theory]
    [InlineData("gear", false)]
    [InlineData("gear", true)]
    [InlineData("arrows", false)]
    [InlineData("arrows", true)]
    [InlineData("food", false)]
    [InlineData("food", true)]
    public void Errand_SomethingInTheStash_IsFetchedOnce(string kind, bool wall)
    {
        FoundationSession session = Posted(wall: wall, stash: kind switch
        {
            "gear" => Stack(id: Bat, quantity: 1),
            "arrows" => Stack(id: Arrow, quantity: 30, count: 4),
            _ => Stack(id: Berries, quantity: 5),
        });
        Guard(session: session, id: First, arrows: kind is "arrows" ? 29 : null, food: kind is not "food");
        Leaves(session: session, seconds: 1).ShouldBe(expected: [First]);
        Leaves(session: session, seconds: 120).ShouldBeEmpty();
        AtPost(session: session, id: First).ShouldBeTrue();
        CampReservesTests.Activity(session: session, survivorId: First).Kind.ShouldBe(
                expected: CampActivityKind.Guarding);
        (Holds(session: session, id: First, definition: Bat), Units(session: session, id: First, definition: Arrow),
                Units(session: session, id: First, definition: Berries)).ShouldBe(expected: kind switch
                {
                    "gear" => (true, 0, 3),
                    "arrows" => (false, 60, 3),
                    _ => (false, 0, 3),
                });
    }

    /// <summary>
    /// A guard does not leave for something that it would not take: worse gear, arrows while it has half of its
    /// reserve, food while it has one item, armor that makes it overloaded, or food without room for it.
    /// </summary>
    [Theory]
    [InlineData("worse gear")]
    [InlineData("half of the arrows")]
    [InlineData("last food")]
    [InlineData("heavy armor")]
    [InlineData("no room for food")]
    public void Errand_NothingToTake_KeepsThePost(string kind)
    {
        bool archer = kind.Contains(value: "arrows", comparisonType: StringComparison.Ordinal);
        FoundationSession session = Posted(wall: false, stash: kind switch
        {
            "worse gear" => Stack(id: "IT-03", quantity: 1),
            "heavy armor" => Stack(id: CampEquipmentTests.Plated, quantity: 1),
            _ => archer ? Stack(id: Arrow, quantity: 30, count: 2) : Stack(id: Berries, quantity: 5),
        });
        Guard(session: session, id: First, arrows: archer ? 30 : null,
                food: kind is not ("last food" or "no room for food"));
        if (kind is "last food")
        {
            _ = CampReservesTests.Carry(session: session, survivorId: First, definitionId: Berries, quantity: 1);
        }
        else if (kind is "heavy armor" or "no room for food")
        {
            Fill(session: session, id: First, heavy: kind is "heavy armor");
        }

        Leaves(session: session, seconds: 90).ShouldBeEmpty();
        CampReservesTests.Survivor(session: session, id: First).PositionSubunitsExact.ShouldBe(
                expected: CampRolesTests.LeftRefuge);
    }

    /// <summary>
    /// A stash with fewer arrows than half of the reserve gives them all. The archer still has less than half then, but
    /// it goes again only when somebody puts more in.
    /// </summary>
    [Fact]
    public void Errand_FewArrows_AreFetchedOnce()
    {
        FoundationSession session = Posted(wall: false, stash: Stack(id: Arrow, quantity: 10));
        Guard(session: session, id: First, arrows: 5, food: true);
        Leaves(session: session, seconds: 90).ShouldBe(expected: [First]);
        Units(session: session, id: First, definition: Arrow).ShouldBe(expected: 15);
        AtPost(session: session, id: First).ShouldBeTrue();
        CampRolesTests.Stock(session: session, definition: Arrow, quantity: 4);
        Leaves(session: session, seconds: 90).ShouldBe(expected: [First]);
        Units(session: session, id: First, definition: Arrow).ShouldBe(expected: 19);
    }

    /// <summary>
    /// Two guards of a side want the same bat. Only the first one goes, and the second one never leaves for it. The
    /// first one takes two bats when it can, one for each hand. With a third bat the second guard goes when the first
    /// one is back at its post, so one of them is always there. The guard of the other side does not wait for them.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Errand_TwoGuardsOfASide_GoOneAfterTheOther(int bats)
    {
        FoundationSession session = Posted(wall: true, stash: Stack(id: Bat, quantity: 1, count: bats));
        Guard(session: session, id: First, arrows: null, food: true);
        Guard(session: session, id: Second, arrows: null, food: true);
        WarriorAllocationTests.Rows(session: session, sides: [(First, SiteSide.Left), (Second, SiteSide.Left)]);
        List<string> left = [];
        for (int step = 0; step < 240; step++)
        {
            left.AddRange(collection: Leaves(session: session, seconds: 0.25));
            (AtPost(session: session, id: First) || AtPost(session: session, id: Second)).ShouldBeTrue();
        }

        left.ShouldBe(expected: bats == 1 ? [First] : [First, Second]);
        (Holds(session: session, id: First, definition: Bat), Holds(session: session, id: Second, definition: Bat))
                .ShouldBe(expected: (true, bats == 3));
        FoundationSession sides = Posted(wall: false, stash: Stack(id: Bat, quantity: 1, count: 2));
        Guard(session: sides, id: First, arrows: null, food: true);
        Guard(session: sides, id: Second, arrows: null, food: true, x: CampRolesTests.RightRefuge);
        Leaves(session: sides, seconds: 0.5).ShouldBe(expected: [First]);
        Leaves(session: sides, seconds: 0.25).ShouldBe(expected: [Second]);
    }

    /// <summary>
    /// A guard carries something better than what it wears, but has no free cell for the old item, so it cannot change
    /// at its post. It goes to the stash and changes there. An archer comes back first and then goes for its arrows.
    /// With free cells a guard changes at its post and goes only for the rest.
    /// </summary>
    [Theory]
    [InlineData("bat", true)]
    [InlineData("bat", false)]
    [InlineData("bow", true)]
    [InlineData("bow", false)]
    [InlineData("pack", true)]
    public void Errand_CarriedGearThatOnlyFitsAtTheStash_IsPutOnThere(string kind, bool full)
    {
        bool melee = kind is "bat";
        FoundationSession session = Posted(wall: false, stash: melee
                ? Stack(id: CampEquipmentTests.Helmet, quantity: 1) : Stack(id: Arrow, quantity: 30, count: 4));
        Guard(session: session, id: First, arrows: melee ? null : 5, food: true);
        long pack = CampReservesTests.Wear(session: session, survivorId: First, slot: "backpack",
                definitionId: kind is "pack" ? CampEquipmentTests.Small : CampEquipmentTests.Field);
        if (kind is "bow")
        {
            session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Select(
                    selector: item => item.DefinitionId is CampReservesTests.Bow ? item with { Condition = 5 }
                            : item)])).ShouldBeTrue();
        }

        long better = CampEquipmentTests.Into(session: session, containerId: pack, definitionId: kind switch
        {
            "bat" => Bat,
            "bow" => CampReservesTests.Bow,
            _ => CampEquipmentTests.Field,
        }, x: 0, y: 0);
        if (full && kind is not "pack")
        {
            Fill(session: session, id: First, heavy: false);
        }

        Leaves(session: session, seconds: 1).ShouldBe(expected: full ? [First] : []);
        Leaves(session: session, seconds: 60).ShouldBe(expected: full && melee ? [] : [First]);
        AtPost(session: session, id: First).ShouldBeTrue();
        session.Inventory.Find(itemId: better).ShouldNotBeNull().Location.ShouldBeOfType<Equipment>()
                .SurvivorId.ShouldBe(expected: First);
        Units(session: session, id: First, definition: melee ? CampEquipmentTests.Helmet : Arrow).ShouldBe(
                expected: melee ? 1 : 60);
        Leaves(session: session, seconds: 60).ShouldBeEmpty();
    }

    /// <summary>
    /// A guard may not leave its post while a zombie attacks its side or while another guard of the side is away. It
    /// still puts on the better weapon that it carries, at once and where it stands.
    /// </summary>
    [Theory]
    [InlineData("attack")]
    [InlineData("mate away")]
    public void Errand_GuardThatMayNotLeave_PutsOnCarriedGearAtThePost(string kind)
    {
        FoundationSession session = Posted(wall: true, stash: Stack(id: Berries, quantity: 9));
        Guard(session: session, id: First, arrows: null, food: true);
        long pack = CampReservesTests.Wear(session: session, survivorId: First, slot: "backpack",
                definitionId: CampEquipmentTests.Field);
        bool attack = kind is "attack";
        if (attack)
        {
            WarriorHaulTests.Explore(session: session);
            _ = WarriorHaulTests.Attacker(session: session, x: -90_000);
        }
        else
        {
            Guard(session: session, id: Second, arrows: null, food: false);
            WarriorAllocationTests.Rows(session: session, sides: [(First, SiteSide.Left), (Second, SiteSide.Left)]);
            Leaves(session: session, seconds: 1).ShouldBe(expected: [Second]);
        }

        Holds(session: session, id: First, definition: Bat).ShouldBeFalse();
        _ = CampEquipmentTests.Into(session: session, containerId: pack, definitionId: Bat, x: 0, y: 0);
        Leaves(session: session, seconds: 1).ShouldBeEmpty();
        Trip(session: session, id: Second).ShouldBe(expected: !attack);
        Holds(session: session, id: First, definition: Bat).ShouldBeTrue();
        AtPost(session: session, id: First).ShouldBeTrue();
    }

    /// <summary>
    /// Only one guard looks in a step. The first one has no room for the food that it wants. It waits before it looks
    /// again, so the guard of the other side gets its turn and its food.
    /// </summary>
    [Fact]
    public void Errand_LookInVain_LeavesTheTurnToTheNextGuard()
    {
        FoundationSession session = Posted(wall: false, stash: Stack(id: Berries, quantity: 9));
        Guard(session: session, id: First, arrows: null, food: false);
        Guard(session: session, id: Second, arrows: null, food: false, x: CampRolesTests.RightRefuge);
        Fill(session: session, id: First, heavy: false);
        Leaves(session: session, seconds: 1).ShouldBe(expected: [Second]);
        Leaves(session: session, seconds: 60).ShouldBeEmpty();
        Units(session: session, id: Second, definition: Berries).ShouldBe(expected: 3);
    }

    /// <summary>
    /// A player takes over the first guard on its trip. It does not count as away then, so the second guard of the side
    /// leaves for the bat at once. Later it would go in any case, because it gets the empty side after 20 s.
    /// </summary>
    [Fact]
    public void Errand_PlayerTakesOverTheFirstGuard_TheSecondGoes()
    {
        FoundationSession session = Posted(wall: false, stash: Stack(id: Berries, quantity: 9));
        Guard(session: session, id: First, arrows: null, food: false);
        Guard(session: session, id: Second, arrows: null, food: true);
        WarriorAllocationTests.Rows(session: session, sides: [(First, SiteSide.Left), (Second, SiteSide.Left)]);
        Leaves(session: session, seconds: 1).ShouldBe(expected: [First]);
        SurvivorsDeathTests.Remember(session: session, player: "guest", survivor: First);
        session.AddParticipant(bindingId: "guest", playerId: "guest", actorId: "actor-guest", label: "Guest")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: First);
        CampRolesTests.Stock(session: session, definition: Bat, quantity: 1);
        Leaves(session: session, seconds: 15).ShouldBe(expected: [Second]);
        Trip(session: session, id: First).ShouldBeTrue();
        Holds(session: session, id: Second, definition: Bat).ShouldBeTrue();
    }

    /// <summary>
    /// A zombie attacks the side of a guard that is on its way to a bat. The guard turns round, stands at its post
    /// without the bat, and fetches it after the attack. An attack on the other side does not stop it.
    /// </summary>
    [Theory]
    [InlineData(-90_000, true)]
    [InlineData(90_000, false)]
    public void Errand_AttackOnTheWayToGear_SendsTheGuardBack(int zombie, bool back)
    {
        FoundationSession session = Posted(wall: true, stash: Stack(id: Bat, quantity: 1));
        Guard(session: session, id: First, arrows: null, food: true);
        WarriorHaulTests.Explore(session: session);
        Leaves(session: session, seconds: 2.5).ShouldBe(expected: [First]);
        AtPost(session: session, id: First).ShouldBeFalse();
        Holds(session: session, id: First, definition: Bat).ShouldBeFalse();
        string id = WarriorHaulTests.Attacker(session: session, x: zombie);
        Leaves(session: session, seconds: 10).ShouldBeEmpty();
        AtPost(session: session, id: First).ShouldBeTrue();
        Holds(session: session, id: First, definition: Bat).ShouldBe(expected: !back);
        WarriorHaulTests.Send(session: session, id: id, home: true);
        Leaves(session: session, seconds: 40).ShouldBe(expected: back ? [First] : []);
        Holds(session: session, id: First, definition: Bat).ShouldBeTrue();
    }

    /// <summary>
    /// A look at the stash compares only the two best items of each kind. Of equal ones the first comes first, and a
    /// container with something inside does not count.
    /// </summary>
    [Fact]
    public void Errand_LookAtTheStash_SeesTheBestTwoOfEachKind()
    {
        FoundationSession session = Posted(wall: false, stash:
        [
            .. Stack(id: Bat, quantity: 1, count: 4), .. Stack(id: CampEquipmentTests.Field, quantity: 1, count: 2),
            .. Stack(id: Arrow, quantity: 30),
        ]);
        InventoryItem[] Kind(string id)
        {
            return [.. CampReservesTests.Stashed(session: session).Where(predicate: item => item.DefinitionId.Equals(
                    value: id, comparisonType: StringComparison.Ordinal)).OrderBy(keySelector: item => item.Id)];
        }

        long[] worn = [Kind(id: Bat)[0].Id, Kind(id: Bat)[2].Id];
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Select(
                selector: item => worn.Contains(value: item.Id) ? item with { Condition = 5 } : item)]))
                .ShouldBeTrue();
        InventoryItem[] packs = Kind(id: CampEquipmentTests.Field);
        _ = CampEquipmentTests.Into(session: session, containerId: packs[0].Id, definitionId: Berries, x: 0, y: 0);
        session.Inventory.BestInStash.OrderBy(keySelector: item => item.Id).ShouldBe(expected: new[]
        {
            Kind(id: Bat)[1], Kind(id: Bat)[3], packs[1], Kind(id: Arrow)[0],
        }.OrderBy(keySelector: item => item.Id));
    }

    /// <summary>
    /// A player takes the bat while the guard is on its way. The guard turns round, goes back to its post and stays.
    /// </summary>
    [Fact]
    public void Errand_ItemIsGoneOnTheWay_TurnsBack()
    {
        FoundationSession session = Posted(wall: true, stash: Stack(id: Bat, quantity: 1));
        Guard(session: session, id: First, arrows: null, food: true);
        Leaves(session: session, seconds: 2).ShouldBe(expected: [First]);
        CampRolesTests.Withdraw(session: session, definitions: [Bat]);
        Leaves(session: session, seconds: 0.25).ShouldBeEmpty();
        decimal turn = CampReservesTests.Survivor(session: session, id: First).PositionSubunitsExact;
        for (int step = 0; step < 8; step++)
        {
            Leaves(session: session, seconds: 0.25).ShouldBeEmpty();
            CampReservesTests.Survivor(session: session, id: First).PositionSubunitsExact.ShouldBeLessThanOrEqualTo(
                    expected: turn);
        }

        Leaves(session: session, seconds: 60).ShouldBeEmpty();
        AtPost(session: session, id: First).ShouldBeTrue();
    }

    /// <summary>
    /// An archer waits at the stash until it is calm. A zombie that attacks its side then sends it back to its post
    /// with the arrows that it has. A zombie at the other side does not. An archer without any arrow stays for the
    /// first ones. After the attack the archer goes again.
    /// </summary>
    [Theory]
    [InlineData(-90_000, 5, true)]
    [InlineData(90_000, 5, false)]
    [InlineData(-90_000, 0, false)]
    public void Errand_ZombieComesWhileAtTheStash_SendsTheGuardBack(int zombie, int arrows, bool back)
    {
        FoundationSession session = Posted(wall: false, stash: Stack(id: Arrow, quantity: 30, count: 4));
        Guard(session: session, id: First, arrows: arrows, food: true);
        WarriorHaulTests.Explore(session: session);
        Leaves(session: session, seconds: 1).ShouldBe(expected: [First]);
        _ = Leaves(session: session, seconds: 1.5);
        AtPost(session: session, id: First).ShouldBeFalse();
        long now = CampReservesTests.Now(session: session);
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: First)["FlinchAt"] = now);
        string id = WarriorHaulTests.Attacker(session: session, x: zombie);
        Leaves(session: session, seconds: 3).ShouldBeEmpty();
        AtPost(session: session, id: First).ShouldBe(expected: back);
        CampReservesTests.Activity(session: session, survivorId: First).Kind.ShouldBe(expected: back
                ? CampActivityKind.Guarding : CampActivityKind.RestockingArrows);
        Leaves(session: session, seconds: 25).ShouldBeEmpty();
        Units(session: session, id: First, definition: Arrow).ShouldBe(expected: back ? arrows : 60);
        WarriorHaulTests.Send(session: session, id: id, home: true);
        Leaves(session: session, seconds: 25).ShouldBe(expected: back ? [First] : []);
        Units(session: session, id: First, definition: Arrow).ShouldBe(expected: 60);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A guard starts no trip while a zombie attacks its side or stands in its danger range. It goes as soon as the
    /// attack is over.
    /// </summary>
    [Fact]
    public void Errand_WhileTheSideIsAttacked_DoesNotStart()
    {
        FoundationSession session = Posted(wall: false, stash: Stack(id: Bat, quantity: 1));
        Guard(session: session, id: First, arrows: null, food: true);
        WarriorHaulTests.Explore(session: session);
        string id = WarriorHaulTests.Attacker(session: session, x: -90_000);
        Leaves(session: session, seconds: 10).ShouldBeEmpty();
        WarriorHaulTests.Send(session: session, id: id, home: true);
        Leaves(session: session, seconds: 1).ShouldBe(expected: [First]);

        FoundationSession near = Posted(wall: false, stash: Stack(id: Bat, quantity: 1));
        Guard(session: near, id: First, arrows: null, food: true);
        CampSafetyTests.Threat(session: near, id: "hostile-1", x: CampRolesTests.LeftRefuge - 12_000);
        Leaves(session: near, seconds: 1).ShouldBeEmpty();
        CampReservesTests.Activity(session: near, survivorId: First).Kind.ShouldBe(
                expected: CampActivityKind.Defending);
    }

    /// <summary>
    /// A guard on the walk that only makes room is away from its post. So the other guard of its side stays, and a
    /// guard of the other side may still leave. With goods for the stash it is a hauler, and no other guard waits for
    /// it.
    /// </summary>
    [Fact]
    public void Errand_GuardThatMakesRoom_KeepsTheOtherGuardOfItsSide()
    {
        const string Right = "survivor-04";
        FoundationSession session = Posted(wall: false, stash: Stack(id: Bat, quantity: 1));
        Guard(session: session, id: First, arrows: null, food: true);
        Guard(session: session, id: Second, arrows: null, food: true);
        Guard(session: session, id: Right, arrows: null, food: true, x: CampRolesTests.RightRefuge);
        WarriorAllocationTests.Rows(session: session, sides:
                [(First, SiteSide.Left), (Second, SiteSide.Left), (Right, SiteSide.Right)]);
        long club = session.Inventory.CarriedBy(survivorId: First).First(predicate: item => CampSafetyTests.Same(
                left: item.DefinitionId, right: CampEquipmentTests.Club)).Id;
        foreach ((int stage, bool leaves) in new[] { (1, true), (RoomWalk.Stage, false) })
        {
            RunPublication root = CampReservesTests.Root(session: session);
            var walk = new CampActivity(survivorId: First, kind: CampActivityKind.Hauling, targetId: RunWorld.StashId,
                    stage: stage, reason: null, cargo: [club], decidedAt: null);
            CampBundle bundle = RunCampPolicy.Of(root: root).WithCamp(camp: root.Camp.WithPeople(
                    people: root.Camp.People.WithActivity(activity: walk)));
            var context = new CampPolicyContext(candidate: bundle, interval: new CampInterval(
                    previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds + 250,
                    definitions: root.Definitions, campaign: root.Campaign), night: false, nightfallAt: null);
            GuardErrand.MayLeave(context: context, survivor: CampReservesTests.Survivor(session: session,
                    id: Second)).ShouldBe(expected: leaves);
            GuardErrand.MayLeave(context: context, survivor: CampReservesTests.Survivor(session: session,
                    id: Right)).ShouldBeTrue();
        }
    }

    /// <summary>
    /// A guard decides once in 20 s. A run that is saved on the way goes on after the restore like the one that was
    /// not.
    /// </summary>
    [Fact]
    public void Errand_NextTrip_WaitsForTheInterval()
    {
        FoundationSession session = Posted(wall: false, stash: Stack(id: Bat, quantity: 1));
        Guard(session: session, id: First, arrows: null, food: true);
        Leaves(session: session, seconds: 1).ShouldBe(expected: [First]);
        CampReservesTests.Activity(session: session, survivorId: First).DecidedAt.ShouldBe(expected: 1500);
        FoundationSession restored = Posted(wall: false, stash: Stack(id: Bat, quantity: 1));
        restored.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        for (int step = 0; step < 77; step++)
        {
            if (step == 60)
            {
                CampRolesTests.Stock(session: session, definition: CampEquipmentTests.Helmet, quantity: 1);
                CampRolesTests.Stock(session: restored, definition: CampEquipmentTests.Helmet, quantity: 1);
            }

            Leaves(session: session, seconds: 0.25).ShouldBeEmpty();
            restored.Step(elapsedMilliseconds: 250);
            restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        }

        CampReservesTests.Now(session: session).ShouldBe(expected: 21_250);
        Leaves(session: session, seconds: 0.25).ShouldBe(expected: [First]);
    }

    private const string First = CampReservesTests.Worker;
    private const string Second = CampReservesTests.Third;
    private const string Bat = CampEquipmentTests.Bat;
    private const string Arrow = CampReservesTests.Arrows;
    private const string Berries = CampReservesTests.Berries;

    private static ImmutableArray<StartingStack> Stack(string id, int quantity, int count = 1)
    {
        return [new StartingStack(itemId: id, quantity: quantity, count: count)];
    }

    /// <summary>
    /// Starts a camp with this stash and, when asked, a wall on both sides 25 u from the main building.
    /// </summary>
    private static FoundationSession Posted(bool wall, ImmutableArray<StartingStack> stash)
    {
        FoundationSession session = CampReservesTests.Start(stash: stash);
        CampGatherTests.Barren(session: session);
        if (wall)
        {
            CampRolesTests.Walls(session: session, defenses:
            [
                CampRolesTests.Wall(id: CampRolesTests.LeftWall, x: -25_000),
                CampRolesTests.Wall(id: CampRolesTests.RightWall, x: 25_000),
            ]);
        }

        return session;
    }

    /// <summary>
    /// Makes a survivor a guard that stands at its post: an archer with these arrows, or a melee warrior with a club in
    /// each hand.
    /// </summary>
    private static void Guard(FoundationSession session, string id, int? arrows, bool food,
            long x = CampRolesTests.LeftRefuge)
    {
        bool wall = !CampReservesTests.Root(session: session).World.Defenses.All(predicate: row => !row.IsWall);
        CampReservesTests.Place(session: session, survivorId: id, x: wall ? Math.Sign(value: x) * 22_000 : x,
                role: arrows is null ? CampEquipmentTests.Melee : "warrior-archer");
        _ = CampReservesTests.Wear(session: session, survivorId: id, slot: "left-hand", definitionId: arrows is null
                ? CampEquipmentTests.Club : CampReservesTests.Bow);
        if (arrows is null)
        {
            _ = CampReservesTests.Wear(session: session, survivorId: id, slot: "right-hand",
                    definitionId: CampEquipmentTests.Club);
        }
        else if (arrows > 0)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: Arrow, slot: "right-hand", owner: id,
                    quantity: arrows.Value);
        }

        if (food)
        {
            _ = CampReservesTests.Carry(session: session, survivorId: id, definitionId: Berries, quantity: 3);
        }
    }

    /// <summary>
    /// Fills all free cells of the clothes with money, or gives a backpack with stone that nearly overloads its owner.
    /// </summary>
    private static void Fill(FoundationSession session, string id, bool heavy)
    {
        if (heavy)
        {
            long pack = CampReservesTests.Wear(session: session, survivorId: id, slot: "backpack",
                    definitionId: CampEquipmentTests.Field);
            for (int index = 0; index < 12; index++)
            {
                _ = CampEquipmentTests.Into(session: session, containerId: pack, definitionId: "IT-10", x: index % 5,
                        y: index / 5 * 2, quantity: 5);
            }

            return;
        }

        while (session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                inventory: inventory, definitions: definitions, population: population, survivorId: id,
                definitionId: "IT-01", quantity: 500)))
        {
        }
    }

    /// <summary>
    /// Steps the run by 250 ms and lists, in time order, the guards that leave their post for the stash.
    /// </summary>
    private static string[] Leaves(FoundationSession session, double seconds)
    {
        List<string> left = [];
        string[] ids = [First, Second];
        Dictionary<string, bool> trips = ids.ToDictionary(keySelector: id => id,
                elementSelector: id => Trip(session: session, id: id), comparer: StringComparer.Ordinal);
        for (int step = 0; step < seconds * 4; step++)
        {
            session.Step(elapsedMilliseconds: 250);
            foreach (string id in ids)
            {
                bool trip = Trip(session: session, id: id);
                if (trip && !trips[id])
                {
                    left.Add(item: id);
                }

                trips[id] = trip;
            }
        }

        return [.. left];
    }

    private static bool Trip(FoundationSession session, string id)
    {
        return CampReservesTests.Root(session: session).Camp.People.ActivityOf(survivorId: id)?.Kind
                is CampActivityKind.CollectingEquipment or CampActivityKind.RestockingArrows
                        or CampActivityKind.RestockingFood;
    }

    /// <summary>Is true within 3 u of the post of its side.</summary>
    private static bool AtPost(FoundationSession session, string id)
    {
        RunPublication root = CampReservesTests.Root(session: session);
        decimal x = CampReservesTests.Survivor(session: session, id: id).PositionSubunitsExact;
        return RoleDuty.AtPost(bundle: RunCampPolicy.Of(root: root),
                survivor: CampReservesTests.Survivor(session: session, id: id),
                side: x < 0 ? SiteSide.Left : SiteSide.Right);
    }

    private static bool Holds(FoundationSession session, string id, string definition)
    {
        return CampRefillTests.Hands(inventory: session.Inventory, id: id).OfType<long>().Any(predicate: item =>
                session.Inventory.Find(itemId: item).ShouldNotBeNull().DefinitionId.Equals(value: definition,
                        comparisonType: StringComparison.Ordinal));
    }

    private static int Units(FoundationSession session, string id, string definition)
    {
        return session.Inventory.CarriedBy(survivorId: id).Where(predicate: item => item.DefinitionId.Equals(
                value: definition, comparisonType: StringComparison.Ordinal)).Sum(selector: item => item.Quantity);
    }
}
