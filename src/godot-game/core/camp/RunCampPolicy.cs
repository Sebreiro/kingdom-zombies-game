using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Decides every unleased ordinary survivor once per step in DT-07 order over the step's candidate bundle (C-03): it
/// never publishes, never edits sites, territory, resources or orders, and commits each civilian interruption once.
/// </summary>
internal static class RunCampPolicy
{
    /// <summary>Bundles the root's camp, population, inventory, world and combat.</summary>
    internal static RunCamp.Bundle Of(FoundationSession.RunPublication root)
    {
        return new RunCamp.Bundle(camp: root.Camp, population: root.Population, inventory: root.Inventory,
                world: root.World, combat: root.Combat);
    }

    /// <summary>
    /// Decides every living, unleased, ordinary survivor in ordinal ID order; an unauthored territory keeps
    /// stationary NPCs and returns the candidate itself.
    /// </summary>
    internal static RunCamp.Bundle Decide(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        if (!RunCampTerritory.Authored(state: candidate.Camp.Territory))
        {
            return candidate;
        }

        bool night = candidate.Camp.Clock.Night;
        long? nightfall = RunCampClock.Segments(state: candidate.Camp.Clock, interval: interval)
                .FirstOrDefault(predicate: segment => segment.Night && segment.From > interval.Previous)?.From;
        RunCamp.Bundle bundle = candidate;
        foreach (RunPopulation.Survivor survivor in candidate.Population.Ordinary())
        {
            if (candidate.Population.Leased(survivorId: survivor.Id))
            {
                continue;
            }

            var context = new CampPolicyContext(candidate: bundle, interval: interval, night: night,
                    nightfallAt: nightfall);
            bundle = DecideOne(context: context, survivor: survivor);
        }

        return bundle;
    }

    /// <summary>
    /// Gives the walking direction toward targetX: 0 within reach or when the route is not passable, otherwise its
    /// sign. Duties pass a reach of at least one step's walk so that an NPC never oscillates around its target.
    /// </summary>
    internal static int Walk(CampPolicyContext context, RunPopulation.Survivor survivor, long targetX,
            long reachSubunits)
    {
        RunWorld world = context.Candidate.World;
        decimal x = RunCampSafety.ContactX(world: world, survivor: survivor);
        decimal offset = targetX - x;
        return Math.Abs(value: offset) <= reachSubunits
                || !RunCampTerritory.Passable(world: world, fromX: x, toX: targetX) ? 0 : Math.Sign(value: offset);
    }

