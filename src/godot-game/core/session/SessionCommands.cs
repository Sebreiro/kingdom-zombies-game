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

    /// <summary>
    /// Attacks with the survivor that the controller leads: with the one <paramref name="hand"/>, or with the whole
    /// body when no hand is named. A <paramref name="heavy"/> blow of the hand is accepted and paid now and hits later,
    /// so its outcome has no hits.
    /// </summary>
    internal CombatOutcome Attack(ItemActionController controller, long sequence, CombatAim? aim = null,
            CombatHand? hand = null, bool heavy = false)
    {
        return Lead(controller: controller, sequence: sequence, turns: aim is not null, letsDown: true,
                prepare: (current, attacker) => RunCombat.Prepare(current: current, attacker: attacker, aim: aim,
                        hand: hand, heavy: heavy));
    }

    /// <summary>
    /// Kicks the nearest enemies back with the survivor that the controller leads. It shares its sequence with the
    /// attacks, so a request to draw the bow that is older than the kick is stale. A refused shove changes nothing, and
    /// a drawn bow stays drawn.
    /// </summary>
    internal CombatOutcome Shove(ItemActionController controller, long sequence, CombatAim aim)
    {
        return Lead(controller: controller, sequence: sequence, turns: true, letsDown: false,
                prepare: (current, survivor) => RunShove.Prepare(current: current, survivor: survivor, aim: aim));
    }

    internal CombatOutcome AttackUncontrolled(string survivorId, long sequence, CombatAim? aim = null)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            RunSurvivor? attacker = current.Population.Survivors.FirstOrDefault(predicate: survivor =>
                    StringComparer.Ordinal.Equals(x: survivor.Id, y: survivorId));
            if (!Open || attacker is not { Health: > 0 } || current.Population.Leases.Any(predicate: lease =>
                    StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: survivorId)))
            {
                return new CombatOutcome(status: CombatStatus.AccessLost);
            }

            return AcceptAttack(current: current, attacker: attacker, generation: 0, sequence: sequence,
                    letsDown: true, prepare: (root, body) => RunCombat.Prepare(current: root, attacker: body,
                            aim: aim));
        }
    }

    internal CombatBowView? ReadBow(ItemActionController controller, CombatAim aim)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            return lease is null ? null : RunCombat.ViewBow(inventory: current.Inventory,
                    survivor: current.Population.ForLease(lease: lease), aim: aim);
        }
    }

    internal (bool accepted, LocomotionBlock reason) TryAcceptMotion(ItemActionController controller,
            long sequence, LocomotionInput input)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            if (lease is null || !_owner.Roster.FreshIntent(lease: lease, sequence: sequence))
            {
                return (false, LocomotionBlock.None);
            }

            RunSurvivor survivor = current.Population.ForLease(lease: lease);
            RunSurvivor moved = input.Direction == 0 && !input.Jump ? survivor
                    : RunPosture.WithBag(survivor: survivor, open: false, now: current.ElapsedMilliseconds);
            LocomotionBlock reason = LocomotionBlock.None;
            if (input.Jump)
            {
                LocomotionBurden load = RunLocomotion.Load(inventory: current.Inventory,
                        definitions: current.Definitions, survivorId: survivor.Id);
                (RunSurvivor? jumped, reason) = RunLocomotion.Jump(survivor: moved,
                        definitions: current.Definitions, load: load, now: current.ElapsedMilliseconds);
                moved = jumped ?? moved;
            }

            if (!ReferenceEquals(objA: moved, objB: survivor)
                    && !_owner.Revisions.TryPublish(participants: current.Snapshot.Participants,
                            population: current.Population.Replace(previous: survivor, current: moved)))
            {
                return (false, LocomotionBlock.None);
            }

            Intents[lease.BindingId] = (lease.Generation, new FoundationHeldIntent(sequence: sequence,
                    direction: input.Direction, sprint: input.Sprint, look: input.Look));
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

    /// <summary>
    /// Publishes an edited inventory with its change. The survivor who acts, when named, reaches out if the edit put
    /// more items on it.
    /// </summary>
    internal bool TryEditInventory(Func<RunInventory, RunDefinitions, RunPopulation, RunInventory?> edit,
            out ItemTransferChange? change, LootDropSite? drop = null, string? survivorId = null)
    {
        lock (Gate)
        {
            change = null;
            if (!Open)
            {
                return false;
            }

            RunPublication current = Publication;
            RunInventory? candidate = edit(arg1: current.Inventory, arg2: current.Definitions,
                    arg3: current.Population);
            return candidate is not null && PublishInventory(current: current, candidate: candidate,
                    population: RunPosture.PickUp(population: current.Population, survivorId: survivorId,
                            before: current.Inventory, after: candidate, now: current.ElapsedMilliseconds),
                    change: out change, drop: drop);
        }
    }

    /// <summary>
    /// Gets the living control of an authenticated controller, or null when it is gone or the run has ended.
    /// </summary>
    internal ControlLease? CurrentControl(RunPublication current, ItemActionController controller)
    {
        return Open && StringComparer.Ordinal.Equals(x: current.Snapshot.SessionId, y: controller.SessionId)
                && current.Population.FindLivingControl(bindingId: controller.BindingId) is { } lease
                && lease.Generation == controller.Generation
                && RunExternalAccess.Controller(current: current, lease: lease) is not null ? lease : null;
    }

    private readonly FoundationSession _owner;
    private Lock Gate => _owner.Gate;
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents => _owner.Intents;
    private Dictionary<string, (long generation, long sequence, FoodStatus status)> FoodRequests => _owner.FoodRequests;
    private Dictionary<(string id, long generation), (long sequence, CombatStatus status)> AttackRequests =>
            _owner.AttackRequests;
    private Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> CampRequests =>
            _owner.CampRequests;
    private RunPublication Publication => _owner.Publication;

    /// <summary>Is true while the session is active and the run has not ended.</summary>
    private bool Open => _owner.Active && !_owner.Publication.Campaign.Ended;

    /// <summary>
    /// Attacks with the survivor that the controller leads. After an accepted attack that <paramref name="turns"/> the
    /// survivor, a held movement looks to the same side.
    /// </summary>
    private CombatOutcome Lead(ItemActionController controller, long sequence, bool turns, bool letsDown,
            Func<RunPublication, RunSurvivor, (CombatStatus status, CombatCandidate? candidate)> prepare)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            ControlLease? lease = CurrentControl(current: current, controller: controller);
            if (lease is null)
            {
                return new CombatOutcome(status: CombatStatus.AccessLost);
            }

            CombatOutcome outcome = AcceptAttack(current: current,
                    attacker: current.Population.ForLease(lease: lease), generation: lease.Generation,
                    sequence: sequence, letsDown: letsDown, prepare: prepare);
            if (turns && outcome is { Status: CombatStatus.Accepted, Replayed: false })
            {
                _owner.Postures.Look(lease: lease, side: Publication.Population.ForLease(lease: lease).Facing);
            }

            return outcome;
        }
    }

    /// <summary>
    /// Answers one attack at most once for its sequence. A refused attack that <paramref name="letsDown"/> also lets
    /// the string of a drawn bow down.
    /// </summary>
    private CombatOutcome AcceptAttack(RunPublication current, RunSurvivor attacker, long generation,
            long sequence, bool letsDown,
            Func<RunPublication, RunSurvivor, (CombatStatus status, CombatCandidate? candidate)> prepare)
    {
        if (sequence <= 0)
        {
            return new CombatOutcome(status: CombatStatus.StaleRequest);
        }

        (string id, long generation) key = (attacker.Id, generation);
        if (AttackRequests.TryGetValue(key: key, value: out (long sequence, CombatStatus status) previous)
                && sequence <= previous.sequence)
        {
            bool replayed = sequence == previous.sequence;
            return new CombatOutcome(status: replayed ? previous.status : CombatStatus.StaleRequest,
                    replayed: replayed);
        }

        (CombatStatus status, CombatCandidate? candidate) = prepare(arg1: current, arg2: attacker);
        if (candidate is not null && !PublishAttack(current: current, candidate: candidate))
        {
            status = CombatStatus.Rejected;
        }

        if (letsDown && status != CombatStatus.Accepted && attacker.Draw is not null)
        {
            _ = _owner.Revisions.TryPublish(participants: current.Snapshot.Participants,
                    population: current.Population.Replace(previous: attacker, current: attacker with { Draw = null }));
        }

        AttackRequests[key] = (sequence, status);
        return status == CombatStatus.Accepted && candidate is not null
                ? new CombatOutcome(status: status, hits: candidate.Hits, arrowId: candidate.ArrowId)
                : new CombatOutcome(status: status);
    }

    private bool PublishAttack(RunPublication current, CombatCandidate candidate)
    {
        LootFrame frame = RunDeathAndLoot.ApplyDeaths(world: candidate.World,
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
            out ItemTransferChange? change, LootDropSite? drop = null)
    {
        change = null;
        if (!Open || !ReferenceEquals(objA: current, objB: Publication)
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
        if (actor.IsDown(now: current.ElapsedMilliseconds))
        {
            return CampActionStatus.Rejected;
        }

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

        return prepared.Candidate is { } candidate && PublishCamp(current: current, candidate: candidate,
                population: RunPosture.Reach(population: candidate.Population ?? current.Population,
                        survivorId: actor.Id, now: current.ElapsedMilliseconds))
                ? CampActionStatus.Accepted : CampActionStatus.Rejected;
    }

    private bool PublishCamp(RunPublication current, CampCandidate candidate, RunPopulation population)
    {
        if (!Open || !ReferenceEquals(objA: current, objB: Publication))
        {
            return false;
        }

        RunInventory? inventory = candidate.Inventory;
        if (inventory is not null && !ReferenceEquals(objA: inventory, objB: current.Inventory))
        {
            if (!SessionRevisions.ValidInventory(current: current, candidate: inventory, population: population))
            {
                return false;
            }

            inventory = RunQuickReferences.Invalidate(inventory: inventory, definitions: current.Definitions);
        }

        return _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, world: candidate.World,
                population: population, inventory: inventory, camp: candidate.Camp,
                campaign: candidate.Campaign);
    }
}
