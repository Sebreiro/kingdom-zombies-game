using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves paid jobs taking effect in the camp (NPC-03): cargo and obsolete role gear reach the stash before any new
/// duty, missing essentials show Waiting for equipment, and warriors guard walls and engage local hostiles.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07RolesTests
{
    /// <summary>A paid change marks the survivor; the next Step deposits its berries and club but not arrows.</summary>
    [Fact]
    public void RolesTracer_JobChange_DepositsCargoAndClubFirst()
    {
        FoundationSession session = Camp();
        (long berries, long club, long arrows) = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        FoundationSession.RunPublication before = Root(session: session);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        FoundationSession.RunPublication changed = Root(session: session);
        Phase07RecruitTests.NewEvents(before: before, after: changed).ShouldBe(expected:
                [(RunCamp.EventKind.JobAssigned, Third), (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        Marked(session: session).ShouldBe(expected: [Third]);
        Location(session: session, itemId: berries).ShouldBe(expected: Location(root: before, itemId: berries));
        Location(session: session, itemId: club).ShouldBe(expected: Location(root: before, itemId: club));
        long next = session.Inventory.NextItemId;
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 1000);
        Stashed(session: session, itemId: berries).ShouldBeTrue();
        Stashed(session: session, itemId: club).ShouldBeTrue();
        session.Inventory.Find(itemId: berries).ShouldNotBeNull().Quantity.ShouldBe(expected: 4);
        session.Inventory.Find(itemId: club).ShouldNotBeNull().Condition.ShouldBe(expected: 37.5m);
        Location(session: session, itemId: arrows).ShouldBe(expected: new RunInventory.Equipment(survivorId: Third,
                slot: "right-hand"));
        Outfit(session: session, survivorId: Third).ShouldBe(expected: ["IT-11", "IT-12", "IT-17"]);
        Marked(session: session).ShouldBeEmpty();
        RunCampPeople.Activity activity = Activity(session: session, id: Third);
        activity.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        activity.Cargo.ShouldBeEmpty();
        Phase06MeleeTests.Survivor(session: session, id: Third).Role.ShouldBe(expected: "hunter");
        session.Inventory.NextItemId.ShouldBe(expected: next);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
    }

    /// <summary>Away from the stash a marked survivor walks back at walk speed and deposits on arrival.</summary>
    [Fact]
    public void RolesTracer_AwayAfterChange_ReturnsThenDeposits()
    {
        FoundationSession session = Camp();
        (long berries, long club, _) = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        long anchor = StashX(session: session);
        Phase07RecruitTests.Place(session: session, id: Third, position: anchor + 10_000);
        Marked(session: session).ShouldBe(expected: [Third]);
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity returning = Activity(session: session, id: Third);
        returning.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Returning);
        returning.TargetId.ShouldBeNull();
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: -1);
        decimal x = Phase07SafetyTests.Position(session: session, id: Third);
        while (Activity(session: session, id: Third).Kind == RunCampPeople.ActivityKind.Returning)
        {
            Stashed(session: session, itemId: club).ShouldBeFalse();
            session.Step(elapsedMilliseconds: 1000);
            Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: x - 3000);
            x = Phase07SafetyTests.Position(session: session, id: Third);
        }

        x.ShouldBe(expected: anchor + 4000);
        Stashed(session: session, itemId: berries).ShouldBeTrue();
        Stashed(session: session, itemId: club).ShouldBeTrue();
        Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        Marked(session: session).ShouldBeEmpty();
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 0);
    }

    /// <summary>A change with no cargo and no role gear clears its marker in one Step and moves nothing.</summary>
    [Fact]
    public void RolesTracer_NothingToDeposit_ClearsTheMarker()
    {
        FoundationSession session = Camp();
        Phase07GatherTests.Barren(session: session);
        NoUpgrades(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 8);
        Change(session: session, survivor: Fourth, role: "gatherer", price: 8, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Marked(session: session).ShouldBe(expected: [Fourth]);
        ImmutableArray<RunInventory.Item> items = session.Inventory.Items;
        session.Step(elapsedMilliseconds: 1000);
        Marked(session: session).ShouldBeEmpty();
        Activity(session: session, id: Fourth).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        Root(session: session).Camp.People.ActivityOf(survivorId: Fourth).ShouldBeNull();
        session.Inventory.Items.ShouldBe(expected: items);
    }

    /// <summary>The marker round-trips mid-return and a malformed or hostile marker list is rejected.</summary>
    [Fact]
    public void RolesMarker_SnapshotEdits_RoundTripOrReject()
    {
        FoundationSession session = Camp();
        _ = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RecruitTests.Place(session: session, id: Third, position: StashX(session: session) + 10_000);
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Returning);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = Phase07CampSeamTests.Load(data: data);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        Marked(session: restored).ShouldBe(expected: [Third]);
        Phase06MeleeTests.Enemy(session: session, id: "hostile-1", x: 200_000);
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (JsonNode? rows in new JsonNode?[]
        {
            null, new JsonArray("survivor-77"), new JsonArray(Third, Third), new JsonArray(Fourth, Third),
            new JsonArray("hostile-1"), new JsonArray(""),
        })
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                    Phase07CampSeamTests.Section(root: root, name: "People")["JobChanges"] = rows?.DeepClone());
        }

        Phase07CampSeamTests.Section(root: JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject(),
                name: "People")["JobChanges"].ShouldNotBeNull().ToJsonString().ShouldBe(expected: "[\"survivor-03\"]");
    }

    /// <summary>A marked survivor killed by a stand-in strike loses its marker and activity on that publish.</summary>
    [Fact]
    public void RolesMarker_DeadSurvivor_IsPruned()
    {
        FoundationSession session = Camp();
        _ = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RecruitTests.Place(session: session, id: Third, position: StashX(session: session) + 10_000);
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Returning);
        Phase07RecruitTests.Kill(session: session, victims: Third);
        Marked(session: session).ShouldBeEmpty();
        Root(session: session).Camp.People.ActivityOf(survivorId: Third).ShouldBeNull();
        Phase06MeleeTests.Survivor(session: session, id: Third).Health.ShouldBe(expected: 0);
    }

    /// <summary>In a plain session the change only marks the survivor; no policy runs and no item moves.</summary>
    [Fact]
    public void RolesTracer_PlainSession_ChangesRoleOnly()
    {
        FoundationSession session = Phase07SaleTests.Start();
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: Third);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Marked(session: session).ShouldBe(expected: [Third]);
        ImmutableArray<RunInventory.Item> items = session.Inventory.Items;
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        session.Inventory.Items.ShouldBe(expected: items);
        Marked(session: session).ShouldBe(expected: [Third]);
    }

    /// <summary>Essential groups follow the required items; a carried bag counts and a broken club does not.</summary>
    [Fact]
    public void Essentials_RoleGroups_FollowRequiredItems()
    {
        FoundationSession session = Camp();
        RunDefinitions definitions = session.Definitions;
        Essentials(definitions: definitions, role: "melee-warrior")
                .ShouldBe(expected: [["IT-03", "IT-04", "IT-05", "IT-06"]]);
        Essentials(definitions: definitions, role: "hunter").ShouldBe(expected: [["IT-07"], ["IT-02"]]);
        Essentials(definitions: definitions, role: "warrior-archer").ShouldBe(expected: [["IT-07"], ["IT-02"]]);
        Essentials(definitions: definitions, role: "unassigned").ShouldBeEmpty();
        Essentials(definitions: definitions, role: "gatherer").ShouldBeEmpty();
        Essentials(definitions: definitions, role: "nobody").ShouldBeEmpty();
        RunPopulation.Survivor warrior = Phase06MeleeTests.Survivor(session: session, id: Third) with
        {
            Role = "melee-warrior",
        };
        Missing(session: session, survivor: warrior).ShouldBe(expected: [["IT-03", "IT-04", "IT-05", "IT-06"]]);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: Third, condition: 0);
        Missing(session: session, survivor: warrior).Length.ShouldBe(expected: 1);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: Third);
        _ = Phase07SaleTests.Carry(session: session, definitionId: "IT-04", quantity: 1, owner: Third,
                slot: "backpack");
        Missing(session: session, survivor: warrior).ShouldBeEmpty();
        RunPopulation.Survivor hunter = Phase06MeleeTests.Survivor(session: session, id: Fourth) with
        {
            Role = "hunter",
        };
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: Fourth);
        Missing(session: session, survivor: hunter).ShouldBe(expected: [["IT-02"]]);
    }

    /// <summary>With no stash bow a new hunter waits with its role kept and nothing is created or moved.</summary>
    [Fact]
    public void Waiting_EmptyStash_KeepsRoleAndWaits()
    {
        FoundationSession session = Camp();
        Withdraw(session: session, definitions: ["IT-07"]);
        NoFood(session: session);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: Third,
                quantity: session.Definitions.Camp.Jobs.Equipment.HunterArrowReserve);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Step(elapsedMilliseconds: 1000);
        ExpectWaiting(session: session, id: Third);
        Missing(session: session, survivor: Phase06MeleeTests.Survivor(session: session, id: Third))
                .ShouldBe(expected: [["IT-07"]]);
        Phase06MeleeTests.Survivor(session: session, id: Third).Role.ShouldBe(expected: "hunter");
        long next = session.Inventory.NextItemId;
        RunInventory.Item[] stash = Phase07SaleTests.DirectStash(session: session, definitionId: "IT-02");
        ImmutableArray<RunInventory.Item> carried = session.Inventory.CarriedBy(survivorId: Third);
        int count = session.Inventory.Items.Length;
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            ExpectWaiting(session: session, id: Third);
        }

        session.Inventory.NextItemId.ShouldBe(expected: next);
        session.Inventory.Items.Length.ShouldBe(expected: count);
        Phase07SaleTests.DirectStash(session: session, definitionId: "IT-02").ShouldBe(expected: stash);
        session.Inventory.CarriedBy(survivorId: Third).ShouldBe(expected: carried);
        Withdraw(session: session, definitions: ["IT-03", "IT-04", "IT-05", "IT-06"]);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Fourth, role: "melee-warrior", price: 15, sequence: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Step(elapsedMilliseconds: 1000);
        ExpectWaiting(session: session, id: Fourth);
        Missing(session: session, survivor: Phase06MeleeTests.Survivor(session: session, id: Fourth))
                .ShouldBe(expected: [["IT-03", "IT-04", "IT-05", "IT-06"]]);
    }

    /// <summary>When the stash holds a bow Roles yields the decision, and a waiting record then turns Idle.</summary>
    [Fact]
    public void Waiting_StashSupplies_YieldsTheDecision()
    {
        FoundationSession session = Camp();
        Phase07RecruitTests.Assign(session: session, role: "hunter", ids: Third);
        Decide(session: session, id: Third).ShouldBeNull();
        Withdraw(session: session, definitions: ["IT-07"]);
        session.Step(elapsedMilliseconds: 1000);
        ExpectWaiting(session: session, id: Third);
        Stock(session: session, definition: "IT-07", quantity: 1);
        session.Step(elapsedMilliseconds: 1000);
        Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        Decide(session: session, id: Third).ShouldBeNull();
    }

    /// <summary>A waiting hunter away from the stash walks back to wait there and stops within the 4 u reach.</summary>
    [Fact]
    public void Waiting_AwayFromStash_WalksBackToWait()
    {
        FoundationSession session = Camp();
        Withdraw(session: session, definitions: ["IT-07"]);
        long anchor = StashX(session: session);
        Phase07RecruitTests.Assign(session: session, role: "hunter", ids: Third);
        Phase07RecruitTests.Place(session: session, id: Third, position: anchor + 10_000);
        session.Step(elapsedMilliseconds: 1000);
        ExpectWaiting(session: session, id: Third);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: -1);
        for (int step = 0; step < 2; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            ExpectWaiting(session: session, id: Third);
        }

        Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: anchor + 4000);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: anchor + 4000);
        ExpectWaiting(session: session, id: Third);
    }

    /// <summary>Unassigned survivors and gatherers never wait, even with empty hands and an empty stash.</summary>
    [Fact]
    public void Waiting_CivilianRoles_NeverWait()
    {
        FoundationSession session = Camp();
        Withdraw(session: session, definitions: [.. session.Inventory.Items.Where(predicate: item =>
                item.Location is RunInventory.StashCell).Select(selector: item => item.DefinitionId)
                .Distinct(comparer: StringComparer.Ordinal)]);
        session.Inventory.Items.ShouldNotContain(elementPredicate: item => item.Location is RunInventory.StashCell);
        Phase07RecruitTests.Assign(session: session, role: "gatherer", ids: [Third, Fourth]);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Root(session: session).Camp.People.Activities.ShouldNotContain(elementPredicate: row =>
                    row.Kind == RunCampPeople.ActivityKind.WaitingForEquipment);
        }
    }

    /// <summary>A hauling hunter without a bow keeps hauling and its reservation; Roles leaves other duties.</summary>
    [Fact]
    public void Waiting_OtherDuty_IsNotClaimed()
    {
        FoundationSession session = Camp();
        Withdraw(session: session, definitions: ["IT-07"]);
        long reserved = HaulingTrip(session: session, id: Third, role: "hunter");
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Hauling);
            Root(session: session).Camp.People.Reservations.Single().ItemId.ShouldBe(expected: reserved);
        }
    }

    /// <summary>A warrior walks to the nearest completed living camp wall and holds it; decoys never qualify.</summary>
    [Fact]
    public void Guard_NearestCompletedWall_IsTheDestination()
    {
        FoundationSession session = Camp();
        long left = SiteX(session: session, id: LeftWall);
        long right = SiteX(session: session, id: RightWall);
        RunWorld.Defense[] defenses =
        [
            Wall(id: LeftWall, x: left), Wall(id: RightWall, x: right),
            Wall(id: "left.wall.2", x: -20_000, completed: false), Wall(id: "left.wall.3", x: -15_000, living: false),
            Wall(id: "left.tower.1", x: -10_000, isWall: false), Wall(id: "camp.fixture.wall", x: -12_000),
        ];
        Walls(session: session, defenses: defenses);
        _ = Warrior(session: session, id: Third);
        RunCampDuty.Roles.GuardPost(sites: Root(session: session).Camp.Sites, world: Root(session: session).World,
                x: RunPopulation.StartingPosition).ShouldBe(expected: new RunCampDuty.Roles.Post(id: LeftWall,
                        x: left + 3000));
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: LeftWall);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: -1);
        WalkToPost(session: session, id: Third, spot: left + 3000);
        decimal x = Phase07SafetyTests.Position(session: session, id: Third);
        RunCampPeople.Activity held = Activity(session: session, id: Third);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: x);
            Activity(session: session, id: Third).ShouldBe(expected: held);
            Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 0);
        }
    }

    /// <summary>With no completed living wall a warrior guards the main refuge with TargetId null.</summary>
    [Fact]
    public void Guard_NoWall_UsesTheRefuge()
    {
        FoundationSession session = Camp();
        Warrior(session: session, id: Third);
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: null);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 1);
        WalkToPost(session: session, id: Third, spot: Root(session: session).World.MainBuilding.X);
    }

    /// <summary>When its wall is destroyed the warrior re-targets the next wall and walks there at walk pace.</summary>
    [Fact]
    public void Guard_WallDestroyed_WalksToTheNextPost()
    {
        FoundationSession session = Camp();
        long left = SiteX(session: session, id: LeftWall);
        long right = SiteX(session: session, id: RightWall);
        Walls(session: session, defenses: [Wall(id: LeftWall, x: left), Wall(id: RightWall, x: right)]);
        Warrior(session: session, id: Third);
        session.Step(elapsedMilliseconds: 1000);
        WalkToPost(session: session, id: Third, spot: left + 3000);
        Walls(session: session, defenses: [Wall(id: LeftWall, x: left, living: false), Wall(id: RightWall, x: right)]);
        decimal x = Phase07SafetyTests.Position(session: session, id: Third);
        session.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: x);
        ExpectGuarding(session: session, id: Third, target: RightWall);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 1);
        WalkToPost(session: session, id: Third, spot: right - 3000);
    }

    /// <summary>Roles leaves other duties alone, never makes a gatherer guard, and re-roles a guard.</summary>
    [Fact]
    public void Guard_OtherDutyOrCivilian_IsLeftAlone()
    {
        FoundationSession session = Camp();
        Warrior(session: session, id: Third);
        _ = HaulingTrip(session: session, id: Third, role: "melee-warrior");
        Phase07RecruitTests.Assign(session: session, role: "gatherer", ids: Fourth);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Hauling);
            Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 1);
            Activity(session: session, id: Fourth).Kind.ShouldNotBe(expected: RunCampPeople.ActivityKind.Guarding);
        }

        Phase07RecruitTests.Edit(session: session, edit: root => Phase07SafetyTests.People(root: root,
                name: "Reservations").Clear());
        Seed(session: session, id: Third, role: "melee-warrior", kind: RunCampPeople.ActivityKind.Idle, cargo: []);
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: null);
        FoundationSession changed = Camp();
        Phase07GatherTests.Barren(session: changed);
        long club = Warrior(session: changed, id: Third);
        Seed(session: changed, id: Third, role: "melee-warrior", kind: RunCampPeople.ActivityKind.Guarding,
                cargo: []);
        _ = Phase07RecruitTests.Fund(session: changed, amount: 8);
        Change(session: changed, survivor: Third, role: "gatherer", price: 8, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        changed.Step(elapsedMilliseconds: 1000);
        Stashed(session: changed, itemId: club).ShouldBeTrue();
        Activity(session: changed, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        changed.Step(elapsedMilliseconds: 1000);
        Activity(session: changed, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
    }

    /// <summary>A melee warrior closes on a stand-in, kills it with its club in reach and returns to post.</summary>
    [Fact]
    public void Engage_MeleeWarrior_ClosesStrikesAndReturns()
    {
        FoundationSession session = Camp();
        _ = Warrior(session: session, id: Third);
        Phase07RecruitTests.Place(session: session, id: Third, position: 0);
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: null);
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: 10_000, health: 18);
        (decimal reach, decimal damage) = Approach(session: session, id: Third, hostile: "hostile-1");
        reach.ShouldBeLessThanOrEqualTo(expected: 1400);
        damage.ShouldBe(expected: 18);
        Phase07SafetyTests.Find(root: Root(session: session), id: "hostile-1").Health.ShouldBe(expected: 0);
        Root(session: session).World.Hostiles.ShouldBeEmpty();
        Root(session: session).Loot.Deaths.ContainsKey(key: "hostile-1").ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: null);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: -1);
        WalkToPost(session: session, id: Third, spot: 0);
    }

    /// <summary>A warrior-archer shoots from where it stands: one arrow in flight, one fewer in hand.</summary>
    [Fact]
    public void Engage_Archer_ShootsWithoutClosing()
    {
        FoundationSession session = Camp();
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: Third);
        long arrows = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: Third,
                quantity: 30).Id;
        Phase07RecruitTests.Assign(session: session, role: "warrior-archer", ids: Third);
        Phase07RecruitTests.Place(session: session, id: Third, position: 0);
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: null);
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: 10_000);
        session.Step(elapsedMilliseconds: 100);
        Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 0);
        Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: 0);
        Root(session: session).Combat.Arrows.Single().SourceId.ShouldBe(expected: Third);
        session.Inventory.Find(itemId: arrows).ShouldNotBeNull().Quantity.ShouldBe(expected: 29);
    }

    /// <summary>Civilians and warriors behind a portal face never close; friends and wildlife never threaten.</summary>
    [Fact]
    public void Engage_BlockedOrCivilian_NeverCloses()
    {
        FoundationSession blocked = Camp();
        _ = Phase07SafetyTests.SeedWorker(session: blocked, x: 30_000);
        Phase07SafetyTests.Threat(session: blocked, id: "hostile-2", x: 20_000);
        Phase07SafetyTests.Threat(session: blocked, id: "hostile-1", x: 40_000);
        blocked.Step(elapsedMilliseconds: 100);
        Activity(session: blocked, id: Phase07SafetyTests.Worker).Kind
                .ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        Phase07SafetyTests.Intent(session: blocked, id: Phase07SafetyTests.Worker).ShouldBe(expected: 0);
        FoundationSession portal = Camp();
        _ = Warrior(session: portal, id: Third);
        Phase07RecruitTests.Place(session: portal, id: Third, position: -95_000);
        Phase07SafetyTests.Threat(session: portal, id: "hostile-1", x: -105_000);
        portal.Step(elapsedMilliseconds: 100);
        Activity(session: portal, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        Phase07SafetyTests.Intent(session: portal, id: Third).ShouldBe(expected: 0);
        RunCampTerritory.Passable(world: Root(session: portal).World, fromX: -95_000, toX: -105_000).ShouldBeFalse();
        FoundationSession quiet = Camp();
        _ = Warrior(session: quiet, id: Third);
        Phase07RecruitTests.Place(session: quiet, id: Third, position: 0);
        Phase07RecruitTests.Place(session: quiet, id: Fourth, position: 5000);
        Phase07RecruitTests.Edit(session: quiet, edit: root => Phase07CampSeamTests.Rows(root: root,
                section: "Resources", name: "Animals")[0].ShouldNotBeNull()["X"] = 5000);
        for (int step = 0; step < 3; step++)
        {
            quiet.Step(elapsedMilliseconds: 1000);
            ExpectGuarding(session: quiet, id: Third, target: null);
            Phase06MeleeTests.Survivor(session: quiet, id: Third).StrikeAt.ShouldBeNull();
        }
    }

    /// <summary>E061: presence, funds, deposit reach and the guard spot are inclusive at their exact limits.</summary>
    [Fact]
    public void Phase07_E061_PresenceDepositAndPostLimitsAreInclusive()
    {
        FoundationSession presence = Camp();
        long anchor = StashX(session: presence);
        _ = Phase07RecruitTests.Fund(session: presence, amount: 30);
        Phase07RecruitTests.Place(session: presence, id: Third, position: anchor + 4000);
        Phase07RecruitTests.Place(session: presence, id: Fourth, position: anchor + 4001);
        Change(session: presence, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Marked(session: presence).ShouldBe(expected: [Third]);
        FoundationSession.RunPublication before = Root(session: presence);
        Change(session: presence, survivor: Fourth, role: "hunter", price: 15, sequence: 2)
                .ShouldBe(expected: (RunCamp.Status.NotAtMainBuilding, false));
        Root(session: presence).ShouldBeSameAs(expected: before);
        Phase07PaymentTests.Carried(session: presence).ShouldBe(expected: 15);
        FoundationSession exact = Camp();
        _ = Phase07RecruitTests.Fund(session: exact, amount: 15);
        Change(session: exact, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: exact).ShouldBe(expected: 0);
        FoundationSession short1 = Camp();
        _ = Phase07RecruitTests.Fund(session: short1, amount: 14);
        Change(session: short1, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.InsufficientMoney, false));
        Marked(session: short1).ShouldBeEmpty();
        Phase07PaymentTests.Carried(session: short1).ShouldBe(expected: 14);
        DepositReachIsInclusive();
        GuardSpotIsInclusive();
    }

    /// <summary>E062: the current role and its neighbour, kept or obsolete gear, and walls one subunit apart.</summary>
    [Fact]
    public void Phase07_E062_NeighbouringRolesGearAndWallsSplit()
    {
        FoundationSession session = Camp();
        _ = Phase07RecruitTests.Fund(session: session, amount: 10);
        FoundationSession.RunPublication before = Root(session: session);
        Change(session: session, survivor: Third, role: "unassigned", price: 5, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.NotEligible, false));
        Root(session: session).ShouldBeSameAs(expected: before);
        Marked(session: session).ShouldBeEmpty();
        Change(session: session, survivor: Third, role: "gatherer", price: 8, sequence: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 2);
        Phase07RecruitTests.NewEvents(before: before, after: Root(session: session))
                .Count(predicate: row => row.kind == RunCamp.EventKind.JobAssigned).ShouldBe(expected: 1);
        Marked(session: session).ShouldBe(expected: [Third]);
        GearSplitsByRole();
        FoundationSession walls = Camp();
        RunWorld.Defense[] defenses =
        [
            Wall(id: LeftWall, x: -18_000), Wall(id: RightWall, x: 2001),
            Wall(id: "left.wall.2", x: -9000, completed: false), Wall(id: "left.wall.3", x: -9000, living: false),
            Wall(id: "left.tower.1", x: -9000, isWall: false), Wall(id: "camp.fixture.wall", x: -9000),
        ];
        Walls(session: walls, defenses: defenses);
        RunCampDuty.Roles.GuardPost(sites: Root(session: walls).Camp.Sites, world: Root(session: walls).World,
                x: RunPopulation.StartingPosition).Id.ShouldBe(expected: LeftWall);
        _ = Warrior(session: walls, id: Third);
        walls.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: walls, id: Third, target: LeftWall);
    }

    /// <summary>E063: empty markers, empty stash, civilian roles, no walls, no hostile and vanished cargo.</summary>
    [Fact]
    public void Phase07_E063_EmptyCargoGearStashAndWallsStayValid()
    {
        FoundationSession session = Camp();
        Phase07GatherTests.Barren(session: session);
        NoUpgrades(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 8);
        Change(session: session, survivor: Fourth, role: "gatherer", price: 8, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunInventory.Item[] stash = [.. session.Inventory.Items.Where(predicate: item =>
                item.Location is RunInventory.StashCell)];
        session.Step(elapsedMilliseconds: 1000);
        Marked(session: session).ShouldBeEmpty();
        Root(session: session).Camp.People.ActivityOf(survivorId: Fourth).ShouldBeNull();
        session.Inventory.Items.Where(predicate: item => item.Location is RunInventory.StashCell).ToArray()
                .ShouldBe(expected: stash);
        EmptyStashWaitsWithoutCreating(role: "hunter", essentials: ["IT-07"]);
        EmptyStashWaitsWithoutCreating(role: "melee-warrior", essentials: ["IT-03", "IT-04", "IT-05", "IT-06"]);
        FoundationSession quiet = Camp();
        Withdraw(session: quiet, definitions: ["IT-02", "IT-03", "IT-04", "IT-05", "IT-06", "IT-07"]);
        Phase07RecruitTests.Assign(session: quiet, role: "gatherer", ids: Fourth);
        _ = Warrior(session: quiet, id: Third);
        RunCampDuty.Roles.GuardPost(sites: Root(session: quiet).Camp.Sites, world: Root(session: quiet).World,
                x: RunPopulation.StartingPosition).ShouldBe(expected: new RunCampDuty.Roles.Post(id: null,
                        x: Root(session: quiet).World.MainBuilding.X));
        for (int step = 0; step < 4; step++)
        {
            quiet.Step(elapsedMilliseconds: 1000);
            ExpectGuarding(session: quiet, id: Third, target: null);
            Root(session: quiet).Camp.People.Activities.ShouldNotContain(elementPredicate: row =>
                    row.Kind == RunCampPeople.ActivityKind.WaitingForEquipment);
            RunPopulation.Survivor guard = Phase06MeleeTests.Survivor(session: quiet, id: Third);
            (guard.StrikeAt, guard.AttackAvailableAt).ShouldBe(expected: (null, null));
        }

        VanishedCargoIsDropped();
    }

    /// <summary>E064: deposit before duties, cargo before gear, flee before deposit and depositors in order.</summary>
    [Fact]
    public void Phase07_E064_DepositPrecedesDutiesInStableOrder()
    {
        ReturnDepositThenGuard();
        CargoBeforeGearInIdOrder();
        FleeBeforeDeposit();
        FoundationSession waiting = Camp();
        Withdraw(session: waiting, definitions: ["IT-07"]);
        (_, long club, _) = Gatherer(session: waiting);
        _ = Phase07RecruitTests.Fund(session: waiting, amount: 15);
        Change(session: waiting, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        waiting.Step(elapsedMilliseconds: 1000);
        Stashed(session: waiting, itemId: club).ShouldBeTrue();
        Activity(session: waiting, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        waiting.Step(elapsedMilliseconds: 1000);
        ExpectWaiting(session: waiting, id: Third);
        FoundationSession tie = Camp();
        Walls(session: tie, defenses: [Wall(id: RightWall, x: 2000), Wall(id: LeftWall, x: -18_000)]);
        RunCampDuty.Roles.GuardPost(sites: Root(session: tie).Camp.Sites, world: Root(session: tie).World,
                x: RunPopulation.StartingPosition).Id.ShouldBe(expected: LeftWall);
        DepositorsInOrdinalOrder();
    }

    /// <summary>E065: exact items, conditions and nesting, exact money, exact walk speed and the exact hit.</summary>
    [Fact]
    public void Phase07_E065_ExactItemsPricesAndWalkSpeed()
    {
        NestedCargoKeepsIdentity();
        FoundationSession money = Camp();
        _ = Phase07RecruitTests.Fund(session: money, amount: 10);
        _ = Phase07RecruitTests.Fund(session: money, amount: 5, x: 1);
        Change(session: money, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: money).ShouldBe(expected: 0);
        FoundationSession walk = Camp();
        Walls(session: walk, defenses: [Wall(id: LeftWall, x: -25_000), Wall(id: RightWall, x: 25_000)]);
        _ = Warrior(session: walk, id: Third);
        walk.Step(elapsedMilliseconds: 1000);
        WalkToPost(session: walk, id: Third, spot: -22_000);
        Walls(session: walk, defenses: [Wall(id: LeftWall, x: -25_000, living: false), Wall(id: RightWall,
                x: 25_000)]);
        walk.Step(elapsedMilliseconds: 1000);
        decimal x = Phase07SafetyTests.Position(session: walk, id: Third);
        Moved(session: walk, id: Third, milliseconds: 1000);
        (Phase07SafetyTests.Position(session: walk, id: Third) - x).ShouldBe(expected: 3000);
        WalkToPost(session: walk, id: Third, spot: 22_000);
        FoundationSession hit = Camp();
        _ = Warrior(session: hit, id: Third);
        Phase07RecruitTests.Place(session: hit, id: Third, position: 0);
        hit.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Threat(session: hit, id: "hostile-1", x: 10_000);
        (decimal reach, decimal damage) = Approach(session: hit, id: Third, hostile: "hostile-1");
        reach.ShouldBeLessThanOrEqualTo(expected: 1400);
        reach.ShouldBeGreaterThan(expected: 1100);
        damage.ShouldBe(expected: 18);
    }

    /// <summary>E066: receipt replays, single deposits, quiet Steps and restored twins commit exactly once.</summary>
    [Fact]
    public void Phase07_E066_JobChangesAndDepositsCommitOnce()
    {
        FoundationSession session = Camp();
        (long berries, long club, _) = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 30);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        int events = Root(session: session).Camp.Events.Length;
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        (Phase07PaymentTests.Carried(session: session), Root(session: session).Camp.Events.Length, Marked(
                session: session).Length).ShouldBe(expected: (15L, events, 1));
        Phase07RecruitTests.Place(session: session, id: Third, position: StashX(session: session) + 10_000);
        session.Step(elapsedMilliseconds: 1000);
        QuietStepsKeepTheReturn(session: session);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession twin = Phase07CampSeamTests.Load(data: data);
        twin.CaptureRunSnapshot().ShouldBe(expected: data);
        Change(session: twin, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Marked(session: twin).ShouldBe(expected: [Third]);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            twin.Step(elapsedMilliseconds: 1000);
        }

        foreach (long id in new[] { berries, club })
        {
            Stashed(session: session, itemId: id).ShouldBeTrue();
            Location(session: twin, itemId: id).ShouldBe(expected: Location(session: session, itemId: id));
        }

        ImmutableArray<RunInventory.Item> items = session.Inventory.Items;
        events = Root(session: session).Camp.Events.Length;
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        session.Inventory.Items.ShouldBe(expected: items);
        Root(session: session).Camp.Events.Length.ShouldBe(expected: events);
    }

    /// <summary>E067: racing host and guest changes, lease orders and a cargo item taken before the deposit.</summary>
    [Fact]
    public void Phase07_E067_RacingChangesAndControlConverge()
    {
        SameTargetRaceChargesOnce();
        FoundationSession leased = Camp();
        _ = Phase06DeathTests.Join(session: leased);
        leased.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Second);
        _ = Phase07RecruitTests.Fund(session: leased, amount: 15);
        Change(session: leased, survivor: Second, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Controlled, false));
        Phase07PaymentTests.Carried(session: leased).ShouldBe(expected: 15);
        Marked(session: leased).ShouldBeEmpty();
        ChangeBeforeLeaseWaitsForRelease();
        FoundationSession taken = Camp();
        (long berries, long club, _) = Gatherer(session: taken);
        _ = Phase07RecruitTests.Fund(session: taken, amount: 15);
        Change(session: taken, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunInventory.Item shirt = taken.Inventory.Equipped(survivorId: Phase06MeleeTests.Owner,
                slot: "torso-clothing").ShouldNotBeNull();
        Phase06InventoryTests.Move(session: taken, source: taken.Inventory.Find(itemId: berries).ShouldNotBeNull(),
                target: RunItemTransfer.Container(definition: taken.Definitions.Items["IT-08"],
                        containerId: shirt.Id, x: 1, y: 0)).ShouldBeTrue();
        int count = taken.Inventory.Items.Length;
        taken.Step(elapsedMilliseconds: 1000);
        taken.Inventory.PathTo(itemId: berries).ShouldNotBeNull().IsCarriedBy(survivorId: Phase06MeleeTests.Owner)
                .ShouldBeTrue();
        Stashed(session: taken, itemId: club).ShouldBeTrue();
        taken.Inventory.Items.Length.ShouldBe(expected: count);
        taken.Inventory.Items.Select(selector: item => item.Id).Distinct().Count().ShouldBe(expected: count);
        Marked(session: taken).ShouldBeEmpty();
    }

    internal const string Second = "survivor-02";
    internal const string Third = "survivor-03";
    internal const string Fourth = "survivor-04";
    internal const string LeftWall = "left.wall.1";
    internal const string RightWall = "right.wall.1";

    /// <summary>
    /// Starts an authored "combat" camp, steps it once past its opening (as 07-10's helpers do) and puts the stash
    /// anchor at the local survivor's contact.
    /// </summary>
    internal static FoundationSession Camp(RunWorld? world = null)
    {
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor",
                world: world ?? RunWorld.Foundation, authoredCamp: true);
        session.Step(elapsedMilliseconds: 1000);
        Phase07RecruitTests.AtCamp(session: session);
        Phase07SafetyTests.DropWalks(session: session);
        return session;
    }

    /// <summary>Submits one job change with the given terms through the real camp command.</summary>
    internal static (RunCamp.Status, bool) Change(FoundationSession session, string survivor, string role, int price,
            long sequence, RunItemActions.Controller? controller = null)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            Role = role,
            Price = price,
        });
        return RunCampActions.Submit(session: session, controller: controller ?? Phase06MeleeTests.Control(),
                sequence: sequence, kind: "camp-role", request: request);
    }

    /// <summary>Reads the survivor's people activity record, or an empty Idle record when it has none.</summary>
    internal static RunCampPeople.Activity Activity(FoundationSession session, string id)
    {
        return Root(session: session).Camp.People.ActivityOf(survivorId: id) ?? new RunCampPeople.Activity(
                survivorId: id, kind: RunCampPeople.ActivityKind.Idle, targetId: null, stage: 0, reason: null,
                cargo: [], decidedAt: null);
    }

    /// <summary>Reads the committed job-change marker list.</summary>
    internal static ImmutableArray<string> Marked(FoundationSession session)
    {
        return Root(session: session).Camp.People.JobChanges;
    }

    /// <summary>Is true when the item sits directly in a stash cell.</summary>
    internal static bool Stashed(FoundationSession session, long itemId)
    {
        return session.Inventory.Find(itemId: itemId)?.Location is RunInventory.StashCell;
    }

    /// <summary>Reads the current publication under the inventory authority.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Gets the stash anchor's contact x, which equals the position of a survivor standing on it.</summary>
    internal static long StashX(FoundationSession session)
    {
        return Root(session: session).World.Anchors.Single(predicate: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)).Contact.X;
    }

    /// <summary>
    /// Seeds survivor-03 as a gatherer whose Gathering cargo is a 4-berry stack in its trousers, holding a club at
    /// condition 37.5 in its left hand and 10 arrows in its right hand.
    /// </summary>
    internal static (long berries, long club, long arrows) Gatherer(FoundationSession session, string id = Third)
    {
        long berries = Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 4, owner: id,
                slot: "legs").Id;
        long club = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: id,
                condition: 37.5m).Id;
        long arrows = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: id,
                quantity: 10).Id;
        Seed(session: session, id: id, role: "gatherer", kind: RunCampPeople.ActivityKind.Gathering,
                cargo: [berries]);
        return (berries, club, arrows);
    }

    /// <summary>Seeds one survivor's role and activity record through a snapshot edit.</summary>
    internal static void Seed(FoundationSession session, string id, string role, RunCampPeople.ActivityKind kind,
            IEnumerable<long> cargo, string? target = null)
    {
        Phase07RecruitTests.Edit(session: session, edit: root =>
        {
            Phase07SafetyTests.Survivor(root: root, id: id)["Role"] = role;
            JsonArray rows = Phase07SafetyTests.Activities(root: root);
            JsonNode? previous = rows.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(
                    x: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), y: id));
            if (previous is not null)
            {
                _ = rows.Remove(item: previous);
            }

            rows.Add(item: Phase07SafetyTests.ActivityRow(id: id, kind: kind, target: target, cargo: cargo));
        });
    }

    /// <summary>Lists the definitions of the survivor's equipped clothing in ID order.</summary>
    internal static string[] Outfit(FoundationSession session, string survivorId)
    {
        return [.. session.Inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                item.Location is RunInventory.Equipment { Slot: "torso-clothing" or "legs" or "boots" })
                .Select(selector: item => item.DefinitionId).Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Removes every direct stash item of the given definitions through the inventory edit seam.</summary>
    internal static void Withdraw(FoundationSession session, IEnumerable<string> definitions)
    {
        foreach (string definition in definitions.Where(predicate: id => RunStash.StashQuantity(
                inventory: session.Inventory, definitionId: id) > 0))
        {
            session.TryEditInventory(edit: (inventory, _, _) => RunStash.RemoveFromStash(inventory: inventory,
                    definitionId: definition, quantity: RunStash.StashQuantity(inventory: inventory,
                            definitionId: definition))).ShouldBeTrue(customMessage: definition);
        }
    }

    /// <summary>
    /// Removes the stash's body gear (protection and storage) so a survivor standing at the stash has no 07-15
    /// equipment upgrade to take there.
    /// </summary>
    internal static void NoUpgrades(FoundationSession session)
    {
        ImmutableArray<string> body = [.. RunDefinitions.EquipmentSlots.Where(predicate: slot =>
                !RunCombatRefill.Hands.Contains(item: slot, equalityComparer: StringComparer.Ordinal))];
        Withdraw(session: session, definitions: [.. session.Inventory.Items.Where(predicate: item =>
                item.Location is RunInventory.StashCell && body.Contains(item: session.Definitions.Items[
                        item.DefinitionId].Slot ?? string.Empty, equalityComparer: StringComparer.Ordinal))
                .Select(selector: item => item.DefinitionId).Distinct(comparer: StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Seeds a real Stage 0 hauling trip (07-19) toward a money pile at +60 000 whose stack the survivor reserves, so
    /// real hauling keeps the record Hauling while it walks there; returns the reserved item ID.
    /// </summary>
    internal static long HaulingTrip(FoundationSession session, string id, string role)
    {
        const string Pile = "test.haul.pile";
        long item = Phase07HaulTests.Pile(session: session, pileId: Pile, x: 60_000, items: [("IT-01", 5)])[0];
        Seed(session: session, id: id, role: role, kind: RunCampPeople.ActivityKind.Hauling, cargo: [], target: Pile);
        Phase07RecruitTests.Edit(session: session, edit: root => Phase07SafetyTests.People(root: root,
                name: "Reservations").Add(item: JsonNode.Parse(json: FormattableString.Invariant(formattable:
                        $$"""{"ItemId":{{item}},"SurvivorId":"{{id}}","Quantity":5}"""))));
        return item;
    }

    /// <summary>Removes every direct stash food item so no survivor at the stash is topped up with food.</summary>
    internal static void NoFood(FoundationSession session)
    {
        Withdraw(session: session, definitions: session.Definitions.Food.Keys.Order(comparer: StringComparer.Ordinal));
    }

    /// <summary>Creates stash stock of one definition, stacks first, through the inventory edit seam.</summary>
    internal static void Stock(FoundationSession session, string definition, int quantity)
    {
        session.TryEditInventory(edit: (inventory, definitions, _) => RunStash.DepositNew(inventory: inventory,
                definitions: definitions, definitionId: definition, quantity: quantity)).ShouldBeTrue();
    }

    /// <summary>Asserts a WaitingForEquipment record and People row with TargetId null.</summary>
    internal static void ExpectWaiting(FoundationSession session, string id)
    {
        RunCampPeople.Activity activity = Activity(session: session, id: id);
        activity.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.WaitingForEquipment);
        activity.TargetId.ShouldBeNull();
        JsonElement row = Phase07SafetyTests.Person(session: session, id: id);
        row.GetProperty(propertyName: "Activity").GetString().ShouldBe(expected: "WaitingForEquipment");
        row.GetProperty(propertyName: "TargetId").ValueKind.ShouldBe(expected: JsonValueKind.Null);
    }

    /// <summary>Gives the survivor a club in its left hand and the melee-warrior role; returns the club's ID.</summary>
    internal static long Warrior(FoundationSession session, string id)
    {
        long club = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: id).Id;
        Phase07RecruitTests.Assign(session: session, role: "melee-warrior", ids: id);
        return club;
    }

    /// <summary>Builds one seeded defense row at ground level; a destroyed row has health 0.</summary>
    internal static RunWorld.Defense Wall(string id, long x, bool completed = true, bool living = true,
            bool isWall = true)
    {
        return new RunWorld.Defense(id: id, contact: new RunWorld.Point(x: x, y: 0), completed: completed,
                living: living, isWall: isWall, health: living ? 100 : 0);
    }

    /// <summary>Replaces the world's defense rows through the world replacement seam.</summary>
    internal static void Walls(FoundationSession session, IEnumerable<RunWorld.Defense> defenses)
    {
        session.TryReplaceRunWorld(candidate: Root(session: session).World.WithDefenses(defenses: [.. defenses]))
                .ShouldBeTrue();
    }

    /// <summary>Gets an authored camp structure's x in subunits.</summary>
    internal static long SiteX(FoundationSession session, string id)
    {
        return Root(session: session).Camp.Sites.Structures.Single(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: id)).X;
    }

    /// <summary>Asserts a Guarding record and People row with the given target.</summary>
    internal static void ExpectGuarding(FoundationSession session, string id, string? target)
    {
        RunCampPeople.Activity activity = Activity(session: session, id: id);
        activity.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Guarding);
        activity.TargetId.ShouldBe(expected: target);
        JsonElement row = Phase07SafetyTests.Person(session: session, id: id);
        row.GetProperty(propertyName: "Activity").GetString().ShouldBe(expected: "Guarding");
        row.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: target);
    }

    /// <summary>
    /// Steps 1 000 ms at a time while the survivor has a camp intent, checking that each Step moves it exactly its
    /// walk speed times its live load speed with no sprint, then checks it stands within 3 u of the spot.
    /// </summary>
    internal static void WalkToPost(FoundationSession session, string id, decimal spot)
    {
        for (int step = 0; step < 200 && Phase07SafetyTests.Intent(session: session, id: id) != 0; step++)
        {
            Moved(session: session, id: id, milliseconds: 1000);
        }

        Phase07SafetyTests.Intent(session: session, id: id).ShouldBe(expected: 0);
        Math.Abs(value: Phase07SafetyTests.Position(session: session, id: id) - spot)
                .ShouldBeLessThanOrEqualTo(expected: 3000);
    }

    /// <summary>
    /// Steps 100 ms at a time until the stand-in is hit, checking each Step's displacement against the intent and
    /// the live walk speed; returns the contact distance and the damage dealt at the first hit.
    /// </summary>
    internal static (decimal distance, decimal damage) Approach(FoundationSession session, string id, string hostile)
    {
        decimal health = Phase07SafetyTests.Find(root: Root(session: session), id: hostile).Health;
        for (int step = 0; step < 300; step++)
        {
            Moved(session: session, id: id, milliseconds: 100);
            RunPopulation.Survivor target = Phase07SafetyTests.Find(root: Root(session: session), id: hostile);
            if (target.Health < health)
            {
                return (Math.Abs(value: target.PositionSubunitsExact
                        - Phase07SafetyTests.Position(session: session, id: id)), health - target.Health);
            }

            Activity(session: session, id: id).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Defending);
        }

        throw new ShouldAssertException(message: "The stand-in was never hit.");
    }

    /// <summary>Steps once and checks the displacement equals the prior intent times the live walk speed.</summary>
    internal static void Moved(FoundationSession session, string id, long milliseconds)
    {
        FoundationSession.RunPublication before = Root(session: session);
        int direction = before.Camp.IntentFor(survivorId: id)?.Direction ?? 0;
        decimal speed = before.Definitions.Locomotion.WalkSpeed * RunLocomotion.Load(inventory: before.Inventory,
                definitions: before.Definitions, survivorId: id).Speed;
        session.Step(elapsedMilliseconds: milliseconds);
        RunPopulation.Survivor after = Phase07SafetyTests.Find(root: Root(session: session), id: id);
        (after.PositionSubunitsExact - Phase07SafetyTests.Find(root: before, id: id).PositionSubunitsExact)
                .ShouldBe(expected: direction * speed * milliseconds);
        after.SprintFence.ShouldBeNull();
    }

    /// <summary>Lists one role's essential groups as plain arrays.</summary>
    internal static string[][] Essentials(RunDefinitions definitions, string role)
    {
        return [.. RunCampDuty.Roles.Essentials(definitions: definitions, role: role)
                .Select(selector: group => group.ToArray())];
    }

    /// <summary>Lists the survivor's missing essential groups in the current publication.</summary>
    internal static string[][] Missing(FoundationSession session, RunPopulation.Survivor survivor)
    {
        return [.. RunCampDuty.Roles.Missing(inventory: session.Inventory, definitions: session.Definitions,
                survivor: survivor).Select(selector: group => group.ToArray())];
    }

    /// <summary>Calls Roles.Decide directly over the current publication with the survivor's current record.</summary>
    internal static RunCampPolicy.Outcome? Decide(FoundationSession session, string id)
    {
        FoundationSession.RunPublication root = Root(session: session);
        var context = new RunCampPolicy.Context(candidate: RunCampPolicy.Of(root: root), interval: new RunCamp.Interval(
                previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds, definitions: root.Definitions),
                night: root.Camp.Clock.Night, nightfallAt: null);
        return RunCampDuty.Roles.Decide(context: context, survivor: Phase07SafetyTests.Find(root: root, id: id),
                activity: Activity(session: session, id: id));
    }

    private static RunInventory.Location? Location(FoundationSession session, long itemId)
    {
        return session.Inventory.Find(itemId: itemId)?.Location;
    }

    private static RunInventory.Location? Location(FoundationSession.RunPublication root, long itemId)
    {
        return root.Inventory.Find(itemId: itemId)?.Location;
    }

    /// <summary>Creates one item in a cell of the given container through the inventory edit seam.</summary>
    private static long Store(FoundationSession session, string definitionId, int quantity, long containerId, int x,
            int y)
    {
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        var item = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: rule.MaximumCondition, location: RunItemTransfer.Container(
                        definition: rule, containerId: containerId, x: x, y: y), storageGrid: rule.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        return item.Id;
    }

    /// <summary>E061: a marked survivor 4 000 subunits from the anchor deposits; one 4 001 away returns.</summary>
    private static void DepositReachIsInclusive()
    {
        FoundationSession session = Camp();
        long anchor = StashX(session: session);
        (_, long near, _) = Gatherer(session: session, id: Third);
        (_, long far, _) = Gatherer(session: session, id: Fourth);
        _ = Phase07RecruitTests.Fund(session: session, amount: 30);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Change(session: session, survivor: Fourth, role: "hunter", price: 15, sequence: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RecruitTests.Place(session: session, id: Third, position: anchor + 4000);
        Phase07RecruitTests.Place(session: session, id: Fourth, position: anchor + 4001);
        session.Step(elapsedMilliseconds: 1000);
        Stashed(session: session, itemId: near).ShouldBeTrue();
        Stashed(session: session, itemId: far).ShouldBeFalse();
        Activity(session: session, id: Fourth).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Returning);
        Marked(session: session).ShouldBe(expected: [Fourth]);
    }

    /// <summary>E061: a warrior 3 000 subunits from its spot is at its post; one 3 001 away walks toward it.</summary>
    private static void GuardSpotIsInclusive()
    {
        FoundationSession session = Camp();
        _ = Warrior(session: session, id: Third);
        _ = Warrior(session: session, id: Fourth);
        Phase07RecruitTests.Place(session: session, id: Third, position: 3000);
        Phase07RecruitTests.Place(session: session, id: Fourth, position: -3001);
        session.Step(elapsedMilliseconds: 1000);
        ExpectGuarding(session: session, id: Third, target: null);
        ExpectGuarding(session: session, id: Fourth, target: null);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 0);
        Phase07SafetyTests.Intent(session: session, id: Fourth).ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Position(session: session, id: Third).ShouldBe(expected: 3000);
        ExpectGuarding(session: session, id: Third, target: null);
    }

    /// <summary>E062: hunter to warrior-archer keeps bow and arrows, hunter to melee-warrior deposits both.</summary>
    private static void GearSplitsByRole()
    {
        FoundationSession session = Camp();
        var gear = new Dictionary<string, (long bow, long arrows, long pack, long food)>(
                comparer: StringComparer.Ordinal);
        foreach (string id in new[] { Third, Fourth })
        {
            long bow = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: id).Id;
            long arrows = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: id,
                    quantity: 10).Id;
            long pack = Phase06MeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: id).Id;
            long food = Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 3, owner: id,
                    slot: "backpack").Id;
            gear[id] = (bow, arrows, pack, food);
        }

        Phase07RecruitTests.Assign(session: session, role: "hunter", ids: [Third, Fourth]);
        _ = Phase07RecruitTests.Fund(session: session, amount: 30);
        Change(session: session, survivor: Third, role: "warrior-archer", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Change(session: session, survivor: Fourth, role: "melee-warrior", price: 15, sequence: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Step(elapsedMilliseconds: 1000);
        Location(session: session, itemId: gear[Third].bow).ShouldBe(expected: new RunInventory.Equipment(
                survivorId: Third, slot: "left-hand"));
        Location(session: session, itemId: gear[Third].arrows).ShouldBe(expected: new RunInventory.Equipment(
                survivorId: Third, slot: "right-hand"));
        Stashed(session: session, itemId: gear[Fourth].bow).ShouldBeTrue();
        Stashed(session: session, itemId: gear[Fourth].arrows).ShouldBeTrue();
        foreach (string id in new[] { Third, Fourth })
        {
            Outfit(session: session, survivorId: id).ShouldBe(expected: ["IT-11", "IT-12", "IT-17"]);
            Location(session: session, itemId: gear[id].pack).ShouldBe(expected: new RunInventory.Equipment(
                    survivorId: id, slot: "backpack"));
            Location(session: session, itemId: gear[id].food).ShouldBeOfType<RunInventory.ContainerCell>()
                    .ContainerId.ShouldBe(expected: gear[id].pack);
        }

        Marked(session: session).ShouldBeEmpty();
    }

    /// <summary>E063: a role whose essentials neither it nor the stash holds waits and creates nothing.</summary>
    private static void EmptyStashWaitsWithoutCreating(string role, IEnumerable<string> essentials)
    {
        FoundationSession session = Camp();
        Withdraw(session: session, definitions: essentials);
        NoUpgrades(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: role, price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        long next = session.Inventory.NextItemId;
        RunInventory.Item[] stash = [.. session.Inventory.Items.Where(predicate: item =>
                item.Location is RunInventory.StashCell)];
        ImmutableArray<RunInventory.Item> carried = session.Inventory.CarriedBy(survivorId: Third);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            ExpectWaiting(session: session, id: Third);
            Phase06MeleeTests.Survivor(session: session, id: Third).Role.ShouldBe(expected: role);
        }

        session.Inventory.NextItemId.ShouldBe(expected: next);
        session.Inventory.Items.Where(predicate: item => item.Location is RunInventory.StashCell).ToArray()
                .ShouldBe(expected: stash);
        session.Inventory.CarriedBy(survivorId: Third).ShouldBe(expected: carried);
    }

    /// <summary>E063: a listed cargo ID the survivor no longer carries is dropped and no item moves.</summary>
    private static void VanishedCargoIsDropped()
    {
        FoundationSession session = Camp();
        Phase07GatherTests.Barren(session: session);
        NoUpgrades(session: session);
        long money = Phase07RecruitTests.Fund(session: session, amount: 5).Id;
        Seed(session: session, id: Third, role: "gatherer", kind: RunCampPeople.ActivityKind.Depositing,
                cargo: [money]);
        Phase07RecruitTests.Edit(session: session, edit: root =>
                Phase07CampSeamTests.Section(root: root, name: "People")["JobChanges"] = new JsonArray(Third));
        Marked(session: session).ShouldBe(expected: [Third]);
        ImmutableArray<RunInventory.Item> items = session.Inventory.Items;
        session.Step(elapsedMilliseconds: 1000);
        Marked(session: session).ShouldBeEmpty();
        RunCampPeople.Activity activity = Activity(session: session, id: Third);
        activity.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        activity.Cargo.ShouldBeEmpty();
        session.Inventory.Items.ShouldBe(expected: items);
    }

    /// <summary>E064: Returning, then the deposit, then Guarding; never Guarding while the marker owes.</summary>
    private static void ReturnDepositThenGuard()
    {
        FoundationSession session = Camp();
        (long berries, long club, long arrows) = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "melee-warrior", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunCampPolicy.Outcome here = Decide(session: session, id: Third).ShouldNotBeNull();
        (here.Activity.Kind, here.TargetX).ShouldBe(expected: (RunCampPeople.ActivityKind.Depositing, (long?)null));
        long anchor = StashX(session: session);
        Phase07RecruitTests.Place(session: session, id: Third, position: anchor + 10_000);
        RunCampPolicy.Outcome away = Decide(session: session, id: Third).ShouldNotBeNull();
        (away.Activity.Kind, away.TargetX).ShouldBe(expected: (RunCampPeople.ActivityKind.Returning, (long?)anchor));
        var kinds = new List<RunCampPeople.ActivityKind>();
        for (int step = 0; step < 6; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            RunCampPeople.ActivityKind kind = Activity(session: session, id: Third).Kind;
            (kind == RunCampPeople.ActivityKind.Guarding && !Marked(session: session).IsEmpty).ShouldBeFalse();
            kinds.Add(item: kind);
        }

        RunCampPeople.ActivityKind[] expected =
        [
            RunCampPeople.ActivityKind.Returning, RunCampPeople.ActivityKind.Returning,
            RunCampPeople.ActivityKind.Idle, RunCampPeople.ActivityKind.Guarding,
        ];
        kinds.Take(count: 4).ShouldBe(expected: expected);
        Stashed(session: session, itemId: berries).ShouldBeTrue();
        Stashed(session: session, itemId: arrows).ShouldBeTrue();
        Location(session: session, itemId: club).ShouldBe(expected: new RunInventory.Equipment(survivorId: Third,
                slot: "left-hand"));
    }

    /// <summary>E064: cargo merges before obsolete gear, each in ascending item ID.</summary>
    private static void CargoBeforeGearInIdOrder()
    {
        FoundationSession session = Camp();
        long partialArrows = Phase07SaleTests.DirectStash(session: session, definitionId: "IT-02").Min(
                selector: item => item.Id);
        long partialBerries = Phase07SaleTests.DirectStash(session: session, definitionId: "IT-08").Min(
                selector: item => item.Id);
        session.TryEditInventory(edit: (inventory, _, _) => RunStash.RemoveFromStash(inventory: inventory,
                definitionId: "IT-02", quantity: 2)).ShouldBeTrue();
        session.TryEditInventory(edit: (inventory, _, _) => RunStash.RemoveFromStash(inventory: inventory,
                definitionId: "IT-08", quantity: 1)).ShouldBeTrue();
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: Third);
        long first = Phase07SaleTests.Carry(session: session, definitionId: "IT-02", quantity: 3, owner: Third,
                slot: "backpack").Id;
        long second = Phase07SaleTests.Carry(session: session, definitionId: "IT-02", quantity: 3, owner: Third,
                slot: "backpack", x: 1).Id;
        long[] cargo =
        [
            Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 2, owner: Third,
                    slot: "backpack", x: 2).Id,
            Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 2, owner: Third,
                    slot: "backpack", x: 3).Id,
            Phase07SaleTests.Carry(session: session, definitionId: "IT-02", quantity: 2, owner: Third,
                    slot: "backpack", x: 2, y: 1).Id,
        ];
        Seed(session: session, id: Third, role: "hunter", kind: RunCampPeople.ActivityKind.Hunting, cargo: cargo);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "melee-warrior", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Find(itemId: partialBerries).ShouldNotBeNull().Quantity.ShouldBe(expected: 10);
        session.Inventory.Find(itemId: cargo[0]).ShouldNotBeNull().Quantity.ShouldBe(expected: 3);
        Stashed(session: session, itemId: cargo[0]).ShouldBeTrue();
        session.Inventory.Find(itemId: cargo[1]).ShouldBeNull();
        session.Inventory.Find(itemId: partialArrows).ShouldNotBeNull().Quantity.ShouldBe(expected: 30);
        session.Inventory.Find(itemId: cargo[2]).ShouldBeNull();
        session.Inventory.Find(itemId: first).ShouldNotBeNull().Quantity.ShouldBe(expected: 6);
        Stashed(session: session, itemId: first).ShouldBeTrue();
        session.Inventory.Find(itemId: second).ShouldBeNull();
    }

    /// <summary>E064: a threatened marked civilian flees first and deposits once the flight ends (D-17).</summary>
    private static void FleeBeforeDeposit()
    {
        FoundationSession session = Camp();
        (long berries, long club, _) = Gatherer(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: StashX(session: session) - 5000);
        session.Step(elapsedMilliseconds: 1000);
        RunCampPeople.Activity fleeing = Activity(session: session, id: Third);
        fleeing.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Fleeing);
        fleeing.Cargo.ShouldBe(expected: [berries]);
        Marked(session: session).ShouldBe(expected: [Third]);
        Stashed(session: session, itemId: berries).ShouldBeFalse();
        Stashed(session: session, itemId: club).ShouldBeFalse();
        Root(session: session).Camp.Events.Count(predicate: item => item.Kind == RunCamp.EventKind.InterruptedDanger
                && StringComparer.Ordinal.Equals(x: item.Subject, y: Third)).ShouldBe(expected: 1);
        session.TryReplaceRunWorld(candidate: Root(session: session).World.WithHostiles(hostiles: []))
                .ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Stashed(session: session, itemId: berries).ShouldBeTrue();
        Stashed(session: session, itemId: club).ShouldBeTrue();
        Marked(session: session).ShouldBeEmpty();
    }

    /// <summary>E064: two depositors merge into a 7-berry stack in ordinal survivor order.</summary>
    private static void DepositorsInOrdinalOrder()
    {
        FoundationSession session = Camp();
        Stock(session: session, definition: "IT-08", quantity: 7);
        long stack = Phase07SaleTests.DirectStash(session: session, definitionId: "IT-08").Single(predicate: item =>
                item.Quantity == 7).Id;
        long third = Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 2, owner: Third,
                slot: "legs").Id;
        long fourth = Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 2, owner: Fourth,
                slot: "legs").Id;
        Seed(session: session, id: Third, role: "gatherer", kind: RunCampPeople.ActivityKind.Gathering,
                cargo: [third]);
        Seed(session: session, id: Fourth, role: "gatherer", kind: RunCampPeople.ActivityKind.Gathering,
                cargo: [fourth]);
        _ = Phase07RecruitTests.Fund(session: session, amount: 10);
        Change(session: session, survivor: Fourth, role: "unassigned", price: 5, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Change(session: session, survivor: Third, role: "unassigned", price: 5, sequence: 2)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Marked(session: session).ShouldBe(expected: [Third, Fourth]);
        session.Step(elapsedMilliseconds: 1000);
        session.Inventory.Find(itemId: stack).ShouldNotBeNull().Quantity.ShouldBe(expected: 10);
        session.Inventory.Find(itemId: third).ShouldBeNull();
        session.Inventory.Find(itemId: fourth).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
        Stashed(session: session, itemId: fourth).ShouldBeTrue();
    }

    /// <summary>E065: a small-pouch cargo moves with its contents, and the club keeps its 37.5 condition.</summary>
    private static void NestedCargoKeepsIdentity()
    {
        FoundationSession session = Camp();
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-23", slot: "backpack", owner: Third);
        long pouch = Phase07SaleTests.Carry(session: session, definitionId: "IT-22", quantity: 1, owner: Third,
                slot: "backpack").Id;
        long berries = Store(session: session, definitionId: "IT-08", quantity: 3, containerId: pouch, x: 1, y: 1);
        long club = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: Third,
                condition: 37.5m).Id;
        Seed(session: session, id: Third, role: "gatherer", kind: RunCampPeople.ActivityKind.Gathering,
                cargo: [pouch]);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        var before = session.Inventory.Items.ToDictionary(keySelector: item => item.Id);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 1000);
        Stashed(session: session, itemId: pouch).ShouldBeTrue();
        Stashed(session: session, itemId: club).ShouldBeTrue();
        Location(session: session, itemId: berries).ShouldBe(expected: before[berries].Location);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        session.Inventory.Items.Length.ShouldBe(expected: before.Count);
        foreach (RunInventory.Item item in session.Inventory.Items)
        {
            RunInventory.Item old = before[item.Id];
            (item.DefinitionId, item.Quantity, item.Condition).ShouldBe(expected: (old.DefinitionId, old.Quantity,
                    old.Condition));
        }

        session.Inventory.Find(itemId: club).ShouldNotBeNull().Condition.ShouldBe(expected: 37.5m);
    }

    /// <summary>E066: Step(0) and an unrelated publish keep the marker, the return record and its intent.</summary>
    private static void QuietStepsKeepTheReturn(FoundationSession session)
    {
        RunCampPeople.Activity returning = Activity(session: session, id: Third);
        returning.Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Returning);
        int intent = Phase07SafetyTests.Intent(session: session, id: Third);
        intent.ShouldBe(expected: -1);
        session.Step(elapsedMilliseconds: 0);
        Activity(session: session, id: Third).ShouldBe(expected: returning);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: intent);
        Marked(session: session).ShouldBe(expected: [Third]);
        _ = Phase07RecruitTests.Fund(session: session, amount: 1, x: 1);
        Activity(session: session, id: Third).ShouldBe(expected: returning);
        Phase07SafetyTests.Intent(session: session, id: Third).ShouldBe(expected: intent);
        Marked(session: session).ShouldBe(expected: [Third]);
    }

    /// <summary>E067: host and guest changing one survivor at once commit exactly one charge and one marker.</summary>
    private static void SameTargetRaceChargesOnce()
    {
        FoundationSession session = Camp();
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15, owner: Second);
        FoundationSession.RunPublication before = Root(session: session);
        RunCamp.Status host = RunCamp.Status.Rejected;
        RunCamp.Status other = RunCamp.Status.Rejected;
        Phase06InventoryTests.Race(first: () =>
        {
            host = Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1).Item1;
            return host == RunCamp.Status.Accepted;
        }, second: () =>
        {
            other = Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1,
                    controller: guest).Item1;
            return other == RunCamp.Status.Accepted;
        }).ShouldBe(expected: 1);
        new[] { host, other }.Order().ShouldBe(expected: [RunCamp.Status.Accepted, RunCamp.Status.NotEligible]);
        (Phase07PaymentTests.Carried(session: session) + Phase07PaymentTests.Carried(session: session,
                survivorId: Second)).ShouldBe(expected: 15);
        Phase07PaymentTests.Carried(session: session, survivorId: host == RunCamp.Status.Accepted ? Second
                : Phase06MeleeTests.Owner).ShouldBe(expected: 15);
        Phase07RecruitTests.NewEvents(before: before, after: Root(session: session)).Count(predicate: row =>
                row.kind == RunCamp.EventKind.JobAssigned).ShouldBe(expected: 1);
        Marked(session: session).ShouldBe(expected: [Third]);
    }

    /// <summary>E067: a change made before the lease waits untouched until the guest leaves, then deposits.</summary>
    private static void ChangeBeforeLeaseWaitsForRelease()
    {
        FoundationSession session = Camp();
        (long berries, long club, _) = Gatherer(session: session, id: Second);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Second, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        _ = Phase06DeathTests.Join(session: session);
        session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Second);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Phase06MeleeTests.Survivor(session: session, id: Second).Role.ShouldBe(expected: "hunter");
            Marked(session: session).ShouldBe(expected: [Second]);
            Activity(session: session, id: Second).Cargo.ShouldBe(expected: [berries]);
            Stashed(session: session, itemId: berries).ShouldBeFalse();
            Stashed(session: session, itemId: club).ShouldBeFalse();
        }

        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Stashed(session: session, itemId: berries).ShouldBeTrue();
        Stashed(session: session, itemId: club).ShouldBeTrue();
        Marked(session: session).ShouldBeEmpty();
    }
}
