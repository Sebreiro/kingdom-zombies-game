using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Follows the squads that are out: who is still a member and when an order ends.</summary>
internal static class AssaultProgress
{
    /// <summary>
    /// Runs after the warrior sides and only while the run is not lost. It removes members that are lost, under player
    /// control or no warrior any more, and ends an order without members. A survivor that left its order becomes idle,
    /// because no camp duty would take it out of an assault.
    /// </summary>
    internal static CampaignFrame Settle(CampaignFrame frame)
    {
        RunDefinitions definitions = frame.Moment.Interval.Definitions;
        RunCampaign campaign = Leave(campaign: frame.Campaign, population: frame.Candidate.Population,
                serves: survivor => !RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role));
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

    /// <summary>Gets the activity row of a survivor with another kind and target. Its cargo stays with it.</summary>
    internal static CampActivity Record(string survivorId, CampActivity? activity, CampActivityKind kind,
            string? targetId)
    {
        return new CampActivity(survivorId: survivorId, kind: kind, targetId: targetId, stage: 0, reason: null,
                cargo: activity?.Cargo ?? [], decidedAt: activity?.DecidedAt);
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
