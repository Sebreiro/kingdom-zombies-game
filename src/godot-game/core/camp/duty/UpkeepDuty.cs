using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Survivor upkeep (owner 07-15, NPC-04, NPC-05): necessary food, eaten through RunFood.Prepare on the frame root
/// in the action phase with the DT-08 NPC cooldown; essential food and arrow restocking; and stash equipment
/// visits. Decisions are made in the people slot and every effect runs in the post-tick action phase on the
/// candidate root (C-03); nothing here publishes, and every exterior target goes through Apply and Permit.
/// </summary>
internal static class UpkeepDuty
{
    /// <summary>
    /// Decides the necessary-food override (DT-07): a hungry survivor carrying food eats where it stands (Eating,
    /// TargetId the meal item ID, no target x), also while it waits for the cooldown between bites; a hungry
    /// survivor without carried food outside danger walks to stash food (RestockingFood), a meal trip (Stage 1)
    /// when it waits at the fire (<see cref="Waits"/>, D-26) and a reserve trip (Stage 0) otherwise, but no trip
    /// when the night shelter goes first (<see cref="ShelterDuty.StashClosed"/>). For food that its full pack cannot
    /// take it makes room first (<see cref="StashMeal.Room"/>), and when nothing helps it goes on with its work; an
    /// Eating survivor that is fed or out of food becomes Idle; otherwise null keeps the current activity. A member of
    /// a squad order only eats what it carries; without a meal it gets null, so its order goes on at once.
    /// </summary>
    internal static CampPolicyOutcome? NecessaryFood(CampPolicyContext context,
            RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        bool hungry = RunCampSupplies.Hungry(survivor: survivor, definitions: definitions);
        InventoryItem? meal = hungry ? RunCampSupplies.MealItem(inventory: bundle.Inventory,
                definitions: definitions, survivorId: survivor.Id, cargo: RunCampSupplies.Cargo(activity: activity))
                : null;
        if (meal is not null)
        {
            return Become(bundle: bundle, activity: activity, kind: CampActivityKind.Eating,
                    targetId: meal.Id.ToString(provider: CultureInfo.InvariantCulture));
        }

        if (AssaultProgress.OrderOf(campaign: context.Interval.Campaign, survivorId: survivor.Id) is not null)
        {
            return null;
        }

        if (hungry && !RunCampSafety.Threatened(world: bundle.World, survivor: survivor)
                && !ShelterDuty.StashClosed(context: context, survivor: survivor))
        {
            if (!StashMeal.Fits(context: context, survivor: survivor, activity: activity))
            {
                return StashMeal.Room(context: context, survivor: survivor, activity: activity)
                        ?? Fed(bundle: bundle, activity: activity);
            }

            return Trip(bundle: bundle, activity: activity, kind: CampActivityKind.RestockingFood,
                    stage: activity.Kind == CampActivityKind.RestockingFood ? activity.Stage
                            : Waits(definitions: definitions, survivor: survivor, activity: activity) ? 1 : 0);
        }

        return Fed(bundle: bundle, activity: activity);
    }

