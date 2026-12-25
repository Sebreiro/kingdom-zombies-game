using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Builds and publishes the next revision of one <see cref="FoundationSession"/> under its lock: the
/// step over elapsed time with its camp tick, and the validated publish of changed run parts.
/// </summary>
internal sealed class SessionRevisions
{
    internal SessionRevisions(FoundationSession owner)
    {
        _owner = owner;
    }

    internal void Step(long elapsedMilliseconds)
    {
        lock (Gate)
        {
            _owner.Roster.RequireActive();
            ArgumentOutOfRangeException.ThrowIfNegative(value: elapsedMilliseconds);
            RunPublication current = Publication;
            long elapsed = checked(current.ElapsedMilliseconds + elapsedMilliseconds);
            ProjectileFrame flight = RunProjectiles.Advance(current: current, now: elapsed,
                    advance: (frame, from, to) => AdvancePopulation(current: current, frame: frame,
                            previous: from, elapsed: to),
                    control: survivor => MovementControl(current: current, survivor: survivor));
            FoundationParticipantState[] candidate = [.. current.Snapshot.Participants.Select(selector: participant =>
                    AdvanceParticipant(participant: participant, started: current.Population,
                            population: flight.Population,
                            elapsedMilliseconds: elapsedMilliseconds))];
            var snapshot = new FoundationSnapshot(sessionId: current.Snapshot.SessionId,
                    revision: checked(current.Snapshot.Revision + 1), participants: candidate);
            Publication = FinishStep(current: current, snapshot: snapshot, flight: flight, elapsed: elapsed);
        }
    }

    internal void Advance(FoundationMovementCommand command, long elapsedMilliseconds)
    {
        lock (Gate)
        {
            _owner.Roster.RequireActive();
            ArgumentNullException.ThrowIfNull(argument: command);
            ArgumentOutOfRangeException.ThrowIfNegative(value: elapsedMilliseconds);
            _ = checked(Publication.ElapsedMilliseconds + elapsedMilliseconds);
            _ = checked(_owner.Snapshot.Revision + 1);
            long sequence = Intents.TryGetValue(key: "local", value: out (long generation,
                    FoundationHeldIntent intent) held)
                    ? checked(held.intent.Sequence + 1) : 1;
            if (!_owner.TryAccept(command: command with { Sequence = sequence }, trustedBinding: "local",
                    trustedPlayer: _owner.Actor.PlayerId, trustedActor: _owner.Actor.ActorId))
            {
                throw new ArgumentException(message: "FOUNDATION_OWNER_OR_DIRECTION", paramName: nameof(command));
            }

            Step(elapsedMilliseconds: elapsedMilliseconds);
        }
    }

    internal bool TryPublish(IEnumerable<FoundationParticipantState> participants, RunWorld? world = null,
            RunPopulation? population = null, RunInventory? inventory = null, CombatState? combat = null,
            LootState? loot = null, SuccessionState? succession = null, RunCamp? camp = null)
    {
        try
        {
            world?.Validate();
            RunPublication current = Publication;
            RunInventory items = inventory ?? current.Inventory;
            (RunWorld settledWorld, LootState settledLoot) = RunDeathAndLoot.Reconcile(
                    world: world ?? current.World, inventory: items, loot: loot ?? current.Loot,
                    now: current.ElapsedMilliseconds, delay: current.Definitions.LootEmptyDelay);
            if (!ReferenceEquals(objA: settledWorld, objB: world ?? current.World))
            {
                settledWorld.Validate();
            }

            RunPopulation updated = population ?? current.Population;
            updated = ReferenceEquals(objA: settledWorld, objB: current.World) ? updated
                    : RefreshRest(population: updated, world: settledWorld);
            SuccessionFrame assigned = RunSuccession.Settle(population: updated, participants: [.. participants],
                    loot: settledLoot, state: succession ?? current.Succession);
            RunPopulation settled = RunPosture.Settle(population: assigned.Population, inventory: items,
                    now: current.ElapsedMilliseconds);
            var settledCamp = RunCamp.Reconcile(camp: camp ?? current.Camp, population: settled,
                    inventory: items, world: settledWorld);
            settled = CampShelter.Settle(population: settled, camp: settledCamp, inventory: items,
                    world: settledWorld, definitions: current.Definitions);

            var snapshot = new FoundationSnapshot(sessionId: current.Snapshot.SessionId,
                    revision: checked(current.Snapshot.Revision + 1), participants: assigned.Participants);
            Publication = new RunPublication(snapshot: snapshot, world: settledWorld,
                    elapsedMilliseconds: current.ElapsedMilliseconds, definitions: current.Definitions,
                    population: settled, inventory: items, combat: combat ?? current.Combat,
                    loot: settledLoot, succession: assigned.State, camp: settledCamp);
            return true;
        }
        catch (Exception error) when (error is InvalidDataException or OverflowException)
        {
            return false;
        }
    }