    /// <summary>
    /// Deposits the cargo the survivor still carries into the stash, stack-first, only within stash reach: items go
    /// in ascending ID order, a deposited or no-longer-carried ID leaves the cargo and an unfit item stays carried
    /// and listed. The same instances come back when nothing changes.
    /// </summary>
    internal static (RunCamp.Bundle candidate, CampActivity activity) Deposit(RunCamp.Bundle candidate,
            RunDefinitions definitions, CampActivity activity)
    {
        RunPopulation.Survivor? survivor = candidate.Population.Survivors.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: activity.SurvivorId));
        if (survivor is null || !RunCampSupplies.AtStash(world: candidate.World, survivor: survivor))
        {
            return (candidate, activity);
        }

        RunInventory inventory = candidate.Inventory;
        ImmutableArray<long>.Builder kept = ImmutableArray.CreateBuilder<long>();
        foreach (long id in activity.Cargo.Order())
        {
            RunInventory.ItemPath? path = inventory.PathTo(itemId: id);
            if (path is null || !path.IsCarriedBy(survivorId: survivor.Id))
            {
                continue;
            }

            RunInventory? deposited = RunStash.Deposit(inventory: inventory, definitions: definitions, expected: path);
            if (deposited is null)
            {
                kept.Add(item: id);
            }
            else
            {
                inventory = deposited;
            }
        }

        CampActivity next = kept.Count == activity.Cargo.Length ? activity : new CampActivity(
                survivorId: activity.SurvivorId, kind: activity.Kind, targetId: activity.TargetId,
                stage: activity.Stage, reason: activity.Reason, cargo: kept.ToImmutable(),
                decidedAt: activity.DecidedAt);
        return (ReferenceEquals(objA: inventory, objB: candidate.Inventory) ? candidate
                : candidate.WithInventory(inventory: inventory), next);
    }

    /// <summary>
    /// Applies a duty outcome: its bundle and activity, plus a camp intent toward its target. A target outside
    /// Guarding and Defending is gated by <see cref="RunCampSafety.Permit"/>: a refusal gives Idle with the outcome's
    /// cargo, no intent and released reservations. Duties also call Permit before committing effects at a spot.
    /// </summary>
    internal static RunCamp.Bundle Apply(CampPolicyContext context, RunPopulation.Survivor survivor,
            CampPolicyOutcome outcome)
    {
        RunCamp.Bundle bundle = outcome.Candidate;
        CampActivity activity = outcome.Activity;
        CampPeopleState people = bundle.Camp.People;
        int direction = 0;
        if (outcome.TargetX is { } target)
        {
            decimal x = RunCampSafety.ContactX(world: bundle.World, survivor: survivor);
            bool gated = activity.Kind is not (CampActivityKind.Guarding
                    or CampActivityKind.Defending);
            if (gated && RunCampSafety.Permit(camp: bundle.Camp, world: bundle.World, fromX: x, toX: target)
                    is not null)
            {
                activity = new CampActivity(survivorId: survivor.Id, kind: CampActivityKind.Idle,
                        targetId: null, stage: 0, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
                people = people.Release(survivorId: survivor.Id);
            }
            else
            {
                direction = Walk(context: context with { Candidate = bundle }, survivor: survivor, targetX: target,
                        reachSubunits: outcome.ReachSubunits);
            }
        }

        people = people.WithActivity(activity: activity).WithIntent(survivorId: survivor.Id, direction: direction);
        RunCamp camp = bundle.Camp.WithPeople(people: people);
        return ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp);
    }

    /// <summary>
    /// Runs the post-tick action phase over one candidate root (C-03): each Defending survivor turns in place toward
    /// the nearest living hostile and strikes with its real equipment or fists through RunCombat.Prepare, then the
    /// duty actions run in order; nothing publishes, and an unauthored territory acts on nothing.
    /// </summary>
    internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
    {
        if (!RunCampTerritory.Authored(state: root.Camp.Territory))
        {
            return Of(root: root);
        }

        FoundationSession.RunPublication frame = root;
        foreach (RunPopulation.Survivor survivor in root.Population.Ordinary())
        {
            if (!root.Population.Leased(survivorId: survivor.Id)
                    && frame.Camp.People.ActivityOf(survivorId: survivor.Id)?.Kind
                            == CampActivityKind.Defending)
            {
                frame = Strike(frame: frame, survivorId: survivor.Id);
            }
        }

        frame = Frame(root: frame, bundle: UpkeepDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: RoleDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: GatherDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: HuntDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: HaulDuty.Act(root: frame, interval: interval));
        frame = Frame(root: frame, bundle: BuildDuty.Act(root: frame, interval: interval));
        return Of(root: frame);
    }

    /// <summary>
    /// Builds a read root from the bundle plus the root's snapshot, elapsed time, definitions, loot and succession;
    /// it serves pure Prepare calls inside the step and is never published.
    /// </summary>
    internal static FoundationSession.RunPublication Frame(FoundationSession.RunPublication root, RunCamp.Bundle bundle)
    {
        if (ReferenceEquals(objA: bundle.Camp, objB: root.Camp)
                && ReferenceEquals(objA: bundle.Population, objB: root.Population)
                && ReferenceEquals(objA: bundle.Inventory, objB: root.Inventory)
                && ReferenceEquals(objA: bundle.World, objB: root.World)
                && ReferenceEquals(objA: bundle.Combat, objB: root.Combat))
        {
            return root;
        }

        return new FoundationSession.RunPublication(snapshot: root.Snapshot, world: bundle.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions,
                population: bundle.Population, inventory: bundle.Inventory, combat: bundle.Combat, loot: root.Loot,
                succession: root.Succession, camp: bundle.Camp);
    }

    /// <summary>
    /// Gets the nearest living hostile to the survivor by squared contact distance, ties by ordinal ID: the one
    /// defend-target rule of the policy and the guard role (07-29 1B-IN-03).
    /// </summary>
    internal static RunPopulation.Survivor? NearestHostile(RunCamp.Bundle bundle, RunPopulation.Survivor survivor)
    {
        (decimal x, decimal y) origin = RunCombat.Contact(world: bundle.World, survivor: survivor);
        return bundle.Population.Survivors.Where(predicate: target => target.Hostile && target.Health > 0)
                .OrderBy(keySelector: target =>
                {
                    (decimal x, decimal y) contact = RunCombat.Contact(world: bundle.World, survivor: target);
                    decimal dx = contact.x - origin.x;
                    decimal dy = contact.y - origin.y;
                    return dx * dx + dy * dy;
                })
                .ThenBy(keySelector: target => target.Id, comparer: StringComparer.Ordinal).FirstOrDefault();
    }

    private static FoundationSession.RunPublication Strike(FoundationSession.RunPublication frame, string survivorId)
    {
        RunPopulation.Survivor? attacker = frame.Population.Survivors.FirstOrDefault(predicate: row =>
                row.Health > 0 && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        RunCamp.Bundle bundle = Of(root: frame);
        if (attacker is null || NearestHostile(bundle: bundle, survivor: attacker) is not { } target)
        {
            return frame;
        }

        (decimal x, decimal y) from = RunCombat.Contact(world: frame.World, survivor: attacker);
        (decimal x, decimal y) to = RunCombat.Contact(world: frame.World, survivor: target);
        RunPopulation.Survivor turned = attacker with
        {
            Facing = to.x > from.x ? 1 : to.x < from.x ? -1 : attacker.Facing,
        };
        frame = Frame(root: frame, bundle: new RunCamp.Bundle(camp: frame.Camp,
                population: frame.Population.Replace(previous: attacker, current: turned), inventory: frame.Inventory,
                world: frame.World, combat: frame.Combat));
        (RunCombat.Status status, RunCombat.Candidate? candidate) = RunCombat.Prepare(current: frame, attacker: turned,
                aim: new RunCombat.Aim(x: (double)to.x, y: (double)to.y));
        return status != RunCombat.Status.Accepted || candidate is null ? frame : Frame(root: frame,
                bundle: new RunCamp.Bundle(camp: frame.Camp, population: candidate.Population,
                        inventory: candidate.Inventory, world: frame.World, combat: candidate.Combat));
    }

    private static RunCamp.Bundle DecideOne(CampPolicyContext context, RunPopulation.Survivor survivor)
    {
        CampActivity activity = context.Candidate.Camp.People.ActivityOf(survivorId: survivor.Id)
                ?? new CampActivity(survivorId: survivor.Id, kind: CampActivityKind.Idle,
                        targetId: null, stage: 0, reason: null, cargo: [], decidedAt: null);
        var turn = new Turn(candidate: context.Candidate, activity: activity, original: activity.Kind, done: false);
        foreach (string slot in context.Interval.Definitions.Camp.Jobs.Work.OverridePriority)
        {
            if (turn.Done)
            {
                break;
            }

            turn = Override(context: context, survivor: survivor, turn: turn, slot: slot);
        }

        return Duties(context: context, survivor: survivor, turn: turn).Candidate;
    }

    private static Turn Override(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn, string slot)
    {
        return slot switch
        {
            "safety-escape" => EscapeSlot(context: context, survivor: survivor, turn: turn),
            "immediate-self-defense" => DefendThenRetreat(context: context, survivor: survivor, turn: turn),
            "necessary-food" => Hook(context: context, survivor: survivor, turn: turn,
                    outcome: UpkeepDuty.NecessaryFood(context: At(context: context, turn: turn),
                            survivor: survivor, activity: turn.Activity)),
            "essential-restocking" => Hook(context: context, survivor: survivor, turn: turn,
                    outcome: UpkeepDuty.EssentialRestocking(context: At(context: context, turn: turn),
                            survivor: survivor, activity: turn.Activity)),
            _ => throw new InvalidDataException(message: "RUN_CAMP_OVERRIDE"),
        };
    }

    private static Turn DefendThenRetreat(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn)
    {
        Turn defended = DefenseSlot(context: context, survivor: survivor, turn: turn);
        return defended.Done ? defended : NightfallSlot(context: context, survivor: survivor, turn: defended);
    }

    private static Turn Duties(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn)
    {
        if (!turn.Done)
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: RoleDuty.Decide(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        if (!turn.Done)
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: UpkeepDuty.Equipment(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        if (!turn.Done && Works(context: context, survivor: survivor, work: "gather-food"))
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: GatherDuty.Decide(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        if (!turn.Done && Works(context: context, survivor: survivor, work: "hunt"))
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: HuntDuty.Decide(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        if (!turn.Done && Works(context: context, survivor: survivor, work: "construction"))
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: BuildDuty.Decide(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        if (!turn.Done)
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: HaulDuty.Decide(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        if (!turn.Done && Works(context: context, survivor: survivor, work: "construction"))
        {
            turn = Hook(context: context, survivor: survivor, turn: turn, outcome: BuildDuty.Fireside(
                    context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        }

        return turn;
    }

    private static CampPolicyContext At(CampPolicyContext context, Turn turn)
    {
        return ReferenceEquals(objA: context.Candidate, objB: turn.Candidate) ? context
                : context with { Candidate = turn.Candidate };
    }

    private static Turn Hook(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn,
            CampPolicyOutcome? outcome)
    {
        if (outcome is null)
        {
            return turn;
        }

        RunCamp.Bundle applied = Apply(context: At(context: context, turn: turn), survivor: survivor,
                outcome: outcome);
        return new Turn(candidate: applied, activity: applied.Camp.People.ActivityOf(survivorId: survivor.Id)
                ?? outcome.Activity, original: turn.Original, done: true);
    }

    private static Turn EscapeSlot(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn)
    {
        RunWorld world = turn.Candidate.World;
        if (!RunCampSafety.IsCivilian(definitions: context.Interval.Definitions, role: survivor.Role))
        {
            return turn;
        }

        decimal x = RunCampSafety.ContactX(world: world, survivor: survivor);
        if (RunCampSafety.Threatened(world: world, survivor: survivor))
        {
            return RunCampSafety.Escape(world: world, x: x) is not { } flight ? turn : Change(context: context,
                    survivor: survivor, turn: turn, kind: CampActivityKind.Fleeing, targetId: null,
                    reason: CampInterruption.Danger, direction: flight.Direction);
        }

        if (turn.Activity.Kind is not (CampActivityKind.Fleeing or CampActivityKind.Defending))
        {
            return turn;
        }

        RunCampSafety.Flight? home = RunCampSafety.Home(world: world, x: x);
        return RunCampSafety.Interior(world: world, x: x) || home is null
                ? Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Idle,
                        targetId: null, reason: null, direction: 0, done: false)
                : Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Fleeing,
                        targetId: null, reason: CampInterruption.Danger, direction: home.Direction);
    }

    private static Turn DefenseSlot(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn)
    {
        RunWorld world = turn.Candidate.World;
        bool civilian = RunCampSafety.IsCivilian(definitions: context.Interval.Definitions, role: survivor.Role);
        if (RunCampSafety.Threatened(world: world, survivor: survivor) && (!civilian || RunCampSafety.Escape(
                world: world, x: RunCampSafety.ContactX(world: world, survivor: survivor)) is null))
        {
            return Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Defending,
                    targetId: NearestHostile(bundle: turn.Candidate, survivor: survivor)?.Id,
                    reason: CampInterruption.Danger, direction: 0);
        }

        return !civilian && turn.Activity.Kind == CampActivityKind.Defending
                ? Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Idle,
                        targetId: null, reason: null, direction: 0, done: false)
                : turn;
    }

    private static Turn NightfallSlot(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn)
    {
        RunWorld world = turn.Candidate.World;
        decimal x = RunCampSafety.ContactX(world: world, survivor: survivor);
        bool outside = !RunCampSafety.Interior(world: world, x: x);
        if (!RunCampSafety.IsCivilian(definitions: context.Interval.Definitions, role: survivor.Role))
        {
            return context.Night && outside && turn.Activity.Kind is CampActivityKind.Gathering
                    or CampActivityKind.Hunting or CampActivityKind.Delivering
                    or CampActivityKind.Hauling or CampActivityKind.Building
                    or CampActivityKind.Repairing or CampActivityKind.Clearing
                    ? Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Idle,
                            targetId: null, reason: null, direction: 0, done: false, release: true)
                    : turn;
        }

        if (context.Night && outside)
        {
            return Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Retreating,
                    targetId: null, reason: CampInterruption.Nightfall,
                    direction: RunCampSafety.Home(world: world, x: x)?.Direction ?? 0);
        }

        return turn.Activity.Kind == CampActivityKind.Retreating
                ? Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Idle,
                        targetId: null, reason: null, direction: 0, done: false)
                : turn;
    }

    private static Turn Change(CampPolicyContext context, RunPopulation.Survivor survivor, Turn turn,
            CampActivityKind kind, string? targetId, CampInterruption? reason, int direction,
            bool done = true, bool release = false)
    {
        RunCamp camp = turn.Candidate.Camp;
        CampPeopleState people = release ? camp.People.Release(survivorId: survivor.Id) : camp.People;
        if (Safety(kind: kind) && !Safety(kind: turn.Original) && !Safety(kind: turn.Activity.Kind))
        {
            people = people.Release(survivorId: survivor.Id);
            if (RunCampSafety.IsCivilian(definitions: context.Interval.Definitions, role: survivor.Role))
            {
                camp = kind == CampActivityKind.Retreating
                        ? camp.WithEvent(kind: RunCamp.EventKind.InterruptedNightfall,
                                at: context.NightfallAt ?? context.Interval.Now, subject: survivor.Id)
                        : camp.WithEvent(kind: RunCamp.EventKind.InterruptedDanger, at: context.Interval.Now,
                                subject: survivor.Id);
            }
        }

        var activity = new CampActivity(survivorId: survivor.Id, kind: kind, targetId: targetId, stage: 0,
                reason: reason, cargo: turn.Activity.Cargo, decidedAt: turn.Activity.DecidedAt);
        CampActivity? recorded = people.ActivityOf(survivorId: survivor.Id);
        if (recorded is not null || kind != CampActivityKind.Idle || !activity.Cargo.IsEmpty)
        {
            people = people.WithActivity(activity: activity);
        }

        people = people.WithIntent(survivorId: survivor.Id, direction: direction);
        camp = camp.WithPeople(people: people);
        RunCamp.Bundle candidate = ReferenceEquals(objA: camp, objB: turn.Candidate.Camp) ? turn.Candidate
                : turn.Candidate.WithCamp(camp: camp);
        return new Turn(candidate: candidate, activity: activity, original: turn.Original, done: done);
    }

    private static bool Works(CampPolicyContext context, RunPopulation.Survivor survivor, string work)
    {
        return context.Interval.Definitions.Camp.Jobs.TryGetRole(id: survivor.Role,
                role: out JobRole? role)
                && role.Work.Contains(item: work, equalityComparer: StringComparer.Ordinal);
    }

    private static bool Safety(CampActivityKind kind)
    {
        return kind is CampActivityKind.Fleeing or CampActivityKind.Defending
                or CampActivityKind.Retreating;
    }

    private sealed record Turn
    {
        internal Turn(RunCamp.Bundle candidate, CampActivity activity, CampActivityKind original,
                bool done)
        {
            Candidate = candidate;
            Activity = activity;
            Original = original;
            Done = done;
        }

        internal RunCamp.Bundle Candidate { get; }
        internal CampActivity Activity { get; }
        internal CampActivityKind Original { get; }
        internal bool Done { get; }
    }
}