    /// <summary>
    /// Decides the essential-restocking override (DT-07): a RestockingFood or RestockingArrows trip continues
    /// toward the stash, keeping its Stage, while its purpose remains (reserve food below the NPC reserve or
    /// hunger, with stash food, where a D-26 meal trip counts hunger only; arrows below the role's target, with
    /// stash arrows) and otherwise becomes Idle; a bow-role survivor outside
    /// danger that carries a usable bow but no arrows starts a RestockingArrows trip when the stash has arrows (a
    /// missing bow stays with the duty of the role and the Equipment hook); otherwise null, always for a member of a
    /// squad. When the night shelter goes first (<see cref="ShelterDuty.StashClosed"/>), no trip starts or goes on:
    /// null, and the shelter duty decides. A warrior whose side is attacked ends a trip that is not urgent: it still
    /// has an arrow, or it is not hungry.
    /// </summary>
    internal static CampPolicyOutcome? EssentialRestocking(CampPolicyContext context,
            RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        if (AssaultProgress.OrderOf(campaign: context.Interval.Campaign, survivorId: survivor.Id) is not null
                || ShelterDuty.StashClosed(context: context, survivor: survivor))
        {
            return null;
        }

        if (activity.Kind is CampActivityKind.RestockingFood
                or CampActivityKind.RestockingArrows)
        {
            return SupplyTrip.Helps(bundle: bundle, definitions: definitions, survivor: survivor,
                    activity: activity) && GuardErrand.GoesOn(context: context, survivor: survivor, activity: activity)
                    ? Trip(bundle: bundle, activity: activity, kind: activity.Kind, stage: activity.Stage)
                    : Become(bundle: bundle, activity: activity, kind: CampActivityKind.Idle,
                            targetId: null);
        }

        return !RunCampSafety.Threatened(world: bundle.World, survivor: survivor)
                && RunCampSupplies.BowRole(definitions: definitions, role: survivor.Role)
                && bundle.Inventory.CarriedBy(survivorId: survivor.Id).Any(predicate: item =>
                        RunCombatRefill.IsBow(item: item) && RunCombatRefill.Usable(item: item))
                && RunCampSupplies.CarriedArrows(inventory: bundle.Inventory, survivorId: survivor.Id,
                        cargo: RunCampSupplies.Cargo(activity: activity)) == 0
                && RunStash.StashQuantity(inventory: bundle.Inventory, definitionId: RunCombatRefill.ArrowItem) > 0
                ? Trip(bundle: bundle, activity: activity, kind: CampActivityKind.RestockingArrows)
                : null;
    }

