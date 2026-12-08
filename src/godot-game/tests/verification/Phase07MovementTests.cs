using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves barrier collision, passable and clear routes, the exterior permit and NPC primitives.</summary>
[Trait("Tier", "1")]
public sealed class Phase07MovementTests
{
    /// <summary>The authored player stops exactly on the near face of the first active portal either way.</summary>
    [Fact]
    public void Barrier_PlayerWalk_StopsAtTheNearFace()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Hold(session: session, sequence: 1, input: new RunLocomotion.Input(right: true));
        session.Step(elapsedMilliseconds: 40_000);
        Player(session: session).PositionSubunitsExact.ShouldBe(expected: 99_000);
        Player(session: session).Facing.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1000);
        Player(session: session).PositionSubunitsExact.ShouldBe(expected: 99_000);
        Hold(session: session, sequence: 2, input: new RunLocomotion.Input(left: true));
        session.Step(elapsedMilliseconds: 80_000);
        Player(session: session).PositionSubunitsExact.ShouldBe(expected: -99_000);
        Player(session: session).Facing.ShouldBe(expected: -1);
    }

    /// <summary>Sprinting and jumping never carry the player past the face at any height.</summary>
    [Fact]
    public void Barrier_SprintAndJump_NeverPassTheFace()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        session.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07SafetyTests.Move(root: root,
                id: Phase07SafetyTests.Owner, x: 98_800));
        Hold(session: session, sequence: 1, input: new RunLocomotion.Input(right: true, sprint: true, jump: true));
        bool airborne = false;
        for (int step = 0; step < 30; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Player(session: session).PositionSubunitsExact.ShouldBeLessThanOrEqualTo(expected: 99_000);
            airborne |= Player(session: session).HeightSubunits > 0;
        }

        airborne.ShouldBeTrue();
        Player(session: session).PositionSubunitsExact.ShouldBe(expected: 99_000);
        decimal apex = session.Definitions.Locomotion.JumpHeight * RunWorld.SubunitsPerUnit;
        Phase07SafetyTests.Root(session: session).World.SurvivorBarriers.ShouldAllBe(elementPredicate: barrier =>
                barrier.Maximum.Y > apex);
    }

    /// <summary>Hostile stand-ins pass active portals and destroyed portals stop nobody.</summary>
    [Fact]
    public void Barrier_HostileAndDestroyedPortal_PassFreely()
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp());
        RunPopulation.Survivor hostile = Walker(x: 98_000) with { Hostile = true };
        Advance(root: root, survivor: hostile, direction: 1).PositionSubunitsExact.ShouldBe(expected: 101_000);
        FoundationSession session = Phase07SafetyTests.Camp(destroyedPortals: ["right.portal.1"]);
        Hold(session: session, sequence: 1, input: new RunLocomotion.Input(right: true));
        session.Step(elapsedMilliseconds: 90_000);
        Player(session: session).PositionSubunitsExact.ShouldBe(expected: 189_000);
    }

    /// <summary>Trace given the world ends on the face where Advance ends; without it, as delivered.</summary>
    [Fact]
    public void Barrier_TraceWithWorld_EndsWhereAdvanceEnds()
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp());
        RunPopulation.Survivor walker = Walker(x: 98_000);
        End(root: root, survivor: walker, world: root.World).ShouldBe(expected: 99_000);
        Advance(root: root, survivor: walker, direction: 1).PositionSubunitsExact.ShouldBe(expected: 99_000);
        End(root: root, survivor: walker, world: null).ShouldBe(expected: 101_000);
        End(root: root, survivor: walker with { PositionSubunitsExact = 319_000 }, world: null)
                .ShouldBe(expected: RunWorld.TravelLimitSubunits);
    }

    /// <summary>A plain session's walk still reaches the travel limit.</summary>
    [Fact]
    public void Barrier_PlainSession_MovesAsDelivered()
    {
        var session = new FoundationSession(sessionId: "safety", playerId: "host", actorId: "actor",
                world: RunWorld.Foundation);
        Hold(session: session, sequence: 1, input: new RunLocomotion.Input(right: true));
        session.Step(elapsedMilliseconds: 120_000);
        Player(session: session).PositionSubunitsExact.ShouldBe(expected: RunWorld.TravelLimitSubunits);
    }

    /// <summary>Routes end at or before the first active face inside the limit and cross destroyed portals.</summary>
    [Fact]
    public void Route_Passable_StopsAtFacesAndLimits()
    {
        RunWorld world = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp()).World;
        RunCampTerritory.Passable(world: world, fromX: 98_000, toX: 99_000).ShouldBeTrue();
        RunCampTerritory.Passable(world: world, fromX: 98_000, toX: 99_001).ShouldBeFalse();
        RunCampTerritory.Passable(world: world, fromX: 101_000, toX: 99_000).ShouldBeFalse();
        RunCampTerritory.Passable(world: world, fromX: -98_000, toX: -99_000).ShouldBeTrue();
        RunCampTerritory.Passable(world: world, fromX: -98_000, toX: -99_001).ShouldBeFalse();
        RunCampTerritory.Passable(world: world, fromX: -101_000, toX: -99_000).ShouldBeFalse();
        RunCampTerritory.Passable(world: world, fromX: 5000, toX: 5000).ShouldBeTrue();
        RunWorld open = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp(destroyedPortals:
                ["right.portal.1", "right.portal.2", "right.portal.3"])).World;
        RunCampTerritory.Passable(world: open, fromX: 98_000, toX: 150_000).ShouldBeTrue();
        RunCampTerritory.Passable(world: open, fromX: 300_000, toX: RunWorld.TravelLimitSubunits).ShouldBeTrue();
        RunCampTerritory.Passable(world: open, fromX: 300_000, toX: RunWorld.TravelLimitSubunits + 1)
                .ShouldBeFalse();
    }

    /// <summary>Route clearance is inclusive at 12 u, counts hostiles inside the segment and honors ahead.</summary>
    [Fact]
    public void Route_Clearance_IsInclusiveAtTwelveUnits()
    {
        RunCampSafety.RouteClear(world: Hostiles(xs: [22_000]), from: 0, to: 10_000).ShouldBeFalse();
        RunCampSafety.RouteClear(world: Hostiles(xs: [22_001]), from: 0, to: 10_000).ShouldBeTrue();
        RunCampSafety.RouteClear(world: Hostiles(xs: [-12_000]), from: 0, to: 10_000).ShouldBeFalse();
        RunCampSafety.RouteClear(world: Hostiles(xs: [5000]), from: 0, to: 10_000).ShouldBeFalse();
        RunCampSafety.RouteClear(world: Hostiles(xs: [-5000]), from: 0, to: 10_000).ShouldBeFalse();
        RunCampSafety.RouteClear(world: Hostiles(xs: [-5000]), from: 0, to: 10_000, ahead: 1).ShouldBeTrue();
        RunCampSafety.RouteClear(world: Hostiles(xs: [5000]), from: 0, to: 10_000, ahead: 1).ShouldBeFalse();
    }

    /// <summary>The exterior permit refuses in the order Night, Route, Danger and never grants rest.</summary>
    [Fact]
    public void Permit_ExteriorWork_FollowsNightRouteDanger()
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp());
        RunCamp day = root.Camp;
        RunCamp night = Night(camp: day);
        RunWorld world = root.World;
        RunWorld danger = world.WithHostiles(hostiles: [Hostile(x: 42_000)]);
        RunWorld everything = world.WithHostiles(hostiles: [Hostile(x: 100_000)]);
        RunCampSafety.Permit(camp: day, world: world, fromX: 0, toX: 30_000).ShouldBeNull();
        RunCampSafety.Permit(camp: night, world: world, fromX: 0, toX: 30_000)
                .ShouldBe(expected: RunCampSites.Waiting.Night);
        RunCampSafety.Permit(camp: day, world: world, fromX: 0, toX: 99_001)
                .ShouldBe(expected: RunCampSites.Waiting.Route);
        RunCampSafety.Permit(camp: day, world: danger, fromX: 0, toX: 30_000)
                .ShouldBe(expected: RunCampSites.Waiting.Danger);
        RunCampSafety.Permit(camp: night, world: world, fromX: 0, toX: 5000).ShouldBeNull();
        RunCampSafety.Permit(camp: night, world: everything, fromX: 0, toX: 100_000)
                .ShouldBe(expected: RunCampSites.Waiting.Night);
        RunCampSafety.Permit(camp: day, world: everything, fromX: 0, toX: 100_000)
                .ShouldBe(expected: RunCampSites.Waiting.Route);
        world.SafeGroundRest(x: 30_000).ShouldBeFalse();
    }

    /// <summary>Flights refuse destinations beyond the first face; Clear matches RunWorld.Safety at 12 u.</summary>
    [Fact]
    public void Flight_FacesAndLimits_BlockDirections()
    {
        RunWorld world = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp()).World;
        RunCampSafety.Escape(world: world.WithHostiles(hostiles: [Hostile(x: 97_800)]), x: 98_500).ShouldBeNull();
        RunCampSafety.Home(world: world, x: 110_000).ShouldBeNull();
        RunWorld between = world.WithHostiles(hostiles: [Hostile(x: 180_000)]);
        RunCampSafety.Home(world: between, x: 185_000).ShouldBeNull();
        RunCampSafety.Escape(world: between, x: 185_000).ShouldBeNull();
        RunCampSafety.Escape(world: between, x: 170_000).ShouldBeNull();
        RunWorld origin = Hostiles(xs: [0]);
        for (long distance = 11_990; distance <= 12_010; distance++)
        {
            foreach (long x in new[] { distance, -distance })
            {
                RunCampSafety.Clear(world: origin, x: x).ShouldBe(expected: origin.Safety(
                        actor: new RunWorld.Point(x: x, y: 0)).safeDistance);
            }
        }
    }

    /// <summary>Walk heads for a target beyond reach and stops within reach or before an active face.</summary>
    [Fact]
    public void Walk_TargetWithinReach_Stops()
    {
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: Phase07SafetyTests.Camp());
        RunCampPolicy.Context context = Context(bundle: RunCampPolicy.Of(root: root), root: root);
        RunPopulation.Survivor worker = Walker(x: 0);
        RunCampPolicy.Walk(context: context, survivor: worker, targetX: 5000, reachSubunits: 3000)
                .ShouldBe(expected: 1);
        RunCampPolicy.Walk(context: context, survivor: worker, targetX: -5000, reachSubunits: 3000)
                .ShouldBe(expected: -1);
        RunCampPolicy.Walk(context: context, survivor: worker, targetX: 3000, reachSubunits: 3000)
                .ShouldBe(expected: 0);
        RunCampPolicy.Walk(context: context, survivor: Walker(x: 95_000), targetX: 103_000, reachSubunits: 3000)
                .ShouldBe(expected: 0);
    }

    /// <summary>Deposit merges carried cargo stack-first, keeps unfit items and drops uncarried IDs.</summary>
    [Fact]
    public void Deposit_AtTheStash_MovesCargoStackFirst()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        session.Step(elapsedMilliseconds: 1000);
        RunInventory.Item stack = Phase06InventoryTests.Seed(session: session, definitionId: "IT-09");
        RunInventory.Item food = Phase06InventoryTests.Seed(session: session, definitionId: "IT-09");
        RunInventory.Item shirt = session.Inventory.Equipped(survivorId: Phase07SafetyTests.Worker,
                slot: "torso-clothing").ShouldNotBeNull();
        RunInventory.Item boots = session.Inventory.Equipped(survivorId: Phase07SafetyTests.Worker, slot: "boots")
                .ShouldNotBeNull();
        Phase06InventoryTests.Move(session: session, source: food, target: RunItemTransfer.Container(
                definition: session.Definitions.Items["IT-09"], containerId: shirt.Id, x: 0, y: 0)).ShouldBeTrue();
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: session);
        var activity = new RunCampPeople.Activity(survivorId: Phase07SafetyTests.Worker,
                kind: RunCampPeople.ActivityKind.Depositing, targetId: null, stage: 0, reason: null,
                cargo: [food.Id, stack.Id, boots.Id], decidedAt: null);
        RunCamp.Bundle away = RunCampPolicy.Of(root: root);
        (RunCamp.Bundle unchanged, RunCampPeople.Activity same) = RunCampPolicy.Deposit(candidate: away,
                definitions: root.Definitions, activity: activity);
        unchanged.ShouldBeSameAs(expected: away);
        same.ShouldBeSameAs(expected: activity);
        RunCamp.Bundle near = Placed(root: root, x: 0, grid: new RunDefinitions.Size(width: 1, height: 1));
        (RunCamp.Bundle deposited, RunCampPeople.Activity left) = RunCampPolicy.Deposit(candidate: near,
                definitions: root.Definitions, activity: activity);
        left.Cargo.ShouldBe(expected: [boots.Id]);
        deposited.Inventory.Find(itemId: food.Id).ShouldBeNull();
        deposited.Inventory.Find(itemId: stack.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        deposited.Inventory.PathTo(itemId: boots.Id).ShouldNotBeNull().IsCarriedBy(
                survivorId: Phase07SafetyTests.Worker).ShouldBeTrue();
    }

    /// <summary>An exterior outcome walks by day and idles at night or across a face; Guarding is free.</summary>
    [Fact]
    public void Apply_ExteriorOutcome_IsGatedByPermit()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        _ = Phase07SafetyTests.SeedWorker(session: session, x: -8000, kind: RunCampPeople.ActivityKind.Gathering);
        FoundationSession.RunPublication root = Phase07SafetyTests.Root(session: session);
        RunPopulation.Survivor worker = root.Population.Survivors.Single(predicate: row =>
                Phase07SafetyTests.Same(left: row.Id, right: Phase07SafetyTests.Worker));
        RunCamp.Bundle day = RunCampPolicy.Of(root: root);
        RunCamp.Bundle night = day.WithCamp(camp: Night(camp: day.Camp));
        Applied(root: root, bundle: day, worker: worker, kind: RunCampPeople.ActivityKind.Gathering, target: 30_000)
                .ShouldBe(expected: (RunCampPeople.ActivityKind.Gathering, 1, 1));
        Applied(root: root, bundle: night, worker: worker, kind: RunCampPeople.ActivityKind.Gathering,
                target: 30_000).ShouldBe(expected: (RunCampPeople.ActivityKind.Idle, 0, 0));
        Applied(root: root, bundle: day, worker: worker, kind: RunCampPeople.ActivityKind.Gathering, target: 100_000)
                .ShouldBe(expected: (RunCampPeople.ActivityKind.Idle, 0, 0));
        Applied(root: root, bundle: night, worker: worker, kind: RunCampPeople.ActivityKind.Guarding, target: 30_000)
                .ShouldBe(expected: (RunCampPeople.ActivityKind.Guarding, 1, 1));
    }

    private static (RunCampPeople.ActivityKind kind, int intent, int reservations) Applied(
            FoundationSession.RunPublication root, RunCamp.Bundle bundle, RunPopulation.Survivor worker,
            RunCampPeople.ActivityKind kind, long target)
    {
        RunCampPeople.Activity current = bundle.Camp.People.ActivityOf(survivorId: worker.Id).ShouldNotBeNull();
        var activity = new RunCampPeople.Activity(survivorId: worker.Id, kind: kind, targetId: "spot", stage: 0,
                reason: null, cargo: current.Cargo, decidedAt: null);
        var outcome = new RunCampPolicy.Outcome(candidate: bundle, activity: activity, targetX: target,
                reachSubunits: 3000);
        RunCamp.Bundle applied = RunCampPolicy.Apply(context: Context(bundle: bundle, root: root), survivor: worker,
                outcome: outcome);
        RunCampPeople.Activity result = applied.Camp.People.ActivityOf(survivorId: worker.Id).ShouldNotBeNull();
        result.Cargo.ShouldBe(expected: current.Cargo);
        return (result.Kind, applied.Camp.IntentFor(survivorId: worker.Id)?.Direction ?? 0,
                applied.Camp.People.Reservations.Length);
    }

    private static RunCampPolicy.Context Context(RunCamp.Bundle bundle, FoundationSession.RunPublication root)
    {
        return new RunCampPolicy.Context(candidate: bundle, interval: new RunCamp.Interval(
                previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds, definitions: root.Definitions),
                night: bundle.Camp.Clock.Night, nightfallAt: null);
    }

    private static RunCamp.Bundle Placed(FoundationSession.RunPublication root, decimal x, RunDefinitions.Size grid)
    {
        RunPopulation.Survivor worker = root.Population.Survivors.Single(predicate: row =>
                Phase07SafetyTests.Same(left: row.Id, right: Phase07SafetyTests.Worker));
        var inventory = new RunInventory(items: root.Inventory.Items, stashGrid: grid,
                stashPageCount: root.Inventory.StashPageCount, nextItemId: root.Inventory.NextItemId);
        return new RunCamp.Bundle(camp: root.Camp, population: root.Population.Replace(previous: worker,
                current: worker with { PositionSubunitsExact = x }), inventory: inventory, world: root.World,
                combat: root.Combat);
    }

    private static RunCamp Night(RunCamp camp)
    {
        return camp.WithClock(clock: new RunCampClock.State(day: 1, night: true, phaseStartedAt: 0, phaseEndsAt: null,
                processed: []));
    }

    private static RunWorld.Hostile Hostile(long x)
    {
        return new RunWorld.Hostile(id: "hostile-" + x, contact: new RunWorld.Point(x: x, y: 0));
    }

    private static RunWorld Hostiles(IEnumerable<long> xs)
    {
        return RunWorld.Foundation.WithHostiles(hostiles: [.. xs.Select(selector: Hostile)]);
    }

    private static RunPopulation.Survivor Walker(decimal x)
    {
        return new RunPopulation.Survivor(id: "walker", positionSubunits: 0, facing: 1, health: 100, stamina: 100,
                role: "unassigned")
        {
            PositionSubunitsExact = x,
        };
    }

    private static RunPopulation.Survivor Advance(FoundationSession.RunPublication root,
            RunPopulation.Survivor survivor, int direction)
    {
        return RunLocomotion.Advance(survivor: survivor, definitions: root.Definitions, inventory: root.Inventory,
                world: root.World, intent: new FoundationHeldIntent(sequence: 1, direction: direction), generation: 0,
                previous: 0, current: 1000);
    }

    private static decimal End(FoundationSession.RunPublication root, RunPopulation.Survivor survivor, RunWorld? world)
    {
        RunLocomotion.Motion last = RunLocomotion.Trace(survivor: survivor, definitions: root.Definitions,
                inventory: root.Inventory, intent: new FoundationHeldIntent(sequence: 1, direction: 1), generation: 0,
                previous: 0, until: 1000, world: world).Last();
        return last.X + last.Velocity * (last.To - last.From);
    }

    private static void Hold(FoundationSession session, long sequence, RunLocomotion.Input input)
    {
        session.TryAcceptMotion(controller: Phase07SafetyTests.Control(), sequence: sequence, input: input).accepted
                .ShouldBeTrue();
    }

    private static RunPopulation.Survivor Player(FoundationSession session)
    {
        return Phase07SafetyTests.Root(session: session).Population.Survivors.Single(predicate: row =>
                Phase07SafetyTests.Same(left: row.Id, right: Phase07SafetyTests.Owner));
    }
}
