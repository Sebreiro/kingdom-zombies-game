using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The duty of the lumberjack (specification 17.9, Sawmill). By day, before the evening, an idle lumberjack that
/// carries a usable axe and no goods walks into the nearest standing sawmill with a free place and a store that is
/// not full. Its Sawing record names the sawmill: stage 0 is the walk, stage 1 is inside. Inside it is like a
/// sleeper, and it stays there until the evening, and longer while a hostile is near the door. The bell, a new job
/// and the fall of the sawmill end the stay too. A lumberjack without a place keeps its job and hauls.
/// <para>
/// In the evening, and at no other time, the lumberjacks bring the wood of the store to the stash. Each trip takes
/// what fits into the pockets, at most the amount of one trip. The wood leaves the store in the same bundle that
/// puts it as real items into the pockets. The way to the stash is a Delivering record. For a job that saws only
/// this duty writes one, and only for wood of the store, so a player can tell it from a loot haul. A lumberjack that
/// cannot take the wood makes room first (<see cref="PackRoom"/>). Only when nothing helps, it waits at the sawmill at
/// stage 2, and <see cref="WorksWait"/> tells the player.
/// </para>
/// <para>
/// It decides the Idle, Sawing and Delivering records of a job that saws. A lumberjack whose axe is gone, because a
/// player took it, leaves the sawmill and gets another one by the tool rule of every job
/// (<see cref="RoleDuty"/>). It never writes <see cref="RunSurvivor.InsideId"/>:
/// <see cref="CampShelter.Settle"/> follows the record at the publication. It never edits the record of another
/// survivor.
/// </para>
/// </summary>
internal static class SawDuty
{
    /// <summary>
    /// The stage of a lumberjack that has no room for the wood and cannot make any. It stands at the sawmill and is
    /// not inside: only stage 1 goes in.
    /// </summary>
    internal const int NoRoomStage = 2;

