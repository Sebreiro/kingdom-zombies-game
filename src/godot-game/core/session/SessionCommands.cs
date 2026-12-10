using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Applies one living controller's commands to a <see cref="FoundationSession"/> under its lock: attacks,
/// motion, food, camp actions and inventory edits, each request sequence at most once.
/// </summary>
internal sealed class SessionCommands
{
    internal SessionCommands(FoundationSession owner)
    {
        _owner = owner;
    }

    internal RunCombat.Outcome Attack(ItemActionController controller, long sequence, RunCombat.Aim? aim = null)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            return lease is null ? new RunCombat.Outcome(status: RunCombat.Status.AccessLost)
                    : AcceptAttack(current: current, attacker: current.Population.ForLease(lease: lease),
                            generation: lease.Generation, sequence: sequence, aim: aim);
        }
    }

    internal RunCombat.Outcome AttackUncontrolled(string survivorId, long sequence, RunCombat.Aim? aim = null)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            RunSurvivor? attacker = current.Population.Survivors.FirstOrDefault(predicate: survivor =>
                    StringComparer.Ordinal.Equals(x: survivor.Id, y: survivorId));
            if (!Active || attacker is not { Health: > 0 } || current.Population.Leases.Any(predicate: lease =>
                    StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: survivorId)))
            {
                return new RunCombat.Outcome(status: RunCombat.Status.AccessLost);
            }

            return AcceptAttack(current: current, attacker: attacker, generation: 0, sequence: sequence, aim: aim);
        }
    }

    internal RunCombat.BowView? ReadBow(ItemActionController controller, RunCombat.Aim aim)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            return lease is null ? null : RunCombat.ViewBow(inventory: current.Inventory,
                    survivor: current.Population.ForLease(lease: lease), aim: aim);
        }
    }

    internal (bool accepted, RunLocomotion.Block reason) TryAcceptMotion(ItemActionController controller,
            long sequence, RunLocomotion.Input input)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            if (lease is null || !_owner.Roster.FreshIntent(lease: lease, sequence: sequence))
            {
                return (false, RunLocomotion.Block.None);
            }

            RunLocomotion.Block reason = RunLocomotion.Block.None;
            if (input.Jump)
            {
                RunSurvivor survivor = current.Population.ForLease(lease: lease);
                RunLocomotion.Burden load = RunLocomotion.Load(inventory: current.Inventory,
                        definitions: current.Definitions, survivorId: survivor.Id);
                (RunSurvivor? jumped, reason) = RunLocomotion.Jump(survivor: survivor,
                        definitions: current.Definitions, load: load, now: current.ElapsedMilliseconds);
                if (jumped is not null && !_owner.Revisions.TryPublish(participants: current.Snapshot.Participants,
                        population: current.Population.Replace(previous: survivor, current: jumped)))
                {
                    return (false, RunLocomotion.Block.None);
                }
            }

            Intents[lease.BindingId] = (lease.Generation, new FoundationHeldIntent(sequence: sequence,
                    direction: input.Direction, sprint: input.Sprint));
            return (true, reason);
        }
    }

    internal FoodResult ConsumeFood(ItemActionController controller, long sequence, FoodRequest request)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            if (lease is null)
            {
                return new FoodResult(status: FoodStatus.AccessLost, survivor: null);
            }

            RunSurvivor survivor = current.Population.ForLease(lease: lease);
            if (sequence <= 0)
            {
                return new FoodResult(status: FoodStatus.StaleRequest, survivor: survivor);
            }

            if (FoodRequests.TryGetValue(key: lease.BindingId,
                    value: out (long generation, long sequence, FoodStatus status) previous)
                    && previous.generation == lease.Generation && sequence <= previous.sequence)
            {
                bool replayed = sequence == previous.sequence;
                return new FoodResult(status: replayed ? previous.status : FoodStatus.StaleRequest,
                        survivor: survivor, replayed: replayed);
            }

            FoodStatus status = RunFood.Prepare(current: current, survivor: survivor, request: request,
                    inventory: out RunInventory? candidate, fed: out RunSurvivor? fed);
            if (candidate is not null && fed is not null)
            {
                RunPopulation population = current.Population.Replace(previous: survivor, current: fed);
                if (PublishInventory(current: current, candidate: candidate, population: population, change: out _))
                {
                    survivor = fed;
                }
                else
                {
                    status = FoodStatus.Rejected;
                }
            }

            FoodRequests[lease.BindingId] = (lease.Generation, sequence, status);
            return new FoodResult(status: status, survivor: survivor);
        }
    }

    /// <summary>Commits one camp command from the current living controller at most once per sequence.</summary>
    internal (CampActionStatus status, bool replayed) ApplyCampAction(ItemActionController controller,
            long sequence, string kind, Func<RunPublication, RunSurvivor, PreparedCampAction> prepare)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            if (lease is null)
            {
                return (CampActionStatus.AccessLost, false);
            }

            if (!RunCamp.ActionKinds.Contains(item: kind, equalityComparer: StringComparer.Ordinal))
            {
                return (CampActionStatus.InvalidAction, false);
            }

            if (sequence <= 0)
            {
                return (CampActionStatus.StaleRequest, false);
            }

            if (CampRequests.TryGetValue(key: lease.BindingId, value: out (long generation, long sequence,
                    string kind, CampActionStatus status) previous)
                    && previous.generation == lease.Generation && sequence <= previous.sequence)
            {
                return sequence == previous.sequence && StringComparer.Ordinal.Equals(x: kind, y: previous.kind)
                        ? (previous.status, true) : (CampActionStatus.StaleRequest, false);
            }

            CampActionStatus status = CommitCamp(current: current, actor: current.Population.ForLease(lease: lease),
                    prepare: prepare);
            CampRequests[lease.BindingId] = (lease.Generation, sequence, kind, status);
            return (status, false);
        }
    }

    internal bool TryEditInventory(Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit)
    {
        return TryEditInventory(edit: edit, change: out _);
    }

    internal bool TryEditInventory(Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit,
            out ItemTransferChange? change, RunDeathAndLoot.DropSite? drop = null)
    {
        lock (Gate)
        {
            change = null;
            if (!Active)
            {
                return false;
            }

            RunPublication current = Publication;
            RunInventory? candidate = edit(arg1: current.Inventory, arg2: current.Definitions,
                    arg3: current.Population);
            return candidate is not null && PublishInventory(current: current, candidate: candidate,
                    population: current.Population, change: out change, drop: drop);
        }
    }

    private readonly FoundationSession _owner;
    private Lock Gate => _owner.Gate;
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents => _owner.Intents;
    private Dictionary<string, (long generation, long sequence, FoodStatus status)> FoodRequests => _owner.FoodRequests;
    private Dictionary<(string id, long generation), (long sequence, RunCombat.Status status)> AttackRequests =>
            _owner.AttackRequests;
    private Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> CampRequests =>
            _owner.CampRequests;
    private RunPublication Publication => _owner.Publication;
    private bool Active => _owner.Active;

    private ControlLease? CurrentControl(RunPublication current, ItemActionController controller)
    {
        return Active && StringComparer.Ordinal.Equals(x: current.Snapshot.SessionId, y: controller.SessionId)
                && current.Population.FindLivingControl(bindingId: controller.BindingId) is { } lease
                && lease.Generation == controller.Generation
                && RunExternalAccess.Controller(current: current, lease: lease) is not null ? lease : null;
    }

    private RunCombat.Outcome AcceptAttack(RunPublication current, RunSurvivor attacker, long generation,
            long sequence, RunCombat.Aim? aim)
    {
        if (sequence <= 0)
        {
            return new RunCombat.Outcome(status: RunCombat.Status.StaleRequest);
        }

        (string id, long generation) key = (attacker.Id, generation);
        if (AttackRequests.TryGetValue(key: key, value: out (long sequence, RunCombat.Status status) previous)
                && sequence <= previous.sequence)
        {
            bool replayed = sequence == previous.sequence;
            return new RunCombat.Outcome(status: replayed ? previous.status : RunCombat.Status.StaleRequest,
                    replayed: replayed);
        }

        (RunCombat.Status status, RunCombat.Candidate? candidate) = RunCombat.Prepare(current: current,
                attacker: attacker, aim: aim);
        if (candidate is not null && !PublishAttack(current: current, candidate: candidate))
        {
            status = RunCombat.Status.Rejected;
        }

        AttackRequests[key] = (sequence, status);
        return status == RunCombat.Status.Accepted && candidate is not null
                ? new RunCombat.Outcome(status: status, hits: candidate.Hits, arrowId: candidate.ArrowId)
                : new RunCombat.Outcome(status: status);
    }

    private bool PublishAttack(RunPublication current, RunCombat.Candidate candidate)
    {
        RunDeathAndLoot.Frame frame = RunDeathAndLoot.ApplyDeaths(world: current.World,
                population: candidate.Population, inventory: candidate.Inventory, state: current.Loot,
                hits: candidate.Hits);
        if (!ReferenceEquals(objA: current.Inventory, objB: frame.Inventory)
                && !SessionRevisions.ValidInventory(current: current, candidate: frame.Inventory,
                        population: frame.Population))
        {
            return false;
        }

        RunInventory inventory = RunQuickReferences.Invalidate(inventory: frame.Inventory,
                definitions: current.Definitions);
        return _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, population: frame.Population,
                inventory: inventory, world: frame.World, combat: candidate.Combat, loot: frame.Loot);
    }

    private bool PublishInventory(RunPublication current, RunInventory candidate, RunPopulation population,
            out ItemTransferChange? change, RunDeathAndLoot.DropSite? drop = null)
    {
        change = null;
        if (!Active || !ReferenceEquals(objA: current, objB: Publication)
                || ReferenceEquals(objA: candidate, objB: current.Inventory)
                || !SessionRevisions.ValidInventory(current: current, candidate: candidate, population: population))
        {
            return false;
        }

        RunInventory updated = RunQuickReferences.Invalidate(inventory: candidate, definitions: current.Definitions);
        if (!_owner.Revisions.TryPublish(participants: current.Snapshot.Participants, population: population,
                inventory: updated, world: drop?.World, loot: drop?.Loot))
        {
            return false;
        }

        change = new ItemTransferChange(before: current.Inventory, after: updated);
        return true;
    }

    private CampActionStatus CommitCamp(RunPublication current, RunSurvivor actor,
            Func<RunPublication, RunSurvivor, PreparedCampAction> prepare)
    {
        PreparedCampAction prepared;
        try
        {
            prepared = prepare(arg1: current, arg2: actor);
        }
        catch (Exception error) when (error is InvalidDataException or OverflowException or JsonException)
        {
            return CampActionStatus.InvalidAction;
        }

        if (prepared.Status != CampActionStatus.Accepted)
        {
            return prepared.Status;
        }

        return prepared.Candidate is { } candidate && PublishCamp(current: current, candidate: candidate)
                ? CampActionStatus.Accepted : CampActionStatus.Rejected;
    }

    private bool PublishCamp(RunPublication current, CampCandidate candidate)
    {
        if (!Active || !ReferenceEquals(objA: current, objB: Publication))
        {
            return false;
        }

        RunInventory? inventory = candidate.Inventory;
        if (inventory is not null && !ReferenceEquals(objA: inventory, objB: current.Inventory))
        {
            if (!SessionRevisions.ValidInventory(current: current, candidate: inventory,
                    population: candidate.Population ?? current.Population))
            {
                return false;
            }

            inventory = RunQuickReferences.Invalidate(inventory: inventory, definitions: current.Definitions);
        }

        return _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, world: candidate.World,
                population: candidate.Population, inventory: inventory, camp: candidate.Camp);
    }
}
