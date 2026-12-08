using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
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
        for (int step = 0; Activity(session: session, survivorId: Worker).Stage == 0; step++)
        {
            step.ShouldBeLessThan(expected: 20, customMessage: "3 u per Step from 10 u into the 31 u stance");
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
        for (int step = 0; Activity(session: session, survivorId: Worker).Stage != 2; step++)
        {
            step.ShouldBeLessThan(expected: 60, customMessage: "the hunter reaches Stage 2 within 60 Steps");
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

    /// <summary>R06 boundary: range ends 60 u past the borders, meat counts are exact, one arrow fires once.</summary>
    [Fact]
    public void Phase07_E033_RangeArrowsAndMeatAreInclusive()
    {
        Target(hunterX: 10_000, animalId: Rabbit, x: 72_000).ShouldBe(expected: Rabbit);
        Target(hunterX: 10_000, animalId: Rabbit, x: 72_001).ShouldBeNull();
        Target(hunterX: -10_000, animalId: LeftRabbit, x: -72_000).ShouldBe(expected: LeftRabbit);
        Target(hunterX: -10_000, animalId: LeftRabbit, x: -72_001).ShouldBeNull();
        (FoundationSession rabbit, long rabbitMeat) = Tracer();
        Kill(session: rabbit).ShouldBe(expected: [(15m, 0m)]);
        Pile(session: rabbit, pileId: Carcass).ShouldBe(expected: [(rabbitMeat, 2)]);
        FoundationSession deer = Hunting();
        _ = Hunter(session: deer, survivorId: Worker, x: 10_000);
        Park(session: deer, keep: Worker);
        long deerMeat = Animal(session: deer, id: Deer, species: "deer", x: 40_000);
        Kill(session: deer).ShouldBe(expected: [(22m, 18m), (18m, 0m)]);
        Pile(session: deer, pileId: RunCampResources.CarcassId(animalId: Deer)).ShouldBe(expected: [(deerMeat, 5)]);
        OneArrowHunter();
    }

    /// <summary>R06 adjacency: portals, walls, touching animals and the stance reach split at their limits.</summary>
    [Fact]
    public void Phase07_E034_PortalsWallsAndNeighboursSplit()
    {
        (string, string, string) wider = (FoodPath, "\"hunterBeyondBorderUnits\": 60,",
                "\"hunterBeyondBorderUnits\": 100,");
        FoundationSession blocked = Hunting(edits: [wider]);
        _ = Hunter(session: blocked, survivorId: Worker, x: 10_000);
        Park(session: blocked, keep: Worker);
        _ = Animal(session: blocked, id: Rabbit, species: "rabbit", x: 105_000);
        RunCampSafety.Permit(camp: Root(session: blocked).Camp, world: Root(session: blocked).World, fromX: 10_000,
                toX: 105_000).ShouldBe(expected: RunCampSites.Waiting.Route);
        Untargeted(session: blocked);
        FoundationSession open = Hunting(destroyedPortals: ["right.portal.1"], edits: [wider]);
        _ = Hunter(session: open, survivorId: Worker, x: 10_000);
        Park(session: open, keep: Worker);
        _ = Animal(session: open, id: Rabbit, species: "rabbit", x: 105_000);
        int stash = RunStash.StashQuantity(inventory: open.Inventory, definitionId: Meat);
        Stepped(session: open);
        Activity(session: open, survivorId: Worker).TargetId.ShouldBe(expected: Rabbit);
        Until(session: open, done: () => RunStash.StashQuantity(inventory: open.Inventory, definitionId: Meat)
                == stash + 2);
        WalledRange();
        Neighbours();
        StanceReach(hunterX: 24_999).ShouldBe(expected: (0, 0));
        StanceReach(hunterX: 25_000).ShouldBe(expected: (1, 1));
    }

    /// <summary>R06 empty: no prey, bad gear, meatless prey, taken meat, night and plain sessions do nothing.</summary>
    [Fact]
    public void Phase07_E035_NoTargetNoGearYieldsNothing()
    {
        FoundationSession empty = Hunting();
        _ = Hunter(session: empty, survivorId: Worker, x: 10_000);
        Park(session: empty, keep: Worker);
        RunCampDuty.Hunt.Decide(context: Context(session: empty), survivor: Survivor(session: empty),
                activity: Activity(session: empty, survivorId: Worker)).ShouldBeNull();
        int events = Phase07SafetyTests.Events(session: empty).Length;
        Untargeted(session: empty);
        Phase07SafetyTests.Events(session: empty).Length.ShouldBe(expected: events);
        Unready(arrows: 30, bowCondition: 0, withBow: true).ShouldNotBe(expected: RunCampPeople.ActivityKind.Hunting);
        Unready(arrows: 30, bowCondition: null, withBow: false).ShouldNotBe(
                expected: RunCampPeople.ActivityKind.Hunting);
        Unready(arrows: 0, bowCondition: null, withBow: true).ShouldBe(
                expected: RunCampPeople.ActivityKind.RestockingArrows);
        FoundationSession meatless = Hunting();
        _ = Hunter(session: meatless, survivorId: Worker, x: 10_000);
        Park(session: meatless, keep: Worker);
        _ = Animal(session: meatless, id: Rabbit, species: "rabbit", x: 40_000, withMeat: false);
        Until(session: meatless, done: () => Phase07WildlifeTests.Animals(session: meatless).IsEmpty);
        Root(session: meatless).World.Anchors.ShouldNotContain(elementPredicate: anchor =>
                Phase07SafetyTests.Same(left: anchor.Id, right: Carcass));
        Activity(session: meatless, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        Activity(session: meatless, survivorId: Worker).Cargo.ShouldBeEmpty();
        TakenCarcass();
        FoundationSession night = Hunting();
        _ = Hunter(session: night, survivorId: Worker, x: 10_000);
        _ = Animal(session: night, id: Rabbit, species: "rabbit", x: 40_000);
        RunCampDuty.Hunt.Decide(context: Context(session: night, night: true), survivor: Survivor(session: night),
                activity: Activity(session: night, survivorId: Worker)).ShouldBeNull();
        PlainHunter();
    }

    /// <summary>R06 ordering: nearest then ordinal prey, one hunter each, carcass and cargo first, same Step.</summary>
    [Fact]
    public void Phase07_E036_TargetsShotsAndCollectionFollowOrder()
    {
        FoundationSession tie = Hunting();
        _ = Hunter(session: tie, survivorId: Worker, x: 0);
        Park(session: tie, keep: Worker);
        _ = Animal(session: tie, id: Rabbit, species: "rabbit", x: 40_000);
        _ = Animal(session: tie, id: LeftRabbit, species: "rabbit", x: -40_000);
        Stepped(session: tie);
        Activity(session: tie, survivorId: Worker).TargetId.ShouldBe(expected: LeftRabbit);
        FoundationSession pair = Hunting();
        _ = Hunter(session: pair, survivorId: Worker, x: 10_000);
        _ = Hunter(session: pair, survivorId: Third, x: 10_000);
        Park(session: pair, keep: [Worker, Third]);
        _ = Animal(session: pair, id: Rabbit, species: "rabbit", x: 40_000);
        _ = Animal(session: pair, id: SecondRabbit, species: "rabbit", x: 50_000);
        Stepped(session: pair);
        (Activity(session: pair, survivorId: Worker).TargetId, Activity(session: pair, survivorId: Third).TargetId)
                .ShouldBe(expected: (Rabbit, SecondRabbit));
        FoundationSession carcass = Hunting();
        _ = Hunter(session: carcass, survivorId: Worker, x: 10_000);
        Park(session: carcass, keep: Worker);
        _ = Animal(session: carcass, id: Rabbit, species: "rabbit", x: 30_000);
        long left = CarcassPile(session: carcass, animalId: SecondRabbit, x: 60_000, quantity: 2);
        Stepped(session: carcass);
        ExpectRow(session: carcass, kind: "Hunting", target: RunCampResources.CarcassId(animalId: SecondRabbit));
        Reservations(session: carcass).ShouldBe(expected: [(left, Worker, 2)]);
        FoundationSession holding = Hunting();
        _ = Hunter(session: holding, survivorId: Worker, x: 10_000);
        Park(session: holding, keep: Worker);
        _ = Animal(session: holding, id: Rabbit, species: "rabbit", x: 40_000);
        long held = Phase07ReservesTests.Carry(session: holding, survivorId: Worker, definitionId: Meat, quantity: 1);
        Record(session: holding, survivorId: Worker, kind: RunCampPeople.ActivityKind.Idle, target: null,
                cargo: [held]);
        Stepped(session: holding);
        ExpectRow(session: holding, kind: "Delivering", target: RunWorld.StashId);
        SameStepTurn();
        RefillBeforeShot();
    }

    /// <summary>R06 precision: shooting window, aim, costs, bow interval and decimal range are exact.</summary>
    [Fact]
    public void Phase07_E037_StanceAimCostsAndRangeAreExact()
    {
        ShotAt(hunterX: 31_000).ShouldBe(expected: (1, 9_000m));
        ShotAt(hunterX: 31_001).ShouldBe(expected: (0, 0m));
        ShotAt(hunterX: 25_000).ShouldBe(expected: (1, 15_000m));
        Target(hunterX: 10_000, animalId: Rabbit, x: 72_000.5m).ShouldBeNull();
        FoundationSession session = Hunting();
        long bow = Hunter(session: session, survivorId: Worker, x: 25_000);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: Deer, species: "deer", x: 40_000);
        int stash = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat);
        decimal condition = session.Inventory.Find(itemId: bow).ShouldNotBeNull().Condition.GetValueOrDefault();
        decimal stamina = Survivor(session: session).Stamina;
        Stepped(session: session, elapsed: 200);
        RunProjectiles.Arrow first = Root(session: session).Combat.Arrows.Single();
        (first.Aim.X, first.Aim.Y).ShouldBe(expected: (40_000d, 500d));
        Hand(session: session, survivorId: Worker).ShouldBe(expected: 29);
        Survivor(session: session).Stamina.ShouldBe(expected: stamina - 6);
        session.Inventory.Find(itemId: bow).ShouldNotBeNull().Condition.ShouldBe(
                expected: condition - session.Definitions.Combat.BowWear);
        decimal? second = null;
        for (int step = 0; second is null; step++)
        {
            step.ShouldBeLessThan(expected: 20, customMessage: "the second arrow within 4 s");
            Stepped(session: session, elapsed: 200);
            second = Root(session: session).Combat.Arrows.Where(predicate: arrow => arrow.Id != first.Id)
                    .Select(selector: arrow => (decimal?)arrow.LaunchedAt).FirstOrDefault();
        }

        second.ShouldBe(expected: first.LaunchedAt + 1200);
        Until(session: session, done: () => RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat)
                != stash);
        RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat).ShouldBe(expected: stash + 5);
    }

    /// <summary>R06 idempotency: each arrow fires once and each meat unit moves once, also across restores.</summary>
    [Fact]
    public void Phase07_E038_ShotsAndMeatMoveOnce()
    {
        (FoundationSession session, long meat) = Tracer();
        long next = session.Inventory.NextItemId;
        List<string> places = [];
        int steps = 0;
        while (Activity(session: session, survivorId: Worker).Kind != RunCampPeople.ActivityKind.Idle
                || places.Count == 0)
        {
            (++steps).ShouldBeLessThanOrEqualTo(expected: 300);
            Stepped(session: session);
            string place = Place(session: session, itemId: meat);
            if (places.Count == 0 || !Phase07SafetyTests.Same(left: places[^1], right: place))
            {
                places.Add(item: place);
            }
        }

        places.ShouldBe(expected: ["AnimalBody", "Ground", "Equipment", "StashCell"]);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        InFlight();
        Quiet();
        Twin();
        Interrupted();
    }

    /// <summary>R06 concurrency: competing hunters, players and Respawn leases never duplicate or lose meat.</summary>
    [Fact]
    public void Phase07_E039_CompetingActorsNeverDuplicateMeat()
    {
        FoundationSession pair = Hunting();
        _ = Hunter(session: pair, survivorId: Worker, x: 10_000);
        _ = Hunter(session: pair, survivorId: Third, x: 10_000);
        Park(session: pair, keep: [Worker, Third]);
        _ = Animal(session: pair, id: Rabbit, species: "rabbit", x: 40_000);
        int stash = RunStash.StashQuantity(inventory: pair.Inventory, definitionId: Meat);
        int total = MeatTotal(session: pair);
        long arrows = Root(session: pair).Combat.LastArrowId;
        Stepped(session: pair);
        (Activity(session: pair, survivorId: Worker).TargetId, Activity(session: pair, survivorId: Third).Kind)
                .ShouldBe(expected: (Rabbit, RunCampPeople.ActivityKind.Idle));
        Until(session: pair, done: () => Activity(session: pair, survivorId: Worker).Stage == 2);
        Reservations(session: pair).ShouldBe(expected: [(Pile(session: pair, pileId: Carcass)[0].id, Worker, 2)]);
        Until(session: pair, done: () => RunStash.StashQuantity(inventory: pair.Inventory, definitionId: Meat)
                == stash + 2);
        Root(session: pair).Combat.LastArrowId.ShouldBe(expected: arrows + 1);
        MeatTotal(session: pair).ShouldBe(expected: total);
        FirstDecider(hunter: Worker, hauler: Third);
        FirstDecider(hunter: Third, hauler: Worker);
        PlayerTakesFirst();
        LeaseRace(afterPickup: false);
        LeaseRace(afterPickup: true);
    }

    /// <summary>A stand-in 12 u from prey blocks it, 12.001 u does not; nightfall retreats with meat kept.</summary>
    [Fact]
    public void HuntSafety_DangerAndNight_GateRealHunting()
    {
        Guarded(standIn: 52_000).ShouldBeNull();
        Guarded(standIn: 52_001).ShouldBe(expected: Rabbit);
        FoundationSession session = Hunting();
        Phase07SafetyTests.StepTo(session: session, elapsed: 597_000);
        _ = Hunter(session: session, survivorId: Worker, x: 25_000);
        _ = Hunter(session: session, survivorId: Third, x: 30_000);
        Park(session: session, keep: [Worker, Third]);
        _ = Animal(session: session, id: Deer, species: "deer", x: 40_000);
        long carried = Phase07ReservesTests.Carry(session: session, survivorId: Third, definitionId: Meat, quantity: 2);
        long pile = CarcassPile(session: session, animalId: Rabbit, x: 60_000, quantity: 2);
        Record(session: session, survivorId: Third, kind: RunCampPeople.ActivityKind.Hunting, target: Carcass,
                stage: 2, cargo: [carried], reserved: [(pile, 2)]);
        Phase07SafetyTests.StepTo(session: session, elapsed: 599_000);
        Root(session: session).Combat.Arrows.Single().LaunchedAt.ShouldBe(expected: 599_000);
        long last = Root(session: session).Combat.LastArrowId;
        Phase07SafetyTests.StepTo(session: session, elapsed: 600_000);
        Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Retreating);
        RunCampPeople.Activity third = Activity(session: session, survivorId: Third);
        (third.Kind, third.Cargo.Single()).ShouldBe(expected: (RunCampPeople.ActivityKind.Retreating, carried));
        Reservations(session: session).ShouldBeEmpty();
        Stepped(session: session);
        Stepped(session: session);
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: last);
        session.Inventory.PathTo(itemId: carried).ShouldNotBeNull().IsCarriedBy(survivorId: Third).ShouldBeTrue();
        Pile(session: session, pileId: Carcass).ShouldBe(expected: [(pile, 2)]);
    }

    /// <summary>Hunt.Decide leaves every foreign activity alone and hunts from an Idle daylight record.</summary>
    [Fact]
    public void HuntOwnership_ForeignActivities_StayWithTheirOwners()
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        RunCampPolicy.Context context = Context(session: session);
        foreach (RunCampPeople.ActivityKind kind in new[]
        {
            RunCampPeople.ActivityKind.Hauling, RunCampPeople.ActivityKind.Gathering, RunCampPeople.ActivityKind.Eating,
            RunCampPeople.ActivityKind.RestockingArrows, RunCampPeople.ActivityKind.Fleeing,
            RunCampPeople.ActivityKind.Retreating,
        })
        {
            RunCampDuty.Hunt.Decide(context: context, survivor: Survivor(session: session), activity: Row(kind: kind))
                    .ShouldBeNull(customMessage: kind.ToString());
        }

        RunCampPolicy.Outcome hunt = RunCampDuty.Hunt.Decide(context: context, survivor: Survivor(session: session),
                activity: Row(kind: RunCampPeople.ActivityKind.Idle)).ShouldNotBeNull();
        (hunt.Activity.Kind, hunt.Activity.TargetId).ShouldBe(expected: (RunCampPeople.ActivityKind.Hunting, Rabbit));
    }

    internal const string Worker = Phase07SafetyTests.Worker;
    internal const string Third = "survivor-03";
    internal const string Meat = "IT-10";
    internal const string Rabbit = "right.wildlife.1.d1.rabbit.1";
    internal const string Carcass = "carcass." + Rabbit;
    internal const long ParkX = 200_000;
    internal const string LeftRabbit = "left.wildlife.1.d1.rabbit.1";
    internal const string SecondRabbit = "right.wildlife.1.d1.rabbit.2";
    internal const string Deer = "right.wildlife.1.d1.deer.1";
    internal const string FoodPath = "content/config/food-wildlife.json";
    internal const string RunPath = "content/config/run.json";

    /// <summary>
    /// Replaces the survivor's activity record by snapshot edit (stage, cargo and DecidedAt as given) and adds its
    /// reservations of the given items with the given quantities.
    /// </summary>
    internal static void Record(FoundationSession session, string survivorId, RunCampPeople.ActivityKind kind,
            string? target, int stage = 0, IEnumerable<long>? cargo = null,
            IEnumerable<(long item, int quantity)>? reserved = null, decimal? decidedAt = null)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray activities = Phase07SafetyTests.Activities(root: root);
            JsonNode? previous = activities.FirstOrDefault(predicate: row => Phase07SafetyTests.Same(
                    left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivorId));
            if (previous is not null)
            {
                _ = activities.Remove(item: previous);
            }

            JsonNode row = Phase07SafetyTests.ActivityRow(id: survivorId, kind: kind, target: target,
                    cargo: cargo ?? []);
            row["Stage"] = stage;
            row["DecidedAt"] = decidedAt;
            activities.Add(item: row);
            foreach ((long item, int quantity) in reserved ?? [])
            {
                Phase07SafetyTests.People(root: root, name: "Reservations").Add(item: new JsonObject
                {
                    ["ItemId"] = item,
                    ["SurvivorId"] = survivorId,
                    ["Quantity"] = quantity,
                });
            }
        });
    }

    /// <summary>Adds a Pile anchor at x on the ground line through the world replacement seam.</summary>
    internal static void AddPile(FoundationSession session, string pileId, long x)
    {
        RunWorld world = Root(session: session).World;
        var anchor = new RunWorld.Anchor(id: pileId, contact: new RunWorld.Point(x: x,
                y: world.Origin.Y + world.GroundContactSubunits), kind: RunWorld.Access.Pile);
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: world.Anchors.Add(item: anchor)))
                .ShouldBeTrue();
    }

    /// <summary>Adds the animal's carcass pile at x with newly minted meat; returns the first meat item ID.</summary>
    internal static long CarcassPile(FoundationSession session, string animalId, long x, int quantity)
    {
        string pileId = RunCampResources.CarcassId(animalId: animalId);
        AddPile(session: session, pileId: pileId, x: x);
        long first = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                definition: definitions.Items[Meat], quantity: quantity,
                location: new RunInventory.Ground(pileId: pileId))).ShouldBeTrue();
        return first;
    }

    /// <summary>Builds a direct-decision context over the current publication and the next 1 000 ms.</summary>
    internal static RunCampPolicy.Context Context(FoundationSession session, bool night = false)
    {
        FoundationSession.RunPublication root = Root(session: session);
        var interval = new RunCamp.Interval(previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds + 1000,
                definitions: root.Definitions);
        return new RunCampPolicy.Context(candidate: RunCampPolicy.Of(root: root), interval: interval, night: night,
                nightfallAt: null);
    }

    /// <summary>Reads the survivor's population row.</summary>
    internal static RunPopulation.Survivor Survivor(FoundationSession session, string survivorId = Worker)
    {
        return Phase07SafetyTests.Find(root: Root(session: session), id: survivorId);
    }

    /// <summary>Steps 1 000 ms at a time until the condition holds, failing after the limit.</summary>
    internal static void Until(FoundationSession session, Func<bool> done, int limit = 300)
    {
        for (int step = 0; !done(); step++)
        {
            step.ShouldBeLessThan(expected: limit);
            Stepped(session: session);
        }
    }

    /// <summary>
    /// Kills the local player's survivor and assigns its Respawn to the only eligible uncontrolled survivor; the
    /// Respawn takes one 1 000 ms Step.
    /// </summary>
    internal static void Respawn(FoundationSession session)
    {
        RunPopulation.Survivor owner = Survivor(session: session, survivorId: Phase07SafetyTests.Owner);
        Phase07SafetyTests.Threat(session: session, id: "killer", x: owner.PositionSubunitsExact + 500);
        session.TryUpdateVitals(survivorId: Phase07SafetyTests.Owner, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        RunSuccession.View view = session.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        var request = new RunSuccession.Request(sessionId: "safety", bindingId: "local",
                deathGeneration: view.DeathGeneration.GetValueOrDefault(), sequence: 1);
        session.RequestRespawns(requests: [request]).Single().Status.ShouldBe(expected: RunSuccession.Status.Assigned);
    }

    /// <summary>Gets the type name of the item's outermost location.</summary>
    internal static string Place(FoundationSession session, long itemId)
    {
        return RunCampLoot.Root(inventory: session.Inventory, itemId: itemId).ShouldNotBeNull().GetType().Name;
    }

    /// <summary>
    /// Starts an authored two-survivor camp with an empty stash and living wildlife caps of 0, so survivor-02 is the
    /// only Respawn candidate, and runs its opening Step.
    /// </summary>
    internal static FoundationSession Pair()
    {
        RunDefinitions baseline = Phase07WildlifeTests.Configured(edits: Phase07WildlifeTests.Cap(cap: 0));
        var start = new RunDefinitions.Start(survivorCount: 2, playerLimit: 4, role: baseline.InitialRole,
                outfit: baseline.StartingOutfit, stash: []);
        var vitals = new RunDefinitions.SurvivorSettings(maximumHealth: 100, maximumStamina: 100, refugeUnits: 12,
                dangerUnits: 12);
        var inventory = new RunDefinitions.InventorySettings(stashGrid: baseline.StashGrid,
                maximumContainerLevels: 3, quickSlotCount: 4, localUnits: 3, stashUnits: 4);
        var definitions = new RunDefinitions(start: start, survivors: vitals, inventory: inventory,
                items: baseline.Items, food: baseline.Food, combat: baseline.Combat, camp: baseline.Camp);
        var session = new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation, definitions: definitions, authoredCamp: true);
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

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
            decimal? bowCondition = null, bool withBow = true)
    {
        Phase07ReservesTests.Place(session: session, survivorId: survivorId, x: x, role: "hunter");
        long bow = !withBow ? 0 : Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand",
                owner: survivorId, condition: bowCondition).Id;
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
        for (int step = 0; Activity(session: session, survivorId: Worker).Kind == RunCampPeople.ActivityKind.Hunting;
                step++)
        {
            step.ShouldBeLessThan(expected: 60, customMessage: "the pickup within 60 Steps");
            Stepped(session: session);
        }

        RunInventory.Item carried = session.Inventory.Find(itemId: meat).ShouldNotBeNull();
        carried.Quantity.ShouldBe(expected: 2);
        session.Inventory.PathTo(itemId: meat).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
        Activity(session: session, survivorId: Worker).Cargo.ToArray().ShouldBe(expected: [meat]);
        Reservations(session: session).ShouldBeEmpty();
        ExpectRow(session: session, kind: "Delivering", target: RunWorld.StashId);
        for (int step = 0; Activity(session: session, survivorId: Worker).Kind
                == RunCampPeople.ActivityKind.Delivering; step++)
        {
            step.ShouldBeLessThan(expected: 60, customMessage: "the delivery within 60 Steps");
            RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat).ShouldBe(expected: stash);
            Stepped(session: session);
        }

        RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat).ShouldBe(expected: stash + 2);
        session.Inventory.CarriedBy(survivorId: Worker).ShouldNotContain(elementPredicate: item =>
                Phase07SafetyTests.Same(left: item.DefinitionId, right: Meat));
        Activity(session: session, survivorId: Worker).Cargo.ShouldBeEmpty();
        ExpectRow(session: session, kind: "Idle", target: null);
    }

    /// <summary>Starts a one-hunter camp with one rabbit at x; returns the hunter's target after one Step.</summary>
    private static string? Target(decimal hunterX, string animalId, decimal x)
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: hunterX);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: animalId, species: "rabbit", x: x);
        Stepped(session: session);
        RunCampPeople.Activity activity = Activity(session: session, survivorId: Worker);
        if (activity.Kind == RunCampPeople.ActivityKind.Hunting)
        {
            return activity.TargetId;
        }

        Untargeted(session: session);
        return null;
    }

    /// <summary>Steps three times, asserting that the hunter stays Idle with no intent, arrow or reservation.</summary>
    private static void Untargeted(FoundationSession session)
    {
        int hand = Hand(session: session, survivorId: Worker);
        for (int step = 0; step < 3; step++)
        {
            Stepped(session: session);
            Activity(session: session, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
            Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 0);
            Arrows(session: session, survivorId: Worker).ShouldBe(expected: 0);
            Reservations(session: session).ShouldBeEmpty();
            Hand(session: session, survivorId: Worker).ShouldBe(expected: hand);
        }
    }

    /// <summary>Steps until the only animal dies, listing each wildlife impact's damage and health left.</summary>
    private static (decimal damage, decimal health)[] Kill(FoundationSession session)
    {
        List<(decimal damage, decimal health)> hits = [];
        Until(session: session, done: () =>
        {
            ImmutableArray<RunCampResources.Animal> animals = Phase07WildlifeTests.Animals(session: session);
            hits.AddRange(collection: Root(session: session).Combat.Impacts
                    .Where(predicate: impact => impact.Kind == RunProjectiles.Kind.Wildlife)
                    .Select(selector: impact => (impact.Damage, animals.IsEmpty ? 0m : animals[0].Health)));
            return animals.IsEmpty;
        });
        return [.. hits];
    }

    /// <summary>A hunter with a single hand arrow fires once, delivers its kill and then targets nothing.</summary>
    private static void OneArrowHunter()
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000, arrows: 1);
        Park(session: session, keep: Worker);
        Phase07RolesTests.Withdraw(session: session, definitions: [RunCombatRefill.ArrowItem]);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        _ = Animal(session: session, id: LeftRabbit, species: "rabbit", x: -40_000);
        int stash = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat);
        long first = Root(session: session).Combat.LastArrowId;
        Until(session: session, done: () =>
        {
            RunCampPeople.Activity activity = Activity(session: session, survivorId: Worker);
            Phase07SafetyTests.Same(left: activity.TargetId, right: LeftRabbit).ShouldBeFalse();
            return RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat) == stash + 2;
        });
        Hand(session: session, survivorId: Worker).ShouldBe(expected: 0);
        for (int step = 0; step < 3; step++)
        {
            Stepped(session: session);
            Activity(session: session, survivorId: Worker).Kind.ShouldNotBe(
                    expected: RunCampPeople.ActivityKind.Hunting);
            Reservations(session: session).ShouldBeEmpty();
        }

        Root(session: session).Combat.LastArrowId.ShouldBe(expected: first + 1);
    }

    /// <summary>A completed wall moves the range to +85 000 inclusive; destroyed, the hunter gives up.</summary>
    private static void WalledRange()
    {
        foreach (decimal x in new[] { 85_000m, 85_001m })
        {
            FoundationSession session = Hunting();
            _ = Hunter(session: session, survivorId: Worker, x: 10_000);
            Park(session: session, keep: Worker);
            Phase07RolesTests.Walls(session: session, defenses: [Phase07RolesTests.Wall(id: "right.wall.1",
                    x: 25_000)]);
            _ = Animal(session: session, id: Rabbit, species: "rabbit", x: x);
            if (x > 85_000)
            {
                Untargeted(session: session);
                continue;
            }

            Stepped(session: session);
            Activity(session: session, survivorId: Worker).TargetId.ShouldBe(expected: Rabbit);
            Phase07RolesTests.Walls(session: session, defenses: [Phase07RolesTests.Wall(id: "right.wall.1",
                    x: 25_000, living: false)]);
            Untargeted(session: session);
        }
    }

    /// <summary>Touching rabbit and deer boxes stay distinct: the arrow strikes only the nearer rabbit.</summary>
    private static void Neighbours()
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        _ = Animal(session: session, id: Deer, species: "deer", x: 40_500);
        Stepped(session: session);
        Activity(session: session, survivorId: Worker).TargetId.ShouldBe(expected: Rabbit);
        Until(session: session, done: () => !Phase07WildlifeTests.Animals(session: session).Any(predicate: animal =>
                Phase07SafetyTests.Same(left: animal.Id, right: Rabbit)));
        Root(session: session).Combat.Impacts.Where(predicate: impact => impact.Kind == RunProjectiles.Kind.Wildlife)
                .Select(selector: impact => impact.TargetId).ShouldBe(expected: [Rabbit]);
        Phase07WildlifeTests.Animals(session: session).Single().Health.ShouldBe(expected: 40);
        Phase07WildlifeTests.Meat(session: session, animalId: Deer).Sum(selector: item => item.Quantity)
                .ShouldBe(expected: 5);
    }

    /// <summary>Returns the hunter's stage and arrows in flight after one Step at x with a rabbit at +40 000.</summary>
    private static (int stage, int arrows) StanceReach(decimal hunterX)
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: hunterX);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        Stepped(session: session);
        return (Activity(session: session, survivorId: Worker).Stage, Arrows(session: session, survivorId: Worker));
    }

    /// <summary>Returns the arrows in flight after one Step at x and the shot's distance (0 without one).</summary>
    private static (int arrows, decimal distance) ShotAt(decimal hunterX)
    {
        (int _, int arrows) = StanceReach(hunterX: hunterX);
        return (arrows, arrows == 0 ? 0 : 40_000 - hunterX);
    }

    /// <summary>
    /// Steps a hunter with unusable gear three times beside a rabbit: it never targets, shoots or reserves; returns
    /// the activity it ends with.
    /// </summary>
    private static RunCampPeople.ActivityKind Unready(int arrows, decimal? bowCondition, bool withBow)
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000, arrows: arrows, bowCondition: bowCondition,
                withBow: withBow);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        for (int step = 0; step < 3; step++)
        {
            Stepped(session: session);
            Activity(session: session, survivorId: Worker).Kind.ShouldNotBe(
                    expected: RunCampPeople.ActivityKind.Hunting);
            Arrows(session: session, survivorId: Worker).ShouldBe(expected: 0);
            Reservations(session: session).ShouldBeEmpty();
        }

        return Activity(session: session, survivorId: Worker).Kind;
    }

    /// <summary>A carcass whose meat the player already holds yields nothing and changes no item.</summary>
    private static void TakenCarcass()
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000);
        Park(session: session, keep: Worker);
        long meat = CarcassPile(session: session, animalId: Rabbit, x: 40_000, quantity: 2);
        session.TryEditInventory(edit: (inventory, definitions, _) => RunCombatRefill.FreeCarriedCell(
                inventory: inventory, definitions: definitions, survivorId: Phase07SafetyTests.Owner, itemId: meat)
                is { } cell ? RunItemTransfer.Move(inventory: inventory, expected: inventory.PathTo(itemId: meat),
                        destination: cell) : null).ShouldBeTrue();
        ImmutableArray<RunInventory.Item> before = session.Inventory.Items;
        long next = session.Inventory.NextItemId;
        Untargeted(session: session);
        session.Inventory.Items.ShouldBe(expected: before);
        session.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>A plain session's seeded hunter and rabbit never move, shoot or reserve.</summary>
    private static void PlainHunter()
    {
        FoundationSession plain = Phase07SafetyTests.Plain();
        _ = Hunter(session: plain, survivorId: Worker, x: 10_000);
        _ = Animal(session: plain, id: Rabbit, species: "rabbit", x: 40_000);
        for (int step = 0; step < 3; step++)
        {
            Stepped(session: plain);
            Phase07SafetyTests.Position(session: plain, id: Worker).ShouldBe(expected: 10_000);
            Arrows(session: plain, survivorId: Worker).ShouldBe(expected: 0);
            Reservations(session: plain).ShouldBeEmpty();
            Activity(session: plain, survivorId: Worker).Kind.ShouldBe(expected: RunCampPeople.ActivityKind.Idle);
        }
    }

    /// <summary>An arrow shot at the end of one Step kills in the next, which already reserves the meat.</summary>
    private static void SameStepTurn()
    {
        (FoundationSession session, long meat) = Tracer();
        Until(session: session, done: () => Arrows(session: session, survivorId: Worker) == 1);
        Stepped(session: session);
        Phase07WildlifeTests.Animals(session: session).ShouldBeEmpty();
        (Activity(session: session, survivorId: Worker).Stage, Activity(session: session, survivorId: Worker).TargetId)
                .ShouldBe(expected: (2, Carcass));
        Reservations(session: session).ShouldBe(expected: [(meat, Worker, 2)]);
    }

    /// <summary>An empty arrow hand is refilled from the reserve in the same action phase that then shoots.</summary>
    private static void RefillBeforeShot()
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 25_000, arrows: 0);
        Park(session: session, keep: Worker);
        long reserve = Phase07ReservesTests.Carry(session: session, survivorId: Worker,
                definitionId: RunCombatRefill.ArrowItem, quantity: 5);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        Stepped(session: session);
        RunInventory.Item hand = session.Inventory.Equipped(survivorId: Worker, slot: "right-hand").ShouldNotBeNull();
        (hand.Id, hand.Quantity).ShouldBe(expected: (reserve, 4));
        Arrows(session: session, survivorId: Worker).ShouldBe(expected: 1);
    }

    /// <summary>While its own arrow flies, a ready hunter does not shoot; without that arrow it does.</summary>
    private static void InFlight()
    {
        (FoundationSession session, _) = Tracer();
        Until(session: session, done: () => Arrows(session: session, survivorId: Worker) == 1);
        Stepped(session: session, elapsed: 200);
        Arrows(session: session, survivorId: Worker).ShouldBe(expected: 1);
        FoundationSession.RunPublication root = Root(session: session);
        RunPopulation.Survivor hunter = Survivor(session: session);
        FoundationSession.RunPublication ready = RunCampPolicy.Frame(root: root, bundle: new RunCamp.Bundle(
                camp: root.Camp, population: root.Population.Replace(previous: hunter,
                        current: hunter with { AttackAvailableAt = null }), inventory: root.Inventory,
                world: root.World, combat: root.Combat));
        var interval = new RunCamp.Interval(previous: root.ElapsedMilliseconds,
                now: root.ElapsedMilliseconds + 200, definitions: root.Definitions);
        RunCampDuty.Hunt.Act(root: ready, interval: interval).Combat.LastArrowId
                .ShouldBe(expected: root.Combat.LastArrowId);
        var empty = new RunCombat.State(fatalHits: root.Combat.FatalHits, arrows: [], impacts: root.Combat.Impacts,
                lastArrowId: root.Combat.LastArrowId);
        FoundationSession.RunPublication cleared = RunCampPolicy.Frame(root: ready, bundle: new RunCamp.Bundle(
                camp: ready.Camp, population: ready.Population, inventory: ready.Inventory, world: ready.World,
                combat: empty));
        RunCampDuty.Hunt.Act(root: cleared, interval: interval).Combat.LastArrowId
                .ShouldBe(expected: root.Combat.LastArrowId + 1);
    }

    /// <summary>Step(0) and an unrelated player movement publish fire, reserve, release and move nothing.</summary>
    private static void Quiet()
    {
        FoundationSession stance = Hunting();
        _ = Hunter(session: stance, survivorId: Worker, x: 25_000);
        Park(session: stance, keep: Worker);
        _ = Animal(session: stance, id: Rabbit, species: "rabbit", x: 40_000);
        stance.Step(elapsedMilliseconds: 0);
        Arrows(session: stance, survivorId: Worker).ShouldBe(expected: 0);
        (FoundationSession session, long meat) = Tracer();
        Until(session: session, done: () => Activity(session: session, survivorId: Worker).Stage == 2);
        (long, string, int)[] reserved = Reservations(session: session);
        RunInventory.Location location = session.Inventory.Find(itemId: meat).ShouldNotBeNull().Location;
        long arrows = Root(session: session).Combat.LastArrowId;
        session.Step(elapsedMilliseconds: 0);
        session.TryAcceptMotion(controller: Phase07SafetyTests.Control(), sequence: 1,
                input: new RunLocomotion.Input(right: true)).accepted.ShouldBeTrue();
        Reservations(session: session).ShouldBe(expected: reserved);
        session.Inventory.Find(itemId: meat).ShouldNotBeNull().Location.ShouldBe(expected: location);
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrows);
    }

    /// <summary>A capture with the arrow in flight restores byte-identically and replays like its twin.</summary>
    private static void Twin()
    {
        (FoundationSession session, long meat) = Tracer();
        Until(session: session, done: () => Arrows(session: session, survivorId: Worker) == 1);
        (Activity(session: session, survivorId: Worker).Stage, Arrows(session: session, survivorId: Worker))
                .ShouldBe(expected: (1, 1));
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = Hunting();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        Trace(session: restored, meat: meat).ShouldBe(expected: Trace(session: session, meat: meat));
    }

    /// <summary>Steps until the hunter is Idle again, listing per Step its record and the meat's place.</summary>
    private static List<string> Trace(FoundationSession session, long meat)
    {
        List<string> rows = [];
        do
        {
            Stepped(session: session);
            RunCampPeople.Activity activity = Activity(session: session, survivorId: Worker);
            string elapsed = Root(session: session).ElapsedMilliseconds.ToString(
                    provider: CultureInfo.InvariantCulture);
            string cargo = string.Join(separator: ",", values: activity.Cargo);
            string place = Place(session: session, itemId: meat);
            string?[] fields = [elapsed, activity.Kind.ToString(), activity.TargetId, place, cargo];
            rows.Add(item: string.Join(separator: "|", values: fields));
            rows.Count.ShouldBeLessThan(expected: 300);
        }
        while (Activity(session: session, survivorId: Worker).Kind != RunCampPeople.ActivityKind.Idle);
        return rows;
    }

    /// <summary>A danger interruption after the pickup keeps the meat in cargo; the carcass never regains it.</summary>
    private static void Interrupted()
    {
        (FoundationSession session, long meat) = Tracer();
        int total = MeatTotal(session: session);
        Until(session: session, done: () => Activity(session: session, survivorId: Worker).Kind
                == RunCampPeople.ActivityKind.Delivering);
        Phase07SafetyTests.Threat(session: session, id: "hostile-1",
                x: Phase07SafetyTests.Position(session: session, id: Worker) + 5000);
        Stepped(session: session);
        RunCampPeople.Activity fled = Activity(session: session, survivorId: Worker);
        (fled.Kind, fled.Cargo.Single()).ShouldBe(expected: (RunCampPeople.ActivityKind.Fleeing, meat));
        for (int step = 0; step < 3; step++)
        {
            Pile(session: session, pileId: Carcass).ShouldBeEmpty();
            session.Inventory.PathTo(itemId: meat).ShouldNotBeNull().IsCarriedBy(survivorId: Worker).ShouldBeTrue();
            MeatTotal(session: session).ShouldBe(expected: total);
            Stepped(session: session);
        }
    }

    /// <summary>
    /// In the Step the rabbit dies, the first decider in ordinal survivor order claims its carcass meat (the hunter
    /// reserves it, or the idle hauler does while the hunter collects nothing and idles); the meat reaches the stash
    /// exactly once. The hauler is an idle gatherer in a barren camp, since an idle unassigned NPC walks to the fire
    /// (D-25).
    /// </summary>
    private static void FirstDecider(string hunter, string hauler)
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: hunter, x: 10_000);
        Phase07GatherTests.Barren(session: session);
        Phase07ReservesTests.Place(session: session, survivorId: hauler, x: 30_000, role: "gatherer");
        Park(session: session, keep: [hunter, hauler]);
        long meat = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        int stash = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat);
        int total = MeatTotal(session: session);
        Until(session: session, done: () => Phase07WildlifeTests.Animals(session: session).IsEmpty);
        string first = StringComparer.Ordinal.Compare(x: hunter, y: hauler) < 0 ? hunter : hauler;
        Reservations(session: session).ShouldBe(expected: [(meat, first, 2)]);
        if (Phase07SafetyTests.Same(left: first, right: hauler))
        {
            RunCampPeople.Activity idle = Activity(session: session, survivorId: hunter);
            (idle.Kind, idle.Cargo.IsEmpty).ShouldBe(expected: (RunCampPeople.ActivityKind.Idle, true));
        }

        Until(session: session, done: () => RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat)
                == stash + 2);
        string second = Phase07SafetyTests.Same(left: first, right: hunter) ? hauler : hunter;
        Activity(session: session, survivorId: second).Cargo.ShouldBeEmpty();
        Stepped(session: session);
        RunStash.StashQuantity(inventory: session.Inventory, definitionId: Meat).ShouldBe(expected: stash + 2);
        MeatTotal(session: session).ShouldBe(expected: total);
    }

    /// <summary>
    /// A player who takes the reserved meat first keeps the only copy; the hunter's reservation is released and its
    /// cargo stays empty.
    /// </summary>
    private static void PlayerTakesFirst()
    {
        (FoundationSession session, long meat) = Tracer();
        int total = MeatTotal(session: session);
        Until(session: session, done: () => Activity(session: session, survivorId: Worker).Stage == 2);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07SafetyTests.Move(root: root,
                id: Phase07SafetyTests.Owner, x: 39_000));
        RunItemActions.Controller host = Phase07SafetyTests.Control();
        session.ItemActions.Submit(controller: host, sequence: 1, request: new RunItemActions.Select(
                target: new RunExternalAccess.Target(kind: RunWorld.Access.Pile, id: Carcass))).Status
                .ShouldBe(expected: RunItemActions.Status.Ready);
        RunInventory.ContainerCell cell = RunCombatRefill.FreeCarriedCell(inventory: session.Inventory,
                definitions: session.Definitions, survivorId: Phase07SafetyTests.Owner, itemId: meat).ShouldNotBeNull();
        session.ItemActions.Submit(controller: host, sequence: 2, request: new RunItemActions.Place(
                expected: session.Inventory.PathTo(itemId: meat).ShouldNotBeNull(), token: 1, destination: cell,
                container: session.Inventory.PathTo(itemId: cell.ContainerId)))
                .Status.ShouldBe(expected: RunItemActions.Status.Applied);
        Stepped(session: session);
        Reservations(session: session).ShouldBeEmpty();
        RunCampPeople.Activity hunter = Activity(session: session, survivorId: Worker);
        (hunter.Kind, hunter.Cargo.IsEmpty).ShouldBe(expected: (RunCampPeople.ActivityKind.Idle, true));
        session.Inventory.PathTo(itemId: meat).ShouldNotBeNull().IsCarriedBy(survivorId: Phase07SafetyTests.Owner)
                .ShouldBeTrue();
        MeatTotal(session: session).ShouldBe(expected: total);
    }

    /// <summary>
    /// Leases the collecting hunter through Respawn before or after its pickup Step: no reservation or decision
    /// follows, and the meat stays in exactly one place.
    /// </summary>
    private static void LeaseRace(bool afterPickup)
    {
        FoundationSession session = Pair();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000);
        long meat = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        int total = MeatTotal(session: session);
        Until(session: session, done: () => afterPickup
                ? Activity(session: session, survivorId: Worker).Kind == RunCampPeople.ActivityKind.Delivering
                : Activity(session: session, survivorId: Worker).Stage == 2);
        Respawn(session: session);
        Root(session: session).Population.FindLease(bindingId: "local").ShouldNotBeNull().SurvivorId
                .ShouldBe(expected: Worker);
        RunCampPeople.Activity leased = Activity(session: session, survivorId: Worker);
        for (int step = 0; step < 3; step++)
        {
            Reservations(session: session).ShouldBeEmpty();
            Activity(session: session, survivorId: Worker).ShouldBe(expected: leased);
            Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 0);
            Place(session: session, itemId: meat).ShouldBe(expected: afterPickup ? "Equipment" : "Ground");
            MeatTotal(session: session).ShouldBe(expected: total);
            Stepped(session: session);
        }
    }

    /// <summary>Returns the hunter's target after one Step with a stand-in at x and a rabbit at +40 000.</summary>
    private static string? Guarded(decimal standIn)
    {
        FoundationSession session = Hunting();
        _ = Hunter(session: session, survivorId: Worker, x: 10_000);
        Park(session: session, keep: Worker);
        _ = Animal(session: session, id: Rabbit, species: "rabbit", x: 40_000);
        Phase07SafetyTests.Threat(session: session, id: "hostile-1", x: standIn);
        Stepped(session: session);
        RunCampPeople.Activity activity = Activity(session: session, survivorId: Worker);
        return activity.Kind == RunCampPeople.ActivityKind.Hunting ? activity.TargetId : null;
    }

    /// <summary>Builds an activity record of the kind for survivor-02 with no target or cargo.</summary>
    private static RunCampPeople.Activity Row(RunCampPeople.ActivityKind kind)
    {
        return new RunCampPeople.Activity(survivorId: Worker, kind: kind, targetId: null, stage: 0, reason: null,
                cargo: [], decidedAt: null);
    }
}
