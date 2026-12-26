using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>
/// Follows the squads that are out: who is still a member, when a squad turns back and when an order ends.
/// </summary>
internal static class AssaultProgress
{
    /// <summary>
    /// Runs after the warrior sides and only while the run is not lost. It removes members that are lost, under player
    /// control or no warrior any more, and ends an order without members. Then a squad whose portal is destroyed turns
    /// back, whoever destroyed it, and a returning order ends when all its members are back. A survivor without an
    /// order becomes idle, because no camp duty would take it out of an assault.
    /// </summary>
    internal static CampaignFrame Settle(CampaignFrame frame)
    {
        RunDefinitions definitions = frame.Moment.Interval.Definitions;
        RunCampaign campaign = Leave(campaign: frame.Campaign, population: frame.Candidate.Population,
                serves: survivor => !RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role));
        foreach (AssaultOrder order in campaign.Orders.Where(predicate: order => campaign.Portals.Any(
                predicate: portal => portal.DestroyedAt is not null
                        && StringComparer.Ordinal.Equals(x: portal.Id, y: order.PortalId))))
        {
            campaign = Return(campaign: campaign, orderId: order.Id);
        }

        campaign = Close(campaign: campaign, candidate: frame.Candidate);
        frame = frame.WithCampaign(campaign: campaign);
        CampPeopleState people = frame.Candidate.Camp.People;
        foreach (CampActivity activity in people.Activities.Where(predicate: row =>
                row.Kind is CampActivityKind.Assaulting or CampActivityKind.AssaultReturning
                        && OrderOf(campaign: campaign, survivorId: row.SurvivorId) is null))
        {
            people = people.WithActivity(activity: Record(survivorId: activity.SurvivorId, activity: activity,
                    kind: CampActivityKind.Idle, targetId: null))
                    .WithIntent(survivorId: activity.SurvivorId, direction: 0);
        }

        return ReferenceEquals(objA: people, objB: frame.Candidate.Camp.People) ? frame
                : frame.WithCandidate(candidate: frame.Candidate.WithCamp(camp: frame.Candidate.Camp.WithPeople(
                        people: people)));
    }

    /// <summary>
    /// Turns an outbound squad back. This is the only place that starts a return, for a recall and for a destroyed
    /// portal. The same campaign comes back when the squad is on its way home already or the order is gone.
    /// </summary>
    internal static RunCampaign Return(RunCampaign campaign, string orderId)
    {
        AssaultOrder? outbound = campaign.Orders.FirstOrDefault(predicate: order => order.Phase
                == AssaultPhase.Outbound && StringComparer.Ordinal.Equals(x: order.Id, y: orderId));
        return outbound is null ? campaign : campaign.WithOrders(orders: [.. campaign.Orders.Select(
                selector: order => !ReferenceEquals(objA: order, objB: outbound) ? order : order with
                {
                    Phase = AssaultPhase.Returning,
                })]);
    }

    /// <summary>
    /// Runs after the players got their survivors in the same publication. A member who now has a player leaves the
    /// squad, so no published root has a controlled member.
    /// </summary>
    internal static RunCampaign ReleaseControlled(RunCampaign campaign, RunPopulation population)
    {
        return Leave(campaign: campaign, population: population, serves: _ => true);
    }

    /// <summary>
    /// Gets the order that a survivor is a member of, or null. This is the only test for membership: the activity of a
    /// member changes when it fights or eats.
    /// </summary>
    internal static AssaultOrder? OrderOf(RunCampaign? campaign, string survivorId)
    {
        return campaign?.Orders.FirstOrDefault(predicate: order => order.Members.Contains(value: survivorId,
                comparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// Gets the activity row of a survivor with another kind and target. Its cargo stays with it. The list of a
    /// <see cref="RoomWalk"/> does not: it names own things and no goods, and it holds only for that walk.
    /// </summary>
    internal static CampActivity Record(string survivorId, CampActivity? activity, CampActivityKind kind,
            string? targetId)
    {
        return new CampActivity(survivorId: survivorId, kind: kind, targetId: targetId, stage: 0, reason: null,
                cargo: activity is null || RoomWalk.Is(activity: activity) ? [] : activity.Cargo,
                decidedAt: activity?.DecidedAt);
    }

    /// <summary>
    /// Is true for a member that is not in a fight and stands inside the present camp border of its side, the border
    /// included. A member on the other half of the camp is inside too.
    /// </summary>
    internal static bool Back(CampBundle candidate, SiteSide side, string survivorId)
    {
        RunSurvivor member = candidate.Population.Survivors.First(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: survivorId));
        decimal x = RunCampSafety.ContactX(world: candidate.World, survivor: member);
        (long left, long right) = candidate.World.CampBorders;
        return (side == SiteSide.Left ? x >= left : x <= right)
                && candidate.Camp.People.ActivityOf(survivorId: survivorId)?.Kind != CampActivityKind.Defending;
    }

    /// <summary>
    /// Ends every returning order whose members are all back. The same campaign comes back when no order ends.
    /// </summary>
    private static RunCampaign Close(RunCampaign campaign, CampBundle candidate)
    {
        ImmutableArray<AssaultOrder> open = [.. campaign.Orders.Where(predicate: order => order.Phase
                == AssaultPhase.Outbound || !order.Members.All(predicate: id => Back(candidate: candidate,
                        side: order.Side, survivorId: id)))];
        return open.Length == campaign.Orders.Length ? campaign : campaign.WithOrders(orders: open);
    }

    /// <summary>
    /// Removes every member that is dead, gone, under player control or not serving, and every order that has no member
    /// left. The same campaign comes back when nobody leaves.
    /// </summary>
    private static RunCampaign Leave(RunCampaign campaign, RunPopulation population, Func<RunSurvivor, bool> serves)
    {
        if (campaign.Orders.IsEmpty)
        {
            return campaign;
        }

        var staying = population.Candidates().Where(predicate: serves).Select(selector: survivor => survivor.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        if (campaign.Orders.All(predicate: order => order.Members.All(predicate: staying.Contains)))
        {
            return campaign;
        }

        return campaign.WithOrders(orders: [.. campaign.Orders.Select(selector: order => order with
        {
            Members = [.. order.Members.Where(predicate: staying.Contains)],
        }).Where(predicate: order => !order.Members.IsEmpty)]);
    }
}
