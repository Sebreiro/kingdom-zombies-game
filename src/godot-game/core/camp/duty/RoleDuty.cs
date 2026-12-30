using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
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
/// Role duties (owner 07-14, NPC-03): after a paid job change the survivor brings its collected cargo and its
/// obsolete role gear to the stash before any new duty (DT-07 <c>assignment.beforeDuties</c>, AC-15), while
/// personal equipment and applicable reserves stay with it (<c>assignment.preserve</c>). Decisions are made in
/// the people slot and effects run in the post-tick action phase (07-10 contract); nothing here publishes.
/// </summary>
internal static class RoleDuty
{
    /// <summary>
    /// Decides the survivor's role duty; null keeps its current activity. A pending job change that still owes
    /// the stash gives Depositing within stash reach or Returning toward the stash anchor through ordinary
    /// movement. Outside a pending change Roles claims only Idle, WaitingForEquipment and Guarding records:
    /// missing essentials the stash cannot supply give WaitingForEquipment, and when the stash can supply them
    /// Roles yields to 07-15's Equipment hook. Both read <see cref="RunCampEquipment.StashSupplies"/>, so a survivor
    /// at the stash that could take nothing there waits too. Every activity it writes carries TargetId null.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        if (RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id)
                && Owes(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                        activity: activity))
        {
            return CargoFirst(bundle: bundle, survivor: survivor, activity: activity);
        }

        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.WaitingForEquipment
                or CampActivityKind.Guarding))
        {
            return null;
        }

        ImmutableArray<ImmutableArray<string>> missing = RoleEssentials.Missing(inventory: bundle.Inventory,
                definitions: definitions, survivor: survivor);
        bool civilian = RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role);
        if (!missing.IsEmpty)
        {
            if (!RunCampEquipment.StashSupplies(bundle: bundle, definitions: definitions, survivor: survivor,
                    cargo: RunCampSupplies.Cargo(activity: activity), missing: missing))
            {
                return Waiting(bundle: bundle, survivor: survivor, activity: activity);
            }
        }
        else if (!civilian)
        {
            return Guard(context: context, survivor: survivor, activity: activity);
        }

        return activity.Kind == CampActivityKind.WaitingForEquipment
                || civilian && activity.Kind == CampActivityKind.Guarding
                ? Become(bundle: bundle, activity: activity, kind: CampActivityKind.Idle) : null;
    }

    /// <summary>
    /// Finds the guard post of a side: the completed living camp wall of this side that stands farthest out (a
    /// <see cref="WorldDefense"/> with IsWall, Completed and Living, the Borders predicate, whose ID names a
    /// <see cref="SiteKind.Wall"/> site), with its spot moved toward the main building by at most the local reach, so
    /// that the guard stands inside it. Without such a wall it is the edge of the refuge on this side, moved in by the
    /// same reach, with Id null. A tower never makes a post.
    /// </summary>
    internal static WarriorPost GuardPost(CampSitesState sites, RunWorld world, SiteSide side)
    {
        var walls = sites.Structures.Where(predicate: site => site.Kind == SiteKind.Wall && site.Side == side)
                .Select(selector: site => site.Id).ToHashSet(comparer: StringComparer.Ordinal);
        long main = world.MainBuilding.X;
        WorldDefense? wall = world.Defenses
                .Where(predicate: defense => Guardable(defense: defense, walls: walls))
                .OrderByDescending(keySelector: defense => Math.Abs(value: defense.Contact.X - main))
                .ThenBy(keySelector: defense => defense.Id, comparer: StringComparer.Ordinal)
                .Cast<WorldDefense?>().FirstOrDefault();
        int outward = side == SiteSide.Left ? -1 : 1;
        long border = wall is { } found ? Math.Abs(value: found.Contact.X - main)
                : world.Settings.RefugeUnits * RunWorld.SubunitsPerUnit;
        long inward = Math.Min(val1: world.Settings.LocalUnits * RunWorld.SubunitsPerUnit, val2: border);
        return new WarriorPost(id: wall?.Id, x: main + outward * (border - inward));
    }

    /// <summary>Is true when the survivor stands within the local reach of the guard post of a side.</summary>
    internal static bool AtPost(CampBundle bundle, RunSurvivor survivor, SiteSide side)
    {
        return Math.Abs(value: RunCampSafety.ContactX(world: bundle.World, survivor: survivor) - GuardPost(
                sites: bundle.Camp.Sites, world: bundle.World, side: side).X)
                <= bundle.World.Settings.LocalUnits * RunWorld.SubunitsPerUnit;
    }

    /// <summary>
    /// Gets the reach a warrior closes to: null when a hand holds a usable bow (a combat weapon without reach,
    /// which shoots from where it stands), otherwise the largest reach of the usable melee weapons in its hands,
    /// otherwise the fists' reach; reach values are already subunits. A held thing of <paramref name="goods"/> does
    /// not count, because nobody strikes with goods (<see cref="HandGoods"/>).
    /// </summary>
    internal static decimal? StrikeReach(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, ImmutableHashSet<long> goods)
    {
        AttackDefinition[] held = [.. _hands
                .Select(selector: slot => inventory.Equipped(survivorId: survivor.Id, slot: slot))
                .OfType<InventoryItem>().Where(predicate: item => !goods.Contains(item: item.Id)
                        && RunCombatRefill.Usable(item: item))
                .Select(selector: item => definitions.Combat.Weapons.GetValueOrDefault(key: item.DefinitionId))
                .OfType<AttackDefinition>()];
        if (held.Any(predicate: attack => attack.Reach is null))
        {
            return null;
        }

        return held.Length == 0 ? definitions.Combat.Fists.Reach : held.Max(selector: attack => attack.Reach);
    }

    /// <summary>
    /// Applies the role effects in the post-tick action phase: every unleased ordinary survivor with a pending
    /// job change that is Depositing within stash reach deposits its cargo through
    /// <see cref="RunCampPolicy.Deposit"/> and then its obsolete role gear through <see cref="RunStash.Deposit"/>,
    /// both in ascending item ID; a change that owes nothing more is cleared. Then every unleased Defending
    /// warrior gets its approach intent toward the nearest local hostile, and while the alarm of the bell is active
    /// every unleased Defending survivor does, whatever its job is. The same instances come back when nothing
    /// changes.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        CampBundle bundle = RunCampPolicy.Of(root: root);
        foreach (RunSurvivor survivor in root.Population.Ordinary())
        {
            if (!root.Population.Leased(survivorId: survivor.Id) && !survivor.IsDown(now: interval.Now)
                    && RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id))
            {
                bundle = Settle(bundle: bundle, definitions: root.Definitions, survivor: survivor);
            }
        }

        foreach (RunSurvivor survivor in bundle.Population.Ordinary())
        {
            if (!bundle.Population.Leased(survivorId: survivor.Id) && !survivor.IsDown(now: interval.Now)
                    && (bundle.Camp.Works.Alarm is not null
                            || !RunCampSafety.IsCivilian(definitions: root.Definitions, role: survivor.Role))
                    && bundle.Camp.People.ActivityOf(survivorId: survivor.Id)?.Kind
                            == CampActivityKind.Defending)
            {
                bundle = Engage(bundle: bundle, definitions: root.Definitions, survivor: survivor);
            }
        }

        return ReferenceEquals(objA: bundle.Inventory, objB: root.Inventory) ? bundle
                : bundle.WithInventory(inventory: RunQuickReferences.Invalidate(inventory: bundle.Inventory,
                        definitions: root.Definitions));
    }

    /// <summary>
    /// Lists, in ascending ID order, the items the survivor carries whose definition is some configured role's
    /// required item but not one of its current role's, excluding its listed cargo. Everything else it carries
    /// is personal equipment or an applicable reserve and never moves (DT-07 <c>assignment.preserve</c>).
    /// </summary>
    internal static ImmutableArray<long> Obsolete(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, CampActivity activity)
    {
        JobSettings jobs = definitions.Camp.Jobs;
        var gear = jobs.Roles.SelectMany(selector: role => role.RequiredItems)
                .ToHashSet(comparer: StringComparer.Ordinal);
        ImmutableArray<string> kept = jobs.TryGetRole(id: survivor.Role, role: out JobRole? own)
                ? own.RequiredItems : [];
        return [.. inventory.CarriedBy(survivorId: survivor.Id)
                .Where(predicate: item => gear.Contains(item: item.DefinitionId)
                        && !kept.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)
                        && !activity.Cargo.Contains(item: item.Id))
                .Select(selector: item => item.Id).Order()];
    }

    /// <summary>Is true when the survivor still carries a listed cargo item or any obsolete role gear.</summary>
    internal static bool Owes(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity)
    {
        return activity.Cargo.Any(predicate: id => inventory.PathTo(itemId: id)?.IsCarriedBy(
                survivorId: survivor.Id) == true) || !Obsolete(inventory: inventory, definitions: definitions,
                        survivor: survivor, activity: activity).IsEmpty;
    }

    private static readonly ImmutableArray<string> _hands = ["left-hand", "right-hand"];

    private static CampPolicyOutcome CargoFirst(CampBundle bundle, RunSurvivor survivor,
            CampActivity activity)
    {
        bool here = RunCampSupplies.AtStash(world: bundle.World, survivor: survivor);
        var next = new CampActivity(survivorId: survivor.Id,
                kind: here ? CampActivityKind.Depositing : CampActivityKind.Returning,
                targetId: null, stage: 0, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
        CampBundle candidate = Claimed(kind: activity.Kind) ? bundle
                : WithPeople(bundle: bundle, people: bundle.Camp.People.Release(survivorId: survivor.Id));
        return new CampPolicyOutcome(candidate: candidate, activity: next,
                targetX: here ? null : RunCampSupplies.StashX(world: bundle.World), reachSubunits: 0);
    }

    /// <summary>
    /// Keeps the assigned role (DT-07 <c>retainAssignedRole</c>) and waits at the main building with TargetId null
    /// while essentials are missing and the stash cannot supply them; no substitute is created
    /// (<c>createMissingGear</c> false, <c>missingEquipment</c>, AC-15).
    /// </summary>
    private static CampPolicyOutcome Waiting(CampBundle bundle, RunSurvivor survivor,
            CampActivity activity)
    {
        bool here = RunCampSupplies.AtStash(world: bundle.World, survivor: survivor);
        var next = new CampActivity(survivorId: survivor.Id,
                kind: CampActivityKind.WaitingForEquipment, targetId: null, stage: 0, reason: null,
                cargo: activity.Cargo, decidedAt: activity.DecidedAt);
        return new CampPolicyOutcome(candidate: bundle, activity: next,
                targetX: here ? null : RunCampSupplies.StashX(world: bundle.World), reachSubunits: 0);
    }

    /// <summary>
    /// Sends a warrior with its essentials to the post of its side (AC-16, R14): Guarding with TargetId the wall site
    /// ID or null for the refuge, walking there through ordinary movement within the local reach. Apply never
    /// Permit-gates Guarding, so walls are followed day and night; at its post with no intent the warrior is left free
    /// for later hooks (DT-07 <c>warriorPriority</c>).
    /// </summary>
    private static CampPolicyOutcome? Guard(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        if (SideAllocation.SideOf(definitions: context.Interval.Definitions, campaign: context.Interval.Campaign,
                candidate: bundle, survivorId: survivor.Id) is not { } side)
        {
            return null;
        }

        WarriorPost post = GuardPost(sites: bundle.Camp.Sites, world: bundle.World, side: side);
        long reach = bundle.World.Settings.LocalUnits * RunWorld.SubunitsPerUnit;
        if (activity.Kind == CampActivityKind.Guarding
                && StringComparer.Ordinal.Equals(x: activity.TargetId, y: post.Id)
                && AtPost(bundle: bundle, survivor: survivor, side: side)
                && bundle.Camp.IntentFor(survivorId: survivor.Id) is null)
        {
            return null;
        }

        var next = new CampActivity(survivorId: survivor.Id, kind: CampActivityKind.Guarding,
                targetId: post.Id, stage: 0, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
        return new CampPolicyOutcome(candidate: bundle, activity: next, targetX: post.X,
                reachSubunits: reach);
    }

    /// <summary>
    /// Writes each unleased Defending warrior's approach after 07-10's strike loop: toward the nearest living
    /// Hostile survivor (contact distance, then ordinal ID) that it answers (<see cref="SideAllocation.Threat"/>)
    /// while outside its strike reach and on a passable route; an archer (null reach) stands, and so does every
    /// civilian, unless the alarm of the bell is active: then a defending civilian closes in like a guard. A warrior
    /// that has just killed its opponent does not walk toward one out of its reach. Wildlife, portals and structures
    /// are never survivors and so never targets (Pitfall 9).
    /// </summary>
    private static CampBundle Engage(CampBundle bundle, RunDefinitions definitions,
            RunSurvivor survivor)
    {
        int direction = 0;
        if (SideAllocation.Threat(definitions: definitions, bundle: bundle, survivor: survivor) is { } target
                && StrikeReach(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                        goods: RunCampSupplies.Cargo(activity: bundle.Camp.People.ActivityOf(
                                survivorId: survivor.Id))) is { } reach)
        {
            decimal from = RunCombat.Contact(world: bundle.World, survivor: survivor).x;
            decimal to = RunCombat.Contact(world: bundle.World, survivor: target).x;
            direction = Math.Abs(value: to - from) > reach
                    && RunCampTerritory.Passable(world: bundle.World, fromX: from, toX: to)
                    ? Math.Sign(value: to - from) : 0;
        }

        return WithPeople(bundle: bundle, people: bundle.Camp.People.WithIntent(survivorId: survivor.Id,
                direction: direction));
    }

    private static CampPolicyOutcome Become(CampBundle bundle, CampActivity activity,
            CampActivityKind kind)
    {
        return new CampPolicyOutcome(candidate: bundle, activity: new CampActivity(
                survivorId: activity.SurvivorId, kind: kind, targetId: null, stage: 0, reason: null,
                cargo: activity.Cargo, decidedAt: activity.DecidedAt), targetX: null, reachSubunits: 0);
    }

    private static CampBundle Settle(CampBundle bundle, RunDefinitions definitions,
            RunSurvivor survivor)
    {
        CampActivity? recorded = bundle.Camp.People.ActivityOf(survivorId: survivor.Id);
        CampActivity activity = recorded ?? Idle(survivorId: survivor.Id);
        if (activity.Kind == CampActivityKind.Depositing
                && RunCampSupplies.AtStash(world: bundle.World, survivor: survivor))
        {
            (bundle, activity) = RunCampPolicy.Deposit(candidate: bundle, definitions: definitions,
                    activity: activity);
            bundle = DepositGear(bundle: bundle, definitions: definitions, survivor: survivor,
                    activity: activity);
        }

        CampPeopleState people = bundle.Camp.People;
        if (!Owes(inventory: bundle.Inventory, definitions: definitions, survivor: survivor, activity: activity))
        {
            people = RunCampPeople.WithoutJobChange(state: people, survivorId: survivor.Id);
            if (activity.Kind is CampActivityKind.Returning or CampActivityKind.Depositing)
            {
                activity = Idle(survivorId: survivor.Id);
                people = people.WithIntent(survivorId: survivor.Id, direction: 0);
            }
        }

        if (recorded is not null)
        {
            people = people.WithActivity(activity: activity);
        }

        return WithPeople(bundle: bundle, people: people);
    }

    private static CampBundle DepositGear(CampBundle bundle, RunDefinitions definitions,
            RunSurvivor survivor, CampActivity activity)
    {
        RunInventory inventory = bundle.Inventory;
        foreach (long id in Obsolete(inventory: inventory, definitions: definitions, survivor: survivor,
                activity: activity))
        {
            if (inventory.PathTo(itemId: id) is { } path
                    && RunStash.Deposit(inventory: inventory, definitions: definitions, expected: path)
                            is { } deposited)
            {
                inventory = deposited;
            }
        }

        return ReferenceEquals(objA: inventory, objB: bundle.Inventory) ? bundle
                : bundle.WithInventory(inventory: inventory);
    }

    private static bool Claimed(CampActivityKind kind)
    {
        return kind is CampActivityKind.Idle or CampActivityKind.Returning
                or CampActivityKind.Depositing or CampActivityKind.WaitingForEquipment
                or CampActivityKind.Guarding;
    }

    private static CampActivity Idle(string survivorId)
    {
        return new CampActivity(survivorId: survivorId, kind: CampActivityKind.Idle,
                targetId: null, stage: 0, reason: null, cargo: [], decidedAt: null);
    }

    private static CampBundle WithPeople(CampBundle bundle, CampPeopleState people)
    {
        RunCamp camp = bundle.Camp.WithPeople(people: people);
        return ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp);
    }

    /// <summary>Is true for a completed living camp wall: the Borders predicate on a camp wall site row.</summary>
    private static bool Guardable(WorldDefense defense, HashSet<string> walls)
    {
        return defense.IsWall && defense.Completed && defense.Living && walls.Contains(item: defense.Id);
    }
}