    /// <summary>
    /// Decides equipment (AC-17) for an Idle, WaitingForEquipment, Guarding or CollectingEquipment survivor, after
    /// the duty of the role yields: a CollectingEquipment stash trip continues while the stash still supplies a missing
    /// group or a stash visit would change something, else becomes Idle; outside danger, missing essentials the
    /// stash supplies (<see cref="RunCampEquipment.StashSupplies"/>) start a trip at once (an acquisition, not
    /// delayed by the interval); with the 20 s upgrade gate open, a survivor at the stash decides there (Stage 0)
    /// when a stash visit would change something (a planned change that the transfer accepts, or broken gear to
    /// deposit), and one away from it decides in place (Stage 1) when a visit over the gear it already carries
    /// would. A guard that may leave its post decides in place only when that works, and else may start a trip
    /// (<see cref="GuardErrand"/>). A warrior whose side is attacked goes on only for missing essentials.
    /// A plan whose every change the transfer refuses starts nothing: at the stash the record stays and gets
    /// the stamp, so the costly trial runs once in an interval and not on every step; away from the stash it gets no
    /// stamp, so the next visit to the stash is not delayed. With nothing planned there is no stamp either, so a new
    /// item is taken at once. Every decision stamps DecidedAt with Now.
    /// An Idle, waiting or guarding survivor that lacks an essential which the stash does not have gets no decision
    /// here, also not over gear in its bag: the duty of its role answers first and lets it wait.
    /// A survivor that waits at the fire (<see cref="Waits"/>, D-26) gets no equipment decision.
    /// </summary>
    internal static CampPolicyOutcome? Equipment(CampPolicyContext context,
            RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.WaitingForEquipment
                or CampActivityKind.Guarding or CampActivityKind.CollectingEquipment)
                || Waits(definitions: context.Interval.Definitions, survivor: survivor, activity: activity))
        {
            return null;
        }

        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        bool here = RunCampSupplies.AtStash(world: bundle.World, survivor: survivor);
        ImmutableArray<ImmutableArray<string>> missing = RunCampEquipment.MissingEssentials(
                inventory: bundle.Inventory, definitions: definitions, survivor: survivor);
        bool supplies = !missing.IsEmpty && RunCampEquipment.StashSupplies(bundle: bundle, definitions: definitions,
                survivor: survivor, cargo: cargo, missing: missing);
        if (activity.Kind == CampActivityKind.CollectingEquipment && activity.Stage == 0)
        {
            bool goesOn = supplies || GuardErrand.GoesOn(context: context, survivor: survivor, activity: activity)
                    && CampEquipmentTransfers.Worth(bundle: bundle, definitions: definitions, survivor: survivor,
                            cargo: cargo, atStash: true);
            return goesOn ? Collect(bundle: bundle, activity: activity, here: here, decidedAt: activity.DecidedAt)
                    : Become(bundle: bundle, activity: activity, kind: CampActivityKind.Idle, targetId: null);
        }

        long now = context.Interval.Now;
        if (RunCampSafety.Threatened(world: bundle.World, survivor: survivor))
        {
            return null;
        }

        if (supplies)
        {
            return Collect(bundle: bundle, activity: activity, here: here, decidedAt: now);
        }

        if (!Open(activity: activity, definitions: definitions, now: now))
        {
            return null;
        }

        if (!here && activity.Kind == CampActivityKind.Guarding
                && GuardErrand.MayLeave(context: context, survivor: survivor))
        {
            return Errand(context: context, survivor: survivor, activity: activity);
        }

        if (!CampEquipmentTransfers.Planned(inventory: bundle.Inventory, definitions: definitions,
                survivor: survivor, cargo: cargo, atStash: here))
        {
            return null;
        }

        bool worth = CampEquipmentTransfers.Worth(bundle: bundle, definitions: definitions, survivor: survivor,
                cargo: cargo, atStash: here);
        return worth ? Collect(bundle: bundle, activity: activity, here: here, decidedAt: now, inPlace: !here)
                : here ? Become(bundle: bundle, activity: activity, kind: activity.Kind, targetId: activity.TargetId,
                        stage: activity.Stage, decidedAt: now) : null;
    }

    /// <summary>
    /// Is true when the survivor waits without paid work (creator decision D-26, bounding D-25's walk): an
    /// unemployed survivor (the initial role), whatever its record is and also without one: at the fire, hauling,
    /// in the night shelter, answering the bell, or putting down borrowed things or the gear of its last job. Only
    /// an upkeep trip (RestockingFood, RestockingArrows, CollectingEquipment) is not waiting, because the trip has
    /// its own end. So a new activity kind waits too, and no list has to name it. A survivor that waits takes no
    /// automatic stash upkeep (no equipment decision or upgrade, no food or arrow top-up); it still eats when
    /// hungry, through a meal trip that takes one food item at a time. Stash gear and food stay for the player and
    /// for survivors with a job. A worker never waits in this sense, also while it stands idle at the fire: it is
    /// equipped and fed like every other job, so it takes its hammer.
    /// </summary>
    internal static bool Waits(RunDefinitions definitions, RunSurvivor survivor,
            CampActivity? activity)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        return StringComparer.Ordinal.Equals(x: survivor.Role, y: definitions.InitialRole)
                && activity?.Kind is not (CampActivityKind.RestockingFood or CampActivityKind.RestockingArrows
                        or CampActivityKind.CollectingEquipment);
    }

    /// <summary>
    /// Applies upkeep in the post-tick action phase: every living, unleased, ordinary survivor of an authored camp
    /// is tended in ordinal ID order over one running frame root. The same instances come back when nothing
    /// changes, and an unauthored territory acts on nothing.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        if (!RunCampTerritory.Authored(state: root.Camp.Territory))
        {
            return RunCampPolicy.Of(root: root);
        }

        RunPublication frame = root;
        foreach (RunSurvivor survivor in root.Population.Ordinary())
        {
            if (!root.Population.Leased(survivorId: survivor.Id) && !survivor.IsDown(now: interval.Now))
            {
                frame = Arm(frame: frame, survivorId: survivor.Id);
                frame = Eat(frame: frame, survivorId: survivor.Id);
                frame = Equip(frame: frame, survivorId: survivor.Id);
                frame = Stock(frame: frame, survivorId: survivor.Id);
            }
        }

        return RunCampPolicy.Of(root: frame);
    }

    /// <summary>
    /// Refills an empty arrow hand beside a held bow from carried reserves every Step, and in a fight (threatened,
    /// Defending or on a squad order) falls back to a usable carried melee weapon or fists when the loadout cannot
    /// attack; cargo is never used, and cargo in a hand stays there. A survivor inside a building is out of the fight,
    /// so it changes and drops nothing. A new drop pile becomes loot through FinishStep's reconcile; Act never edits
    /// loot state.
    /// </summary>
    private static RunPublication Arm(RunPublication frame, string survivorId)
    {
        RunDefinitions definitions = frame.Definitions;
        CampActivity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        if (RunCombatRefill.Refill(inventory: frame.Inventory, definitions: definitions,
                population: frame.Population, survivorId: survivorId, excluded: cargo) is { } refilled)
        {
            frame = Update(frame: frame, inventory: refilled);
        }

        if (Find(frame: frame, survivorId: survivorId) is not { InsideId: null } survivor
                || !RunCampSafety.Threatened(world: frame.World, survivor: survivor)
                        && activity?.Kind != CampActivityKind.Defending
                        && AssaultProgress.OrderOf(campaign: frame.Campaign, survivorId: survivorId) is null)
        {
            return frame;
        }

        return RunCombatRefill.Fallback(current: frame, survivor: survivor,
                meleePreference: definitions.Camp.Jobs.Equipment.MeleePreference, excluded: cargo) is { } armed
                ? Update(frame: frame, inventory: armed.Inventory, world: armed.World) : frame;
    }

    /// <summary>
    /// Eats one meal when the survivor is Eating, hungry, off cooldown and carries food: RunFood.Prepare on the
    /// frame root with the DT-08 NPC cooldown; an eaten cargo stack leaves the cargo, and a fed or foodless
    /// survivor becomes Idle.
    /// </summary>
    private static RunPublication Eat(RunPublication frame, string survivorId)
    {
        RunDefinitions definitions = frame.Definitions;
        CampActivity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
        if (Find(frame: frame, survivorId: survivorId) is not { } survivor || activity is null
                || activity.Kind != CampActivityKind.Eating
                || !RunCampSupplies.Hungry(survivor: survivor, definitions: definitions)
                || survivor.FoodAvailableAt is { } ready && ready > frame.ElapsedMilliseconds)
        {
            return frame;
        }

        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        if (RunCampSupplies.MealItem(inventory: frame.Inventory, definitions: definitions, survivorId: survivorId,
                cargo: cargo) is not { } meal || frame.Inventory.PathTo(itemId: meal.Id) is not { } path
                || RunFood.Prepare(current: frame, survivor: survivor, request: new FoodRequest(expected: path),
                        inventory: out RunInventory? inventory, fed: out RunSurvivor? fed,
                        cooldownMilliseconds: definitions.Camp.Food.NpcCooldownMilliseconds)
                        != FoodStatus.Consumed || inventory is null || fed is null)
        {
            return frame;
        }

        ImmutableArray<long> kept = inventory.Find(itemId: meal.Id) is null && cargo.Contains(item: meal.Id)
                ? activity.Cargo.Remove(item: meal.Id) : activity.Cargo;
        bool done = !RunCampSupplies.Hungry(survivor: fed, definitions: definitions)
                || RunCampSupplies.MealItem(inventory: inventory, definitions: definitions, survivorId: survivorId,
                        cargo: [.. kept]) is null;
        CampActivity next = done ? Record(activity: activity, kind: CampActivityKind.Idle,
                targetId: null, cargo: kept) : Record(activity: activity, kind: activity.Kind,
                        targetId: activity.TargetId, cargo: kept);
        return Update(frame: frame, population: frame.Population.Replace(previous: survivor, current: fed),
                inventory: inventory, people: frame.Camp.People.WithActivity(activity: next));
    }

    /// <summary>
    /// Tops up a calm survivor at the stash outside danger (AC-19 safe/local, any reason for being there): food to
    /// the NPC reserve and its role's arrows. A restocking trip ends Idle, standing, once calm and topped up, and
    /// keeps waiting at the stash while it is not calm. A survivor waiting at the fire takes nothing (D-26), and a
    /// meal trip (RestockingFood Stage 1) takes one food item only while hungry and carrying none.
    /// </summary>
    private static RunPublication Stock(RunPublication frame,
            string survivorId)
    {
        RunDefinitions definitions = frame.Definitions;
        if (Find(frame: frame, survivorId: survivorId) is not { } survivor
                || !RunCampSupplies.AtStash(world: frame.World, survivor: survivor)
                || RunCampSafety.Threatened(world: frame.World, survivor: survivor)
                || !RunCampSupplies.Calm(survivor: survivor, definitions: definitions,
                        now: frame.ElapsedMilliseconds))
        {
            return frame;
        }

        CampActivity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
        if (Waits(definitions: definitions, survivor: survivor, activity: activity))
        {
            return frame;
        }

        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        bool one = SupplyTrip.ForMeal(definitions: definitions, survivor: survivor, activity: activity);
        RunInventory stocked = !one ? RunCampSupplies.TopUp(inventory: frame.Inventory, definitions: definitions,
                population: frame.Population, survivor: survivor, cargo: cargo)
                : RunCampSupplies.Hungry(survivor: survivor, definitions: definitions)
                        && RunCampSupplies.MealItem(inventory: frame.Inventory, definitions: definitions,
                                survivorId: survivorId, cargo: cargo) is null
                        ? RunCampSupplies.Withdraw(inventory: frame.Inventory, definitions: definitions,
                                population: frame.Population, survivorId: survivorId,
                                definitionIds: [.. definitions.Food.Keys], quantity: 1, cargo: cargo).inventory
                        : frame.Inventory;
        CampPeopleState? people = activity?.Kind is CampActivityKind.RestockingFood
                or CampActivityKind.RestockingArrows ? frame.Camp.People.WithActivity(activity: Record(
                        activity: activity, kind: CampActivityKind.Idle, targetId: null,
                        cargo: activity.Cargo)).WithIntent(survivorId: survivorId, direction: 0) : null;
        return ReferenceEquals(objA: stocked, objB: frame.Inventory) && people is null ? frame
                : Update(frame: frame, inventory: stocked, people: people);
    }

    /// <summary>
    /// Executes equipment decisions (AC-17, AC-18) through <see cref="CampEquipmentTransfers.Fetch"/>:
    /// CollectingEquipment Stage 0 at the stash outside danger runs the stash plan and deposits broken gear from the
    /// hands and the carried storage, Stage 1 runs the plan over carried gear in place, both end Idle and standing;
    /// a restock trip ending calm at the stash with the upgrade gate open also runs the stash plan and deposit,
    /// stamping DecidedAt when anything changed (07-15 interpretation).
    /// </summary>
    private static RunPublication Equip(RunPublication frame,
            string survivorId)
    {
        RunDefinitions definitions = frame.Definitions;
        CampActivity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
        if (Find(frame: frame, survivorId: survivorId) is not { } survivor || activity is null)
        {
            return frame;
        }

        bool stash = activity.Kind != CampActivityKind.CollectingEquipment || activity.Stage == 0;
        bool safe = RunCampSupplies.AtStash(world: frame.World, survivor: survivor)
                && !RunCampSafety.Threatened(world: frame.World, survivor: survivor);
        bool collect = activity.Kind == CampActivityKind.CollectingEquipment && (!stash || safe);
        bool restock = activity.Kind is CampActivityKind.RestockingFood
                or CampActivityKind.RestockingArrows && safe
                && !SupplyTrip.ForMeal(definitions: definitions, survivor: survivor, activity: activity)
                && RunCampSupplies.Calm(survivor: survivor, definitions: definitions,
                        now: frame.ElapsedMilliseconds)
                && Open(activity: activity, definitions: definitions, now: frame.ElapsedMilliseconds);
        if (!collect && !restock)
        {
            return frame;
        }

        RunInventory inventory = CampEquipmentTransfers.Fetch(inventory: frame.Inventory, definitions: definitions,
                population: frame.Population, survivor: survivor, cargo: RunCampSupplies.Cargo(activity: activity),
                atStash: stash);
        bool changed = !ReferenceEquals(objA: inventory, objB: frame.Inventory);
        CampPeopleState? people = collect ? frame.Camp.People.WithActivity(activity: Record(activity: activity,
                kind: CampActivityKind.Idle, targetId: null, cargo: activity.Cargo))
                .WithIntent(survivorId: survivorId, direction: 0) : changed ? frame.Camp.People.WithActivity(
                        activity: Record(activity: activity, kind: activity.Kind, targetId: activity.TargetId,
                                cargo: activity.Cargo, stage: activity.Stage,
                                decidedAt: frame.ElapsedMilliseconds)) : null;
        return !changed && people is null ? frame : Update(frame: frame, inventory: inventory, people: people);
    }

    /// <summary>
    /// Starts the stash trip of a guard at its post, or the change of gear that works at the post, or null. When there
    /// is something that the guard can take neither way, it stays and looks again after the interval, because each look
    /// checks the whole inventory.
    /// </summary>
    private static CampPolicyOutcome? Errand(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        long now = context.Interval.Now;
        (CampActivityKind? kind, bool inPlace, bool refused) = GuardErrand.Choose(context: context,
                survivor: survivor, cargo: RunCampSupplies.Cargo(activity: activity));
        if (inPlace)
        {
            return Collect(bundle: bundle, activity: activity, here: false, decidedAt: now, inPlace: true);
        }

        return kind is { } wanted ? Trip(bundle: bundle, activity: activity, kind: wanted, decidedAt: now)
                : refused ? Become(bundle: bundle, activity: activity, kind: activity.Kind,
                        targetId: activity.TargetId, decidedAt: now) : null;
    }

    /// <summary>Ends an Eating record that has no meal; null keeps every other record.</summary>
    private static CampPolicyOutcome? Fed(CampBundle bundle, CampActivity activity)
    {
        return activity.Kind == CampActivityKind.Eating ? Become(bundle: bundle, activity: activity,
                kind: CampActivityKind.Idle, targetId: null) : null;
    }

    /// <summary>
    /// Decides to change gear at the stash (Stage 0), or, in place, with the gear that the survivor carries (Stage 1).
    /// </summary>
    private static CampPolicyOutcome Collect(CampBundle bundle, CampActivity activity, bool here,
            decimal? decidedAt, bool inPlace = false)
    {
        return here || inPlace ? Become(bundle: bundle, activity: activity,
                kind: CampActivityKind.CollectingEquipment, targetId: inPlace ? null : RunWorld.StashId,
                stage: inPlace ? 1 : 0, decidedAt: decidedAt) : Trip(bundle: bundle, activity: activity,
                        kind: CampActivityKind.CollectingEquipment, decidedAt: decidedAt);
    }

    private static bool Open(CampActivity activity, RunDefinitions definitions, long now)
    {
        return activity.DecidedAt is not { } decided
                || now - decided >= definitions.Camp.Jobs.Equipment.DecisionIntervalMilliseconds;
    }

    private static CampPolicyOutcome Trip(CampBundle bundle, CampActivity activity,
            CampActivityKind kind, int stage = 0, decimal? decidedAt = null)
    {
        return Become(bundle: bundle, activity: activity, kind: kind, targetId: RunWorld.StashId, stage: stage,
                targetX: RunCampSupplies.StashX(world: bundle.World),
                reachSubunits: RunCampSupplies.TripReach(world: bundle.World), decidedAt: decidedAt);
    }

    private static CampPolicyOutcome Become(CampBundle bundle, CampActivity activity,
            CampActivityKind kind, string? targetId, int stage = 0, long? targetX = null,
            long reachSubunits = 0, decimal? decidedAt = null)
    {
        return new CampPolicyOutcome(candidate: bundle, activity: new CampActivity(
                survivorId: activity.SurvivorId, kind: kind, targetId: targetId, stage: stage, reason: null,
                cargo: activity.Cargo, decidedAt: decidedAt ?? activity.DecidedAt), targetX: targetX,
                reachSubunits: reachSubunits);
    }

    private static CampActivity Record(CampActivity activity, CampActivityKind kind,
            string? targetId, ImmutableArray<long> cargo, int stage = 0, decimal? decidedAt = null)
    {
        return new CampActivity(survivorId: activity.SurvivorId, kind: kind, targetId: targetId,
                stage: stage, reason: null, cargo: cargo, decidedAt: decidedAt ?? activity.DecidedAt);
    }

    private static RunPublication Update(RunPublication frame,
            RunPopulation? population = null, RunInventory? inventory = null, RunWorld? world = null,
            CampPeopleState? people = null)
    {
        RunCamp camp = people is null ? frame.Camp : frame.Camp.WithPeople(people: people);
        return RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: camp,
                population: population ?? frame.Population, inventory: inventory ?? frame.Inventory,
                world: world ?? frame.World, combat: frame.Combat));
    }

    private static RunSurvivor? Find(RunPublication frame, string survivorId)
    {
        return frame.Population.Survivors.FirstOrDefault(predicate: row => row.EligibleForControl
                && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
    }
}
