using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Leads the members of a squad to their portal, lets them fight there and leads them home.</summary>
internal static class AssaultDuty
{
    /// <summary>
    /// Decides the walk of a squad member, by day and by night. Null means that the survivor is on no order. For a
    /// member there is always an outcome, so no other duty of the camp follows. A member with a usable bow stops at the
    /// firing range from the near face of the portal, everybody else goes to the face. A returning member walks to the
    /// guard post of its side, within the reach of the guard duty, so its walk ends inside the border.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        if (AssaultProgress.OrderOf(campaign: context.Interval.Campaign, survivorId: survivor.Id) is not { } order)
        {
            return null;
        }

        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        if (order.Phase == AssaultPhase.Returning)
        {
            return new CampPolicyOutcome(candidate: bundle, activity: AssaultProgress.Record(survivorId: survivor.Id,
                    activity: activity, kind: CampActivityKind.AssaultReturning, targetId: RoleDuty.GuardPost(
                            sites: bundle.Camp.Sites, world: bundle.World, side: order.Side).Id),
                    targetX: SideAllocation.Post(candidate: bundle, side: order.Side),
                    reachSubunits: bundle.World.Settings.LocalUnits * RunWorld.SubunitsPerUnit);
        }

        return new CampPolicyOutcome(candidate: bundle, activity: AssaultProgress.Record(survivorId: survivor.Id,
                activity: activity, kind: CampActivityKind.Assaulting, targetId: order.PortalId),
                targetX: Face(territory: bundle.Camp.Territory, definitions: definitions, order: order),
                reachSubunits: RoleDuty.StrikeReach(inventory: bundle.Inventory, definitions: definitions,
                        survivor: survivor, goods: RunCampSupplies.Cargo(activity: activity)) is null
                        ? definitions.Campaign.Assault.ArcherFiring : 0);
    }

    /// <summary>
    /// Lets each member of an outbound squad attack its portal when it is near enough: with its real weapon, its fists
    /// or an arrow at the middle of the hit box. A member in a fight or at a meal does not. Nobody strikes with goods
    /// that it still carries (<see cref="HandGoods"/>). An attack only leaves a hit for the campaign rules; no health
    /// changes here. An empty interval attacks nothing.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        RunPublication frame = root;
        if (interval.Now <= interval.Previous || interval.Campaign is not { } campaign)
        {
            return RunCampPolicy.Of(root: frame);
        }

        foreach (AssaultOrder order in campaign.Orders.Where(predicate: row => row.Phase == AssaultPhase.Outbound))
        {
            foreach (string member in order.Members)
            {
                frame = Attack(frame: frame, survivorId: member, portalId: order.PortalId);
            }
        }

        return RunCampPolicy.Of(root: frame);
    }

    private static RunPublication Attack(RunPublication frame, string survivorId, string portalId)
    {
        RunSurvivor? attacker = frame.Population.Candidates().FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        CampActivity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
        if (attacker is null || activity?.Kind != CampActivityKind.Assaulting)
        {
            return frame;
        }

        ImmutableHashSet<long> goods = RunCampSupplies.Cargo(activity: activity);
        decimal reach = RoleDuty.StrikeReach(inventory: frame.Inventory, definitions: frame.Definitions,
                survivor: attacker, goods: goods) ?? frame.Definitions.Campaign.Assault.ArcherFiring;
        decimal x = RunCampSafety.ContactX(world: frame.World, survivor: attacker);
        (string? id, (decimal left, decimal bottom, decimal right, decimal top) box) = PortalDamage.Boxes(
                current: frame).FirstOrDefault(predicate: portal => StringComparer.Ordinal.Equals(x: portal.id,
                        y: portalId));
        if (id is null || x < box.left - reach || x > box.right + reach)
        {
            return frame;
        }

        (CombatStatus status, CombatCandidate? candidate) = RunCombat.Prepare(current: frame, attacker: attacker,
                aim: new CombatAim(x: (double)((box.left + box.right) / 2), y: (double)((box.bottom + box.top) / 2)),
                goods: goods);
        return status != CombatStatus.Accepted || candidate is null ? frame : RunCampPolicy.Frame(root: frame,
                bundle: new CampBundle(camp: frame.Camp, population: candidate.Population,
                        inventory: candidate.Inventory, world: candidate.World, combat: candidate.Combat));
    }

    /// <summary>Gets the world x of the side of the portal that looks to the camp.</summary>
    private static long? Face(CampTerritoryState territory, RunDefinitions definitions, AssaultOrder order)
    {
        TerritoryPortal? portal = territory.Portals.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: order.PortalId));
        if (portal is null || !definitions.Campaign.Portals.Profiles.TryGetValue(key: portal.Id,
                value: out PortalProfile? profile))
        {
            return null;
        }

        SubunitRect box = profile.HitBox;
        return portal.X + box.X + (order.Side == SiteSide.Left ? box.Width : 0);
    }
}