    /// <summary>
    /// Gives the session an empty memory of the camp trials. Each run that replaces the current one needs it: a saved
    /// run can bring other rules for the same things (<see cref="RunSavedLayout"/>) and an earlier clock.
    /// </summary>
    internal void ForgetTrials()
    {
        _trials = new CampTrials();
    }

    internal static bool ValidInventory(RunPublication current, RunInventory candidate, RunPopulation population)
    {
        return RunInventoryRules.KeepsIdentities(current: current.Inventory, candidate: candidate)
                && RunInventoryRules.IsValid(inventory: candidate, definitions: current.Definitions,
                        population: population)
                && (current.Inventory.SavedLayout?.AllowsContinuation(before: current.Inventory, after: candidate,
                        definitions: current.Definitions) ?? true);
    }

    private readonly FoundationSession _owner;

    /// <summary>The memory of the camp trials of the current run. It changes no decision and is not saved.</summary>
    private CampTrials _trials = new();
    private Lock Gate => _owner.Gate;
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents => _owner.Intents;
    private RunPublication Publication { get => _owner.Publication; set => _owner.Publication = value; }

    private RunPublication FinishStep(RunPublication current, FoundationSnapshot snapshot,
            ProjectileFrame flight, long elapsed)
    {
        RunInventory inventory = flight.Inventory;
        if (!ReferenceEquals(objA: inventory, objB: current.Inventory))
        {
            if (!ValidInventory(current: current, candidate: inventory, population: flight.Population))
            {
                throw new InvalidDataException(message: "RUN_PROJECTILE_INVENTORY");
            }

            inventory = RunQuickReferences.Invalidate(inventory: inventory, definitions: current.Definitions);
        }

        (CampBundle tick, LootState acted) = AdvanceCamp(current: current, snapshot: snapshot,
                flight: flight, inventory: inventory, elapsed: elapsed);
        (RunWorld world, LootState loot) = RunDeathAndLoot.Reconcile(world: tick.World,
                inventory: tick.Inventory, loot: acted, now: elapsed, delay: current.Definitions.LootEmptyDelay);
        RunPopulation population = ReferenceEquals(objA: world, objB: current.World) ? tick.Population
                : RefreshRest(population: tick.Population, world: world);
        SuccessionFrame assigned = RunSuccession.Settle(population: population, participants: snapshot.Participants,
                loot: loot, state: current.Succession);
        if (assigned.Participants != snapshot.Participants)
        {
            snapshot = new FoundationSnapshot(sessionId: snapshot.SessionId, revision: snapshot.Revision,
                    participants: assigned.Participants);
        }

        population = RunPosture.Settle(population: assigned.Population, inventory: tick.Inventory, now: elapsed);
        var camp = RunCamp.Reconcile(camp: tick.Camp, population: population, inventory: tick.Inventory,
                world: world);
        population = CampShelter.Settle(population: population, camp: camp, inventory: tick.Inventory,
                world: world, definitions: current.Definitions);
        return new RunPublication(snapshot: snapshot, world: world, elapsedMilliseconds: elapsed,
                definitions: current.Definitions, population: population, inventory: tick.Inventory,
                combat: tick.Combat, loot: loot, succession: assigned.State, camp: camp);
    }

    private (CampBundle tick, LootState loot) AdvanceCamp(RunPublication current,
            FoundationSnapshot snapshot, ProjectileFrame flight, RunInventory inventory, long elapsed)
    {
        var candidate = new CampBundle(camp: current.Camp, population: flight.Population, inventory: inventory,
                world: flight.World, combat: flight.Combat);
        var interval = new CampInterval(previous: current.ElapsedMilliseconds, now: elapsed,
                definitions: current.Definitions, trials: _trials);
        (CampBundle tick, LootState loot) = ActCamp(current: current, snapshot: snapshot,
                loot: flight.Loot, tick: RunCamp.Advance(candidate: candidate, interval: interval), interval: interval);
        if (!ReferenceEquals(objA: tick.Inventory, objB: candidate.Inventory))
        {
            if (!ValidInventory(current: current, candidate: tick.Inventory, population: tick.Population))
            {
                throw new InvalidDataException(message: "RUN_CAMP_INVENTORY");
            }

            tick = tick.WithInventory(inventory: RunQuickReferences.Invalidate(inventory: tick.Inventory,
                    definitions: current.Definitions));
        }

        if (!ReferenceEquals(objA: tick.World, objB: candidate.World))
        {
            tick.World.Validate();
        }

        return (tick, loot);
    }

