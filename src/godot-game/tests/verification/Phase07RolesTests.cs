using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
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
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        Change(session: session, survivor: Third, role: "hunter", price: 15, sequence: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        session.Step(elapsedMilliseconds: 1000);
        ExpectWaiting(session: session, id: Third);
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
        long reserved = Phase07SafetyTests.StashItem(session: session);
        Seed(session: session, id: Third, role: "hunter", kind: RunCampPeople.ActivityKind.Hauling, cargo: []);
        Phase07RecruitTests.Edit(session: session, edit: root => Phase07SafetyTests.People(root: root,
                name: "Reservations").Add(item: Phase07SafetyTests.ReservationRow(item: reserved, id: Third)));
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Activity(session: session, id: Third).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Hauling);
            Root(session: session).Camp.People.Reservations.Single().ItemId.ShouldBe(expected: reserved);
        }
    }

    internal const string Third = "survivor-03";
    internal const string Fourth = "survivor-04";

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
}
