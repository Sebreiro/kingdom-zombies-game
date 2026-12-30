using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Army;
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
/// A survivor that is down is left as it is, and so is one that sleeps inside a building, before the overrides.
/// While the alarm of the bell is active, the bell duty decides next, in place of the overrides and the duties, for
/// every survivor it owns. At night the shelter duty decides after the overrides and before the duties of the jobs. A
/// record that the job of its survivor does not own ends before these duties (<see cref="RecordOwner"/>). A walk that
/// only makes room ends before all of them in danger, at night and during an alarm (<see cref="RoomWalk"/>). With a
/// hostile near, a guard at the stash first puts down the goods in its hand (<see cref="HandGoods.PutDown"/>).
/// </summary>
internal static class RunCampPolicy
{
    /// <summary>Bundles the root's camp, population, inventory, world and combat.</summary>
    internal static CampBundle Of(RunPublication root)
    {
        return new CampBundle(camp: root.Camp, population: root.Population, inventory: root.Inventory,
                world: root.World, combat: root.Combat);
    }

    /// <summary>
    /// Decides every living, unleased, ordinary survivor in ordinal ID order; an unauthored territory keeps
    /// stationary NPCs and returns the candidate itself.
    /// </summary>
    internal static CampBundle Decide(CampBundle candidate, CampInterval interval)
    {
        if (!RunCampTerritory.Authored(state: candidate.Camp.Territory))
        {
            return candidate;
        }

        bool night = candidate.Camp.Clock.Night;
        long? nightfall = RunCampClock.Segments(state: candidate.Camp.Clock, interval: interval)
                .FirstOrDefault(predicate: segment => segment.Night && segment.From > interval.Previous)?.From;
        CampBundle bundle = candidate;
        var board = new HaulBoard();
        foreach (RunSurvivor survivor in candidate.Population.Ordinary())
        {
            if (candidate.Population.Leased(survivorId: survivor.Id) || survivor.IsDown(now: interval.Now))
            {
                continue;
            }

            var context = new CampPolicyContext(candidate: bundle, interval: interval, night: night,
                    nightfallAt: nightfall, board: board);
            CampBundle ready = HandGoods.PutDown(context: context with
            {
                Candidate = RoomWalk.Halted(context: context, survivor: survivor),
            }, survivor: survivor);
            bundle = RoomWalk.Settled(before: ready, after: DecideOne(context: context with { Candidate = ready },
                    survivor: survivor), survivorId: survivor.Id);
        }

        return bundle;
    }

    /// <summary>
    /// Gives the walking direction toward targetX: 0 within reach or when the route is not passable, otherwise its
    /// sign. Duties pass a reach of at least one step's walk so that an NPC never oscillates around its target.
    /// </summary>
    internal static int Walk(CampPolicyContext context, RunSurvivor survivor, long targetX,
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
    /// in ascending ID order, but what lies inside another cargo item goes before it. A deposited or no-longer-carried
    /// ID leaves the cargo and an unfit item stays carried and listed. The same instances come back when nothing
    /// changes.
    /// </summary>
    internal static (CampBundle candidate, CampActivity activity) Deposit(CampBundle candidate,
            RunDefinitions definitions, CampActivity activity)
    {
        RunSurvivor? survivor = candidate.Population.Survivors.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: activity.SurvivorId));
        if (survivor is null || !RunCampSupplies.AtStash(world: candidate.World, survivor: survivor))
        {
            return (candidate, activity);
        }