    /// <summary>
    /// Runs the camp's post-tick action phase over one candidate root and applies deaths for the fatal hits it adds;
    /// when it changes nothing, every instance stays the same and no death is applied.
    /// </summary>
    private static (CampBundle tick, LootState loot) ActCamp(RunPublication current,
            FoundationSnapshot snapshot, LootState loot, CampBundle tick, CampInterval interval)
    {
        var root = new RunPublication(snapshot: snapshot, world: tick.World, elapsedMilliseconds: interval.Now,
                definitions: current.Definitions, population: tick.Population, inventory: tick.Inventory,
                combat: tick.Combat, loot: loot, succession: current.Succession, camp: tick.Camp);
        CampBundle acted = CampActionPhase.Act(root: root, interval: interval);
        int known = tick.Combat.FatalHits.Length;
        if (acted.Combat.FatalHits.Length <= known)
        {
            return (acted, loot);
        }

        LootFrame deaths = RunDeathAndLoot.ApplyDeaths(world: acted.World, population: acted.Population,
                inventory: acted.Inventory, state: loot, hits: [.. acted.Combat.FatalHits.Skip(count: known)]);
        return (new CampBundle(camp: acted.Camp, population: deaths.Population, inventory: deaths.Inventory,
                world: deaths.World, combat: acted.Combat), deaths.Loot);
    }

    private static RunPopulation RefreshRest(RunPopulation population, RunWorld world)
    {
        foreach (RunSurvivor survivor in population.Survivors)
        {
            population = population.Replace(previous: survivor, current:
                    RunVitals.RecheckRest(survivor: survivor, world: world));
        }

        return population;
    }

    private RunPopulation AdvancePopulation(RunPublication current, ProjectileFrame frame, decimal previous,
            decimal elapsed)
    {
        RunPopulation population = frame.Population;
        foreach (RunSurvivor survivor in frame.Population.Survivors)
        {
            if (survivor.Health <= 0)
            {
                continue;
            }

            (FoundationHeldIntent? intent, long generation) = MovementControl(current: current, survivor: survivor);
            RunSurvivor next = RunLocomotion.Advance(survivor: survivor, definitions: current.Definitions,
                    inventory: frame.Inventory, world: frame.World, intent: intent,
                    generation: generation, previous: previous, current: elapsed);
            population = population.Replace(previous: survivor, current: next);
        }

        return population;
    }

    private (FoundationHeldIntent? intent, long generation) MovementControl(RunPublication current,
            RunSurvivor survivor)
    {
        ControlLease? lease = current.Population.Leases.FirstOrDefault(predicate: live =>
                StringComparer.Ordinal.Equals(x: live.SurvivorId, y: survivor.Id));
        if (lease is null)
        {
            return (current.Camp.IntentFor(survivorId: survivor.Id), 0);
        }

        FoundationHeldIntent? intent = RunExternalAccess.Controller(current: current, lease: lease) is not null
                && Intents.TryGetValue(key: lease.BindingId,
                        value: out (long generation, FoundationHeldIntent intent) held)
                && held.generation == lease.Generation ? held.intent : null;
        return (intent, lease.Generation);
    }

    private static FoundationParticipantState AdvanceParticipant(FoundationParticipantState participant,
            RunPopulation started, RunPopulation population, long elapsedMilliseconds)
    {
        if (!participant.Ready || started.FindLivingControl(bindingId: participant.BindingId) is not { } lease)
        {
            return participant;
        }

        RunSurvivor survivor = population.ForLease(lease: lease);
        FoundationActorState actor = participant.Actor;
        var moved = new FoundationActorState(sessionId: actor.SessionId, playerId: actor.PlayerId,
                actorId: actor.ActorId, positionSubunits: survivor.PositionSubunits, facing: survivor.Facing,
                elapsedMilliseconds: checked(actor.ElapsedMilliseconds + elapsedMilliseconds));
        return new FoundationParticipantState(bindingId: participant.BindingId, label: participant.Label,
                slot: participant.Slot, ready: participant.Ready, actor: moved);
    }
}