    /// <summary>
    /// Decides the lumberjack; null keeps the record for the hooks after it, so a lumberjack that has nothing to saw
    /// hauls. A step of no length decides nothing.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.Sawing or CampActivityKind.Delivering)
                || context.Interval.Now <= context.Interval.Previous
                || !Saws(definitions: context.Interval.Definitions, survivor: survivor))
        {
            return null;
        }

        if (activity.Kind == CampActivityKind.Delivering)
        {
            return StoreCarry.Carry(context: context, survivor: survivor, activity: activity);
        }

        var shift = new Shift(context: context, survivor: survivor);
        return activity.Kind == CampActivityKind.Sawing ? shift.Continue(activity: activity)
                : shift.Start(activity: activity);
    }

    /// <summary>
    /// Is true when a lumberjack inside its sawmill stays inside for this step: it is day and not evening, or a hostile
    /// threatens the place where it would come out (<see cref="RunCampSafety.Threatened"/>), no alarm is active, its
    /// job saws, its record is a Sawing record at stage 1 without goods, and it is inside the sawmill that the record
    /// names. <see cref="ShelterDuty.Early"/> asks it, and this is the one place that decides it. It
    /// asks for no place, for no standing sawmill and for no axe: the inside rule asked for them at the last
    /// publication, and only a survivor that has them is inside. It does not ask the store: a full store stops the saw,
    /// and the lumberjacks wait inside for the evening.
    /// </summary>
    internal static bool Holds(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        return activity.Kind == CampActivityKind.Sawing && activity.Stage == 1
                && activity.Cargo.IsEmpty && survivor.InsideId is not null
                && StringComparer.Ordinal.Equals(x: survivor.InsideId, y: activity.TargetId)
                && context.Candidate.Camp.Works.Alarm is null
                && Saws(definitions: context.Interval.Definitions, survivor: survivor)
                && (!context.Night && !RunCampClock.Evening(state: context.Candidate.Camp.Clock,
                        definitions: context.Interval.Definitions, now: context.Interval.Now)
                        || RunCampSafety.Threatened(world: context.Candidate.World, survivor: survivor));
    }

    /// <summary>Is true when the work list of the survivor's job has the work of the sawmill.</summary>
    internal static bool Saws(RunDefinitions definitions, RunSurvivor survivor)
    {
        return definitions.Camp.Jobs.TryGetRole(id: survivor.Role, role: out JobRole? role)
                && role.Work.Contains(item: JobWork.SawWood, equalityComparer: StringComparer.Ordinal);
    }

    /// <summary>The decision of one lumberjack over the step candidate.</summary>
    private sealed class Shift
    {
        internal Shift(CampPolicyContext context, RunSurvivor survivor)
        {
            _context = context;
            _survivor = survivor;
            _definitions = context.Interval.Definitions;
            _bundle = context.Candidate;
            _x = RunCampSafety.ContactX(world: _bundle.World, survivor: survivor);
        }

        /// <summary>
        /// Continues a Sawing record. It ends at night, without a usable axe and when the sawmill does not stand. In
        /// the evening the lumberjack loads wood or walks to the sawmill for it, and ends when there is none to
        /// fetch. By day it goes in or stays, and ends with goods on it or without a free place.
        /// </summary>
        internal CampPolicyOutcome Continue(CampActivity activity)
        {
            if (_context.Night || !Equipped() || Standing(id: activity.TargetId) is not { } sawmill)
            {
                return Idle(activity: activity);
            }

            if (Evening())
            {
                return Load(activity: activity, sawmill: sawmill) ?? Idle(activity: activity);
            }

            return activity.Cargo.IsEmpty && Free(sawmill: sawmill) ? Entry(activity: activity, sawmill: sawmill)
                    : Idle(activity: activity);
        }

        /// <summary>
        /// Starts from an Idle record: by day the way into the first sawmill that has a free place and a store that
        /// is not full, in the evening the first load of wood, for which no place is needed. Null when it is night,
        /// when the lumberjack carries goods or no usable axe, and when no sawmill has work for it.
        /// </summary>
        internal CampPolicyOutcome? Start(CampActivity activity)
        {
            if (_context.Night || !activity.Cargo.IsEmpty || !Equipped())
            {
                return null;
            }

            return Open().Select(selector: sawmill => Begin(activity: activity, sawmill: sawmill))
                    .FirstOrDefault(predicate: outcome => outcome is not null);
        }

        private readonly CampPolicyContext _context;
        private readonly RunSurvivor _survivor;
        private readonly RunDefinitions _definitions;
        private readonly CampBundle _bundle;
        private readonly decimal _x;

        /// <summary>Gives the Idle record with the goods of the old one, no walk and no reservation.</summary>
        private CampPolicyOutcome Idle(CampActivity activity)
        {
            CampPeopleState people = _bundle.Camp.People.Release(survivorId: _survivor.Id);
            RunCamp camp = _bundle.Camp.WithPeople(people: people);
            return new CampPolicyOutcome(candidate: ReferenceEquals(objA: camp, objB: _bundle.Camp) ? _bundle
                    : _bundle.WithCamp(camp: camp), activity: Record(activity: activity, kind: CampActivityKind.Idle,
                            targetId: null, stage: 0, cargo: activity.Cargo), targetX: null, reachSubunits: 0);
        }

        /// <summary>Is true when the lumberjack carries a usable axe.</summary>
        private bool Equipped()
        {
            return RoleEssentials.Equipped(inventory: _bundle.Inventory, definitions: _definitions,
                    survivor: _survivor);
        }

        private bool Evening()
        {
            return RunCampClock.Evening(state: _bundle.Camp.Clock, definitions: _definitions,
                    now: _context.Interval.Now);
        }

        /// <summary>Gives the first step toward one sawmill; null when it has no work for the lumberjack now.</summary>
        private CampPolicyOutcome? Begin(CampActivity activity, CampStructure sawmill)
        {
            if (Evening())
            {
                return Load(activity: activity, sawmill: sawmill);
            }

            return Free(sawmill: sawmill) && !Full(sawmill: sawmill) ? Entry(activity: activity, sawmill: sawmill)
                    : null;
        }

        /// <summary>Finds the sawmill of a record when it stands: a completed, living level. Else null.</summary>
        private CampStructure? Standing(string? id)
        {
            return id is not null && RunCampSites.Find(state: _bundle.Camp.Sites, id: id) is { } structure
                    && Stands(structure: structure) ? structure : null;
        }

        private bool Stands(CampStructure structure)
        {
            return structure.Kind == SiteKind.Sawmill && CampBuildingSites.Capacity(world: _bundle.World,
                    definitions: _definitions, structure: structure) is not null;
        }

        /// <summary>
        /// Lists the standing sawmills that the lumberjack may walk to, the nearest first, ties by ordinal id.
        /// </summary>
        private IEnumerable<CampStructure> Open()
        {
            return _bundle.Camp.Sites.Structures.Where(predicate: Stands)
                    .Where(predicate: sawmill => RunCampSafety.Permit(camp: _bundle.Camp, world: _bundle.World,
                            fromX: _x, toX: sawmill.X) is null)
                    .OrderBy(keySelector: sawmill => Math.Abs(value: sawmill.X - _x))
                    .ThenBy(keySelector: sawmill => sawmill.Id, comparer: StringComparer.Ordinal);
        }

        private bool Free(CampStructure sawmill)
        {
            return CampShelter.Free(population: _bundle.Population, camp: _bundle.Camp, world: _bundle.World,
                    definitions: _definitions, structure: sawmill, survivorId: _survivor.Id);
        }

        /// <summary>
        /// Is true when the store has no room. Only a lumberjack that is about to go to work asks it: one that is
        /// inside a full sawmill, or on its way to it, waits there for the evening.
        /// </summary>
        private bool Full(CampStructure sawmill)
        {
            return CampBuildingSites.Capacity(world: _bundle.World, definitions: _definitions, structure: sawmill)
                    is not { } level || CampSawmill.Wood(state: _bundle.Camp.Works, id: sawmill.Id) >= level.WoodStore;
        }

        /// <summary>
        /// Gives the Sawing record: stage 1 and no walk when the lumberjack stands in reach of the sawmill, else
        /// stage 0 and the walk to it, one unit inside its reach. A given stage takes the place of both. In reach the
        /// lumberjack turns toward the sawmill here and gets no target: a target asks whether the way is safe, and
        /// a hostile behind the sawmill would send one away that only waits.
        /// </summary>
        private CampPolicyOutcome Entry(CampActivity activity, CampStructure sawmill, int? stage = null)
        {
            bool arrived = InReach(sawmill: sawmill);
            CampActivity record = Record(activity: activity, kind: CampActivityKind.Sawing, targetId: sawmill.Id,
                    stage: stage ?? (arrived ? 1 : 0), cargo: activity.Cargo);
            return arrived ? new CampPolicyOutcome(candidate: WorkFacing.Turned(bundle: _bundle, survivor: _survivor,
                    activity: record, targetX: sawmill.X), activity: record, targetX: null, reachSubunits: 0)
                    : new CampPolicyOutcome(candidate: _bundle, activity: record, targetX: sawmill.X,
                            reachSubunits: RunCampSites.ReachSubunits(definitions: _definitions,
                                    world: _bundle.World, structure: sawmill) - RunWorld.SubunitsPerUnit);
        }

        private bool InReach(CampStructure sawmill)
        {
            return RunCampSites.InReach(world: _bundle.World, definitions: _definitions, survivor: _survivor,
                    structure: sawmill);
        }

        /// <summary>
        /// Gives the next part of a trip for wood: in reach of the sawmill the load, else the walk to it. The load
        /// puts the wood into the pockets and bags, takes the same amount out of the store and sends the lumberjack to
        /// the stash. Wood never goes into a hand, so the axe stays there. The load is tried before the walk: when no
        /// wood fits, the lumberjack makes room (<see cref="PackRoom"/>), and without room to make it waits at the
        /// sawmill. While the way to the stash is closed, the wood stays in the store, and the lumberjack stands Idle
        /// at the sawmill. Null when it carries goods and when the store has no wood.
        /// </summary>
        private CampPolicyOutcome? Load(CampActivity activity, CampStructure sawmill)
        {
            CampWorksState works = _bundle.Camp.Works;
            int wood = CampSawmill.Wood(state: works, id: sawmill.Id);
            if (!activity.Cargo.IsEmpty || wood == 0)
            {
                return null;
            }

            (RunInventory inventory, ImmutableArray<long> cargo, int placed) Loaded(CampBundle bundle)
            {
                return StoreCarry.Place(bundle: bundle, definitions: _definitions, survivorId: _survivor.Id,
                        definitionId: ItemDefinition.WoodId, quantity: Math.Min(
                                val1: _definitions.Camp.Buildings.SawCarryPerTrip, val2: wood), cargo: []);
            }

            RoomPlan plan = PackRoom.Plan(context: _context, survivor: _survivor, activity: activity,
                    goods: "wood of a sawmill", fits: freed => Loaded(bundle: _bundle.WithInventory(
                            inventory: freed)).placed > 0);
            if (!plan.Fits)
            {
                return plan.Walk ?? (plan.Closed ? Idle(activity: activity)
                        : Entry(activity: activity, sawmill: sawmill, stage: NoRoomStage));
            }

            if (!InReach(sawmill: sawmill))
            {
                return Entry(activity: activity, sawmill: sawmill);
            }

            if (RunCampSafety.Permit(camp: _bundle.Camp, world: _bundle.World, fromX: _x,
                    toX: RunCampSupplies.StashX(world: _bundle.World)) is not null)
            {
                return Idle(activity: activity);
            }

            (RunInventory inventory, ImmutableArray<long> cargo, int placed) = Loaded(bundle: _bundle);
            RunCamp camp = _bundle.Camp.WithWorks(works: CampSawmill.Take(state: works, id: sawmill.Id,
                    quantity: placed));
            return new CampPolicyOutcome(candidate: _bundle.WithInventory(inventory: inventory).WithCamp(camp: camp),
                    activity: Record(activity: activity, kind: CampActivityKind.Delivering,
                            targetId: RunWorld.StashId, stage: 0, cargo: cargo),
                    targetX: RunCampSupplies.StashX(world: _bundle.World),
                    reachSubunits: RunCampSupplies.TripReach(world: _bundle.World));
        }

        private static CampActivity Record(CampActivity activity, CampActivityKind kind, string? targetId, int stage,
                ImmutableArray<long> cargo)
        {
            return new CampActivity(survivorId: activity.SurvivorId, kind: kind, targetId: targetId, stage: stage,
                    reason: null, cargo: cargo, decidedAt: activity.DecidedAt);
        }
    }
}
