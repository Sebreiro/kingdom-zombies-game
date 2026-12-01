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
/// Proves real hunting (spec R06, AC-09): a hunter with a usable bow and real arrows stands 12 u ± 3 u from a living
/// animal in range, shoots through the common bow path, collects exactly the meat the animal owned from its carcass
/// pile and delivers it to the stash, and the seven R06 edges E033 to E039.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07HuntTests
{
    /// <summary>One hunter walks to its stance, kills a rabbit with one arrow and delivers its 2 meat units.</summary>
    [Fact]
    public void HuntTracer_OneHunter_KillsCollectsAndDeliversOneRabbit()
    {
        (FoundationSession session, long meat) = Tracer();
        long next = session.Inventory.NextItemId;
        int stash = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat);
        Stepped(session: session);
        ExpectRow(session: session, kind: "Hunting", target: Rabbit);
        Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 1);
        decimal stamina = Phase07SafetyTests.Find(root: Root(session: session), id: Worker).Stamina;
        while (Activity(session: session, survivorId: Worker).Stage == 0)
        {
            Stepped(session: session);
            ExpectRow(session: session, kind: "Hunting", target: Rabbit);
            Phase07WildlifeTests.Animals(session: session).Single().X.ShouldBe(expected: 40_000);
            Phase07SafetyTests.Position(session: session, id: Worker).ShouldBeLessThanOrEqualTo(expected: 31_000);
        }

        Phase07SafetyTests.Position(session: session, id: Worker).ShouldBe(expected: 25_000);
        Arrows(session: session, survivorId: Worker).ShouldBe(expected: 1);
        Hand(session: session, survivorId: Worker).ShouldBe(expected: 29);
        Phase07SafetyTests.Find(root: Root(session: session), id: Worker).Stamina.ShouldBe(expected: stamina - 6);
        Stepped(session: session);
        Root(session: session).Combat.Impacts.Where(predicate: impact => impact.Kind == RunProjectiles.Kind.Wildlife)
                .Select(selector: impact => impact.Damage).ShouldBe(expected: [15m]);
        Phase07WildlifeTests.Animals(session: session).ShouldBeEmpty();
        Pile(session: session, pileId: Carcass).ShouldBe(expected: [(meat, 2)]);
        ExpectRow(session: session, kind: "Hunting", target: Carcass);
        Reservations(session: session).ShouldBe(expected: [(meat, Worker, 2)]);
        CollectAndDeliver(session: session, meat: meat, stash: stash);
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>A Stage 2 capture with its reservation restores byte-identically and delivers alike.</summary>
    [Fact]
    public void HuntState_CaptureRestore_KeepsReservationAndStage()
    {
        (FoundationSession session, long meat) = Tracer();
        int stash = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat);
        while (Activity(session: session, survivorId: Worker).Stage != 2)
        {
            Stepped(session: session);
        }

        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession fresh = Hunting();
        fresh.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        fresh.CaptureRunSnapshot().ShouldBe(expected: captured);
        Reservations(session: fresh).ShouldBe(expected: [(meat, Worker, 2)]);
        Activity(session: fresh, survivorId: Worker).TargetId.ShouldBe(expected: Carcass);
        CollectAndDeliver(session: fresh, meat: meat, stash: stash);
    }

    internal const string Worker = Phase07SafetyTests.Worker;
    internal const string Third = "survivor-03";
    internal const string Meat = "IT-10";
    internal const string Rabbit = "right.wildlife.1.d1.rabbit.1";
    internal const string Carcass = "carcass." + Rabbit;
    internal const long ParkX = 200_000;

    /// <summary>
    /// Starts an authored camp whose living wildlife caps are 0 (plus the given content edits), runs its opening Step
    /// and removes the stash's body gear, so no animal appears and no survivor takes an equipment upgrade there.
    /// </summary>
    internal static FoundationSession Hunting(IEnumerable<string>? destroyedPortals = null,
            params (string path, string oldValue, string newValue)[] edits)
    {
        (string path, string oldValue, string newValue)[] all = [.. Phase07WildlifeTests.Cap(cap: 0), .. edits];
        RunDefinitions definitions = Phase07WildlifeTests.Configured(edits: all);
        var session = new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation, definitions: definitions, authoredCamp: true,
                destroyedPortals: destroyedPortals);
        session.Step(elapsedMilliseconds: 0);
        Phase07RolesTests.NoUpgrades(session: session);
        return session;
    }

    /// <summary>Moves every unleased ordinary NPC except the kept ones beyond the active right.portal.2 face.</summary>
    internal static void Park(FoundationSession session, params string[] keep)
    {
        FoundationSession.RunPublication root = Root(session: session);
        string[] parked = [.. root.Population.Ordinary().Select(selector: survivor => survivor.Id)
                .Where(predicate: id => !keep.Contains(value: id, comparer: StringComparer.Ordinal)
                        && !root.Population.Leases.Any(predicate: lease => Phase07SafetyTests.Same(
                                left: lease.SurvivorId, right: id)))];
        Phase07SafetyTests.Seed(session: session, edit: json =>
        {
            foreach (string id in parked)
            {
                Phase07SafetyTests.Move(root: json, id: id, x: ParkX);
            }
        });
    }

    /// <summary>
    /// Makes the survivor a hunter at x with a bow of the given Condition in its left hand, the given arrows in its
    /// right hand (none when 0) and a 3-berry food reserve; returns the bow's item ID.
    /// </summary>
    internal static long Hunter(FoundationSession session, string survivorId, decimal x, int arrows = 30,
            decimal? bowCondition = null)
    {
        Phase07ReservesTests.Place(session: session, survivorId: survivorId, x: x, role: "hunter");
        long bow = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: survivorId,
                condition: bowCondition).Id;
        if (arrows > 0)
        {
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: survivorId,
                    quantity: arrows);
        }

        _ = Phase07ReservesTests.Carry(session: session, survivorId: survivorId, definitionId: "IT-08", quantity: 3);
        return bow;
    }

    /// <summary>
    /// Seeds a living rabbit (15) or deer (40) at x by snapshot edit and, with meat, mints its 2 or 5 meat units into
    /// its body; returns the first meat item ID, or 0 without meat.
    /// </summary>
    internal static long Animal(FoundationSession session, string id, string species, decimal x, bool withMeat = true)
    {
        string zone = id[..id.IndexOf(value: ".d", comparisonType: StringComparison.Ordinal)];
        decimal health = species is "rabbit" ? 15 : 40;
        var row = new JsonObject
        {
            ["Id"] = id,
            ["Species"] = species,
            ["Zone"] = zone,
            ["Day"] = 1,
            ["X"] = x,
            ["Facing"] = -1,
            ["Health"] = health,
        };
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07CampSeamTests.Rows(root: root,
                section: "Resources", name: "Animals").Add(item: row.DeepClone()));
        if (!withMeat)
        {
            return 0;
        }

        long first = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                definition: definitions.Items[definitions.Camp.Wildlife.MeatItemId],
                quantity: species is "rabbit" ? 2 : 5, location: new RunInventory.AnimalBody(animalId: id)))
                .ShouldBeTrue();
        return first;
    }

    /// <summary>Reads the survivor's people record, or an empty Idle record when it has none.</summary>
    internal static RunCampPeople.Activity Activity(FoundationSession session, string survivorId)
    {
        return Phase07ReservesTests.Activity(session: session, survivorId: survivorId);
    }

    /// <summary>Lists the people reservations as (item, survivor, quantity).</summary>
    internal static (long item, string survivor, int quantity)[] Reservations(FoundationSession session)
    {
        return [.. Root(session: session).Camp.People.Reservations.Select(selector: row =>
                (row.ItemId, row.SurvivorId, row.Quantity))];
    }

    /// <summary>Counts every meat unit anywhere in the inventory.</summary>
    internal static int MeatTotal(FoundationSession session)
    {
        return session.Inventory.Items.Where(predicate: item => Phase07SafetyTests.Same(left: item.DefinitionId,
                right: Meat)).Sum(selector: item => item.Quantity);
    }

    /// <summary>Reads the current publication under the inventory authority.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Steps once (1 000 ms by default) and checks that the revision rose by exactly 1.</summary>
    internal static void Stepped(FoundationSession session, long elapsed = 1000)
    {
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: elapsed);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
    }

    /// <summary>Lists a pile's items as (ID, quantity) in ascending ID.</summary>
    internal static (long id, int quantity)[] Pile(FoundationSession session, string pileId)
    {
        return [.. RunCampLoot.At(inventory: session.Inventory, sourceId: pileId).Select(selector: item =>
                (item.Id, item.Quantity))];
    }

    /// <summary>Counts the arrows in flight that the survivor shot.</summary>
    internal static int Arrows(FoundationSession session, string survivorId)
    {
        return Root(session: session).Combat.Arrows.Count(predicate: arrow => Phase07SafetyTests.Same(
                left: arrow.SourceId, right: survivorId));
    }

    /// <summary>Reads the survivor's right-hand arrow quantity, 0 when the hand is empty.</summary>
    internal static int Hand(FoundationSession session, string survivorId)
    {
        return session.Inventory.Equipped(survivorId: survivorId, slot: "right-hand")?.Quantity ?? 0;
    }

    /// <summary>Asserts the survivor's public People row activity and target.</summary>
    internal static void ExpectRow(FoundationSession session, string kind, string? target, string survivorId = Worker)
    {
        JsonElement row = Phase07SafetyTests.Person(session: session, id: survivorId);
        row.GetProperty(propertyName: "Activity").GetString().ShouldBe(expected: kind);
        row.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: target);
    }

    /// <summary>Starts the tracer camp: one hunter at +10 000, other NPCs parked, a rabbit at +40 000.</summary>
    private static (FoundationSession session, long meat) Tracer()
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000);
        Park(session: session, keep: Worker);
        long meat = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        return (session, meat);
    }

    /// <summary>
    /// Walks a Stage 2 hunter to the carcass, checks its pickup Step, then walks it home and checks its delivery Step.
    /// </summary>
    private static void CollectAndDeliver(FoundationSession session, long meat, int stash)
    {
        while (Activity(session: session, survivorId: Worker).Kind == RunCampPeople.ActivityKind.Hunting)
        {
            Stepped(session: session);
        }

        RunInventory.Item carried = session.Inventory.Find(itemId: meat).ShouldNotBeNull();
        carried.Quantity.ShouldBe(expected: 2);
        session.Inventory.PathTo(itemId: meat).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        Activity(session: session, survivorId: Worker).Cargo.ToArray().ShouldBe(expected: [meat]);
        Reservations(session: session).ShouldBeEmpty();
        ExpectRow(session: session, kind: "Delivering", target: RunWorld.StashId);
        while (Activity(session: session, survivorId: Worker).Kind == RunCampPeople.ActivityKind.Delivering)
        {
            RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat).ShouldBe(expected: stash);
            Stepped(session: session);
        }

        RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat).ShouldBe(expected: stash + 2);
        session.Inventory.CarriedBy(survivorId: Worker).ShouldNotContain(elementPredicate: item =>
                Phase07SafetyTests.Same(left: item.DefinitionId, right: Meat));
        Activity(session: session, survivorId: Worker).Cargo.ShouldBeEmpty();
        ExpectRow(session: session, kind: "Idle", target: null);
    }
}