        RunInventory inventory = candidate.Inventory;
        ImmutableArray<long>.Builder kept = ImmutableArray.CreateBuilder<long>();
        foreach (long id in StoreCarry.InsideFirst(inventory: inventory, items: activity.Cargo))
        {
            ItemPath? path = inventory.PathTo(itemId: id);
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
                stage: activity.Stage, reason: activity.Reason, cargo: [.. kept.Order()],
                decidedAt: activity.DecidedAt);
        return (ReferenceEquals(objA: inventory, objB: candidate.Inventory) ? candidate
                : candidate.WithInventory(inventory: inventory), next);
    }

    /// <summary>
    /// Applies a duty outcome: its bundle and activity, plus a camp intent toward its target. A target outside
    /// Guarding, Defending and a squad order is gated by <see cref="RunCampSafety.Permit"/>, unless the duty has asked
    /// it already: a refusal gives Idle with the outcome's cargo, no intent and released reservations. Duties also call
    /// Permit before committing effects at a spot.
    /// A survivor that stands in reach of its work turns toward it (<see cref="WorkFacing"/>).
    /// </summary>
    internal static CampBundle Apply(CampPolicyContext context, RunSurvivor survivor,
            CampPolicyOutcome outcome)
    {
        CampBundle bundle = outcome.Candidate;
        CampActivity activity = outcome.Activity;
        CampPeopleState people = bundle.Camp.People;
        int direction = 0;
        if (outcome.TargetX is { } target)
        {
            decimal x = RunCampSafety.ContactX(world: bundle.World, survivor: survivor);
            bool gated = !outcome.Permitted && activity.Kind is not (CampActivityKind.Guarding
                    or CampActivityKind.Defending or CampActivityKind.Assaulting or CampActivityKind.AssaultReturning);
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
                bundle = direction != 0 ? bundle : WorkFacing.Turned(bundle: bundle, survivor: survivor,
                        activity: activity, targetX: target);
            }
        }

        people = people.WithActivity(activity: activity).WithIntent(survivorId: survivor.Id, direction: direction);
        RunCamp camp = bundle.Camp.WithPeople(people: people);
        return ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp);
    }

    /// <summary>
    /// Builds a read root from the bundle plus the root's snapshot, elapsed time, definitions, loot and succession;
    /// it serves pure Prepare calls inside the step and is never published.
    /// </summary>
    internal static RunPublication Frame(RunPublication root, CampBundle bundle)
    {
        if (ReferenceEquals(objA: bundle.Camp, objB: root.Camp)
                && ReferenceEquals(objA: bundle.Population, objB: root.Population)
                && ReferenceEquals(objA: bundle.Inventory, objB: root.Inventory)
                && ReferenceEquals(objA: bundle.World, objB: root.World)
                && ReferenceEquals(objA: bundle.Combat, objB: root.Combat))
        {
            return root;
        }

        return new RunPublication(snapshot: root.Snapshot, world: bundle.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions,
                population: bundle.Population, inventory: bundle.Inventory, combat: bundle.Combat, loot: root.Loot,
                succession: root.Succession, camp: bundle.Camp, campaign: root.Campaign);
    }

    /// <summary>
    /// Gets the nearest living hostile to the survivor by squared contact distance, ties by ordinal ID: the one
    /// defend-target rule of the policy and the guard role (07-29 1B-IN-03).
    /// </summary>
    internal static RunSurvivor? NearestHostile(CampBundle bundle, RunSurvivor survivor)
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

    private static CampBundle DecideOne(CampPolicyContext context, RunSurvivor survivor)
    {
        CampActivity activity = context.Candidate.Camp.People.ActivityOf(survivorId: survivor.Id)
                ?? new CampActivity(survivorId: survivor.Id, kind: CampActivityKind.Idle,
                        targetId: null, stage: 0, reason: null, cargo: [], decidedAt: null);
        if (ShelterDuty.Early(context: context, survivor: survivor, activity: activity))
        {
            return context.Candidate;
        }

        if (AlarmDuty.Decide(context: context, survivor: survivor, activity: activity) is { } mustered)
        {
            return mustered;
        }

        var turn = new Turn(candidate: context.Candidate, activity: activity, original: activity.Kind, done: false);
        foreach (string slot in context.Interval.Definitions.Camp.Jobs.Work.OverridePriority)
        {
            if (turn.Done)
            {
                break;
            }

            turn = Override(context: context, survivor: survivor, turn: turn, slot: slot);
        }

        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: ShelterDuty.Decide(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: RecordOwner.Decide(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
        return Duties(context: context, survivor: survivor, turn: turn).Candidate;
    }

    private static Turn Override(CampPolicyContext context, RunSurvivor survivor, Turn turn, string slot)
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

    private static Turn DefendThenRetreat(CampPolicyContext context, RunSurvivor survivor, Turn turn)
    {
        Turn defended = DefenseSlot(context: context, survivor: survivor, turn: turn);
        return defended.Done ? defended : NightfallSlot(context: context, survivor: survivor, turn: defended);
    }

    private static Turn Duties(CampPolicyContext context, RunSurvivor survivor, Turn turn)
    {
        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: AssaultDuty.Decide(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: RoleDuty.Decide(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: UpkeepDuty.Equipment(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done || !Works(context: context, survivor: survivor, work: JobWork.GatherFood) ? turn
                : Hook(context: context, survivor: survivor, turn: turn, outcome: GatherDuty.Decide(context: At(
                        context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done || !Works(context: context, survivor: survivor, work: JobWork.Forage) ? turn
                : Hook(context: context, survivor: survivor, turn: turn, outcome: ForageDuty.Decide(context: At(
                        context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done || !Works(context: context, survivor: survivor, work: JobWork.Hunt) ? turn
                : Hook(context: context, survivor: survivor, turn: turn, outcome: HuntDuty.Decide(context: At(
                        context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done || !Works(context: context, survivor: survivor, work: JobWork.Construction) ? turn
                : Hook(context: context, survivor: survivor, turn: turn, outcome: BuildDuty.Decide(context: At(
                        context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: SawDuty.Decide(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done || !Works(context: context, survivor: survivor, work: JobWork.Craft) ? turn
                : Hook(context: context, survivor: survivor, turn: turn, outcome: CraftDuty.Decide(context: At(
                        context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done ? turn : Hook(context: context, survivor: survivor, turn: turn, outcome: HaulDuty.Decide(
                context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        turn = turn.Done || !Works(context: context, survivor: survivor, work: JobWork.IdleHauling) ? turn
                : Hook(context: context, survivor: survivor, turn: turn, outcome: BuildDuty.Fireside(context: At(
                        context: context, turn: turn), survivor: survivor, activity: turn.Activity));

        return turn;
    }

    private static CampPolicyContext At(CampPolicyContext context, Turn turn)
    {
        return ReferenceEquals(objA: context.Candidate, objB: turn.Candidate) ? context
                : context with { Candidate = turn.Candidate };
    }

    private static Turn Hook(CampPolicyContext context, RunSurvivor survivor, Turn turn,
            CampPolicyOutcome? outcome)
    {
        if (outcome is null)
        {
            return turn;
        }

        CampBundle applied = Apply(context: At(context: context, turn: turn), survivor: survivor,
                outcome: outcome);
        return new Turn(candidate: applied, activity: applied.Camp.People.ActivityOf(survivorId: survivor.Id)
                ?? outcome.Activity, original: turn.Original, done: true);
    }

    private static Turn EscapeSlot(CampPolicyContext context, RunSurvivor survivor, Turn turn)
    {
        RunWorld world = turn.Candidate.World;
        if (!HandGoods.Flees(inventory: turn.Candidate.Inventory, definitions: context.Interval.Definitions,
                survivor: survivor, activity: turn.Activity))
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

        SafetyFlight? home = RunCampSafety.Home(world: world, x: x);
        return RunCampSafety.Interior(world: world, x: x) || home is null
                ? Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Idle,
                        targetId: null, reason: null, direction: 0, done: false)
                : Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Fleeing,
                        targetId: null, reason: CampInterruption.Danger, direction: home.Direction);
    }

    /// <summary>
    /// Makes a warrior defend against a hostile within its own reach (<see cref="SideAllocation.Reach"/>). A survivor
    /// that flees (<see cref="HandGoods.Flees"/>) defends only against a hostile within the danger range that it cannot
    /// escape, and only when it can fight with the goods in its hand. A warrior without a target stops, and a cornered
    /// survivor that cannot fight ends its flight.
    /// </summary>
    private static Turn DefenseSlot(CampPolicyContext context, RunSurvivor survivor, Turn turn)
    {
        RunWorld world = turn.Candidate.World;
        RunDefinitions definitions = context.Interval.Definitions;
        bool flees = HandGoods.Flees(inventory: turn.Candidate.Inventory, definitions: definitions,
                survivor: survivor, activity: turn.Activity);
        bool cornered = flees && RunCampSafety.Threatened(world: world, survivor: survivor) && RunCampSafety.Escape(
                world: world, x: RunCampSafety.ContactX(world: world, survivor: survivor)) is null;
        RunSurvivor? target = null;
        if (!flees)
        {
            target = SideAllocation.Threat(definitions: definitions, bundle: turn.Candidate, survivor: survivor);
        }
        else if (cornered && HandGoods.Fights(inventory: turn.Candidate.Inventory, definitions: definitions,
                survivorId: survivor.Id, activity: turn.Activity))
        {
            target = NearestHostile(bundle: turn.Candidate, survivor: survivor);
        }

        if (target is not null)
        {
            return Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Defending,
                    targetId: target.Id, reason: CampInterruption.Danger, direction: 0);
        }

        return (cornered || !flees) && turn.Activity.Kind == CampActivityKind.Defending
                || cornered && turn.Activity.Kind == CampActivityKind.Fleeing
                ? Change(context: context, survivor: survivor, turn: turn, kind: CampActivityKind.Idle,
                        targetId: null, reason: null, direction: 0, done: false)
                : turn;
    }

    private static Turn NightfallSlot(CampPolicyContext context, RunSurvivor survivor, Turn turn)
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

    private static Turn Change(CampPolicyContext context, RunSurvivor survivor, Turn turn,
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
                        ? camp.WithEvent(kind: CampEventKind.InterruptedNightfall,
                                at: context.NightfallAt ?? context.Interval.Now, subject: survivor.Id)
                        : camp.WithEvent(kind: CampEventKind.InterruptedDanger, at: context.Interval.Now,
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
        CampBundle candidate = ReferenceEquals(objA: camp, objB: turn.Candidate.Camp) ? turn.Candidate
                : turn.Candidate.WithCamp(camp: camp);
        return new Turn(candidate: candidate, activity: activity, original: turn.Original, done: done);
    }

    private static bool Works(CampPolicyContext context, RunSurvivor survivor, string work)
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
        internal Turn(CampBundle candidate, CampActivity activity, CampActivityKind original,
                bool done)
        {
            Candidate = candidate;
            Activity = activity;
            Original = original;
            Done = done;
        }

        internal CampBundle Candidate { get; }
        internal CampActivity Activity { get; }
        internal CampActivityKind Original { get; }
        internal bool Done { get; }
    }
}
