using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Zombies;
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
            if (current.Campaign.Ended)
            {
                return;
            }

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
            LootState? loot = null, SuccessionState? succession = null, RunCamp? camp = null,
            RunCampaign? campaign = null)
    {
        try
        {
            world?.Validate();
            RunPublication current = Publication;
            CampaignFrame frame = RunCampaign.Settle(moment: new CampaignMoment(previous: current,
                    interval: TickInterval(current: current, now: current.ElapsedMilliseconds),
                    campaign: campaign ?? current.Campaign, candidate: new CampBundle(camp: camp ?? current.Camp,
                            population: population ?? current.Population, inventory: inventory ?? current.Inventory,
                            world: world ?? current.World, combat: combat ?? current.Combat),
                    loot: loot ?? current.Loot));
            RunInventory items = frame.Candidate.Inventory;
            (RunWorld settledWorld, LootState settledLoot) = RunDeathAndLoot.Reconcile(
                    world: frame.Candidate.World, inventory: items, loot: frame.Loot,
                    now: current.ElapsedMilliseconds, delay: current.Definitions.LootEmptyDelay);
            if (!ReferenceEquals(objA: settledWorld, objB: world ?? current.World))
            {
                settledWorld.Validate();
            }

            RunPopulation updated = frame.Candidate.Population;
            updated = ReferenceEquals(objA: settledWorld, objB: current.World) ? updated
                    : RefreshRest(population: updated, world: settledWorld);
            SuccessionFrame assigned = RunSuccession.Settle(population: updated, participants: [.. participants],
                    loot: settledLoot, state: RunSuccession.WhileOpen(state: succession ?? current.Succession,
                            ended: frame.Campaign.Ended));
            RunCampaign released = AssaultProgress.ReleaseControlled(campaign: frame.Campaign,
                    population: assigned.Population);
            RunPopulation settled = RunPosture.Settle(population: assigned.Population, inventory: items,
                    now: current.ElapsedMilliseconds);
            var settledCamp = RunCamp.Reconcile(camp: frame.Candidate.Camp, population: settled,
                    inventory: items, world: settledWorld);
            settled = RunShields.Settle(population: CampShelter.Settle(population: settled, camp: settledCamp,
                    inventory: items, world: settledWorld, definitions: current.Definitions), inventory: items,
                    rules: current.Definitions.Combat);

            var snapshot = new FoundationSnapshot(sessionId: current.Snapshot.SessionId,
                    revision: checked(current.Snapshot.Revision + 1), participants: Pushed(
                            participants: assigned.Participants, before: current.Population, after: settled));
            Publication = new RunPublication(snapshot: snapshot, world: settledWorld,
                    elapsedMilliseconds: current.ElapsedMilliseconds, definitions: current.Definitions,
                    population: settled, inventory: items, combat: frame.Candidate.Combat,
                    loot: settledLoot, succession: assigned.State, camp: settledCamp,
                    campaign: released);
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

    /// <summary>
    /// Gets the interval of a step with the campaign of the current root. A command uses the current time, so its
    /// interval is empty. Without a memory of the trials every trial runs.
    /// </summary>
    internal static CampInterval TickInterval(RunPublication current, long now, CampTrials? trials = null)
    {
        return new CampInterval(previous: current.ElapsedMilliseconds, now: now, definitions: current.Definitions,
                campaign: current.Campaign, trials: trials);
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

        CampInterval interval = TickInterval(current: current, now: elapsed, trials: _trials);
        (CampBundle ticked, LootState acted) = AdvanceCamp(current: current, snapshot: snapshot,
                flight: flight, inventory: inventory, interval: interval);
        CampaignFrame frame = RunCampaign.Settle(moment: new CampaignMoment(previous: current, interval: interval,
                campaign: current.Campaign, candidate: ticked, loot: acted));
        CampBundle tick = frame.Candidate;
        if (!ReferenceEquals(objA: tick.World, objB: ticked.World))
        {
            tick.World.Validate();
        }

        (RunWorld world, LootState loot) = RunDeathAndLoot.Reconcile(world: tick.World,
                inventory: tick.Inventory, loot: frame.Loot, now: elapsed, delay: current.Definitions.LootEmptyDelay);
        RunPopulation population = ReferenceEquals(objA: world, objB: current.World) ? tick.Population
                : RefreshRest(population: tick.Population, world: world);
        SuccessionFrame assigned = RunSuccession.Settle(population: population, participants: snapshot.Participants,
                loot: loot, state: RunSuccession.WhileOpen(state: current.Succession,
                        ended: frame.Campaign.Ended));
        RunCampaign released = AssaultProgress.ReleaseControlled(campaign: frame.Campaign,
                population: assigned.Population);
        ImmutableArray<FoundationParticipantState> participants = Pushed(participants: assigned.Participants,
                before: flight.Population, after: assigned.Population);
        if (participants != snapshot.Participants)
        {
            snapshot = new FoundationSnapshot(sessionId: snapshot.SessionId, revision: snapshot.Revision,
                    participants: participants);
        }

        population = RunPosture.Settle(population: assigned.Population, inventory: tick.Inventory, now: elapsed);
        var camp = RunCamp.Reconcile(camp: tick.Camp, population: population, inventory: tick.Inventory,
                world: world);
        population = RunShields.Settle(population: CampShelter.Settle(population: population, camp: camp,
                inventory: tick.Inventory, world: world, definitions: current.Definitions),
                inventory: tick.Inventory, rules: current.Definitions.Combat);
        return new RunPublication(snapshot: snapshot, world: world, elapsedMilliseconds: elapsed,
                definitions: current.Definitions, population: population, inventory: tick.Inventory,
                combat: tick.Combat, loot: loot, succession: assigned.State, camp: camp, campaign: released);
    }

    private static (CampBundle tick, LootState loot) AdvanceCamp(RunPublication current,
            FoundationSnapshot snapshot, ProjectileFrame flight, RunInventory inventory, CampInterval interval)
    {
        CampBundle candidate = HostileContacts.Follow(candidate: new CampBundle(camp: current.Camp,
                population: flight.Population, inventory: inventory, world: flight.World, combat: flight.Combat));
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
    /// Lands the due heavy blows of the players, runs the camp's post-tick action phase and the strikes of the zombies
    /// over one candidate root, and applies deaths for the fatal hits they add; when they change nothing, every
    /// instance stays the same and no death is applied.
    /// </summary>
    private static (CampBundle tick, LootState loot) ActCamp(RunPublication current,
            FoundationSnapshot snapshot, LootState loot, CampBundle tick, CampInterval interval)
    {
        var root = new RunPublication(snapshot: snapshot, world: tick.World, elapsedMilliseconds: interval.Now,
                definitions: current.Definitions, population: tick.Population, inventory: tick.Inventory,
                combat: tick.Combat, loot: loot, succession: current.Succession, camp: tick.Camp,
                campaign: current.Campaign);
        root = RunHeavyBlow.LandAll(frame: root);
        CampBundle acted = CampActionPhase.Act(root: root, interval: interval);
        acted = ZombieStrikes.Act(root: RunCampPolicy.Frame(root: root, bundle: acted), interval: interval);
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

    /// <summary>Ends the rest of every survivor whose place is no longer safe. Only a started rest can end.</summary>
    private static RunPopulation RefreshRest(RunPopulation population, RunWorld world)
    {
        foreach (RunSurvivor survivor in population.Survivors.Where(predicate: row => row.RestStartedAt.HasValue))
        {
            population = population.Replace(previous: survivor, current:
                    RunVitals.RecheckRest(survivor: survivor, world: world));
        }

        return population;
    }

    /// <summary>Moves every living row over the slice; the same population comes back when no row changes.</summary>
    private RunPopulation AdvancePopulation(RunPublication current, ProjectileFrame frame, decimal previous,
            decimal elapsed)
    {
        RunPopulation population = frame.Population;
        var rows = population.Survivors.ToBuilder();
        bool changed = false;
        for (int index = 0; index < rows.Count; index++)
        {
            RunSurvivor survivor = rows[index];
            if (survivor.Health <= 0)
            {
                continue;
            }

            (FoundationHeldIntent? intent, long generation, decimal? stopX) = MovementControl(current: current,
                    survivor: survivor);
            RunSurvivor next = RunLocomotion.Advance(survivor: survivor, definitions: current.Definitions,
                    inventory: frame.Inventory, world: frame.World, intent: intent,
                    generation: generation, previous: previous, current: elapsed, stopX: stopX);
            if (next != survivor)
            {
                rows[index] = next;
                changed = true;
            }
        }

        return changed ? new RunPopulation(survivors: rows.ToImmutable(), leases: population.Leases,
                issuedBindings: population.IssuedBindings, lastControlGeneration: population.LastControlGeneration)
                : population;
    }

    /// <summary>
    /// Gets how a row moves in the step that begins now. A row that is down at its beginning does not move in all of
    /// it.
    /// </summary>
    private (FoundationHeldIntent? intent, long generation, decimal? stopX) MovementControl(
            RunPublication current, RunSurvivor survivor)
    {
        if (survivor.IsDown(now: current.ElapsedMilliseconds))
        {
            return (null, 0, null);
        }

        ControlLease? lease = current.Population.Leases.FirstOrDefault(predicate: live =>
                StringComparer.Ordinal.Equals(x: live.SurvivorId, y: survivor.Id));
        if (lease is null)
        {
            return ZombieMovement.Control(current: current, survivor: survivor);
        }

        FoundationHeldIntent? intent = RunExternalAccess.Controller(current: current, lease: lease) is not null
                && Intents.TryGetValue(key: lease.BindingId,
                        value: out (long generation, FoundationHeldIntent intent) held)
                && held.generation == lease.Generation ? held.intent : null;
        return (intent, lease.Generation, null);
    }

    /// <summary>
    /// Puts the actor of each player whose survivor a blow pushed at the new place of the survivor. The movement of a
    /// step placed the actors before. The same list comes back when nobody was pushed.
    /// </summary>
    private static ImmutableArray<FoundationParticipantState> Pushed(
            ImmutableArray<FoundationParticipantState> participants, RunPopulation before, RunPopulation after)
    {
        foreach (FoundationParticipantState participant in participants)
        {
            if (participant.Ready && after.FindLivingControl(bindingId: participant.BindingId) is { } lease)
            {
                RunSurvivor survivor = after.ForLease(lease: lease);
                if (before.Survivors.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.Id,
                        y: survivor.Id)) is { } stood
                        && stood.PositionSubunitsExact != survivor.PositionSubunitsExact)
                {
                    participants = participants.Replace(oldValue: participant,
                            newValue: participant.FollowControl(survivor: survivor));
                }
            }
        }

        return participants;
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
