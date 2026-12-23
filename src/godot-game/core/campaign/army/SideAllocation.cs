using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>
/// Shares the warriors out between the left and the right side. A warrior is stationed on its side while it is on no
/// squad order, also when it hauls loot or still walks to its post.
/// </summary>
internal static class SideAllocation
{
    /// <summary>
    /// Runs after the outcome and only while the run is not lost. It gives each warrior a side and moves warriors at
    /// each mark when the sides are uneven.
    /// </summary>
    internal static CampaignFrame Settle(CampaignFrame frame)
    {
        return frame.WithCampaign(campaign: Allot(definitions: frame.Moment.Interval.Definitions,
                campaign: frame.Campaign, candidate: frame.Candidate));
    }

    /// <summary>
    /// Gives a side to every living warrior without one, in ID order, and drops the rows of everybody else. The side
    /// with fewer stationed warriors comes first, then the shorter walk to the post, then the left side. The same
    /// campaign comes back when nothing changes.
    /// </summary>
    internal static RunCampaign Allot(RunDefinitions definitions, RunCampaign campaign, CampBundle candidate)
    {
        ImmutableArray<RunSurvivor> warriors = [.. candidate.Population.Ordinary().Where(predicate: survivor =>
                IsWarrior(definitions: definitions, survivor: survivor))];
        if (campaign.Warriors.Select(selector: row => row.SurvivorId).SequenceEqual(second: warriors.Select(
                selector: survivor => survivor.Id), comparer: StringComparer.Ordinal))
        {
            return campaign;
        }

        var sides = campaign.Warriors.ToDictionary(keySelector: row => row.SurvivorId, elementSelector: row => row.Side,
                comparer: StringComparer.Ordinal);
        int lead = warriors.Where(predicate: survivor => sides.ContainsKey(key: survivor.Id)
                && !Ordered(campaign: campaign, survivorId: survivor.Id))
                .Sum(selector: survivor => sides[survivor.Id] == SiteSide.Left ? 1 : -1);
        long left = Post(candidate: candidate, side: SiteSide.Left);
        long right = Post(candidate: candidate, side: SiteSide.Right);
        foreach (RunSurvivor survivor in warriors.Where(predicate: survivor => !sides.ContainsKey(key: survivor.Id)))
        {
            decimal x = RunCampSafety.ContactX(world: candidate.World, survivor: survivor);
            bool goesLeft = lead == 0 ? Math.Abs(value: x - left) <= Math.Abs(value: x - right) : lead < 0;
            sides.Add(key: survivor.Id, value: goesLeft ? SiteSide.Left : SiteSide.Right);
            lead += Ordered(campaign: campaign, survivorId: survivor.Id) ? 0 : goesLeft ? 1 : -1;
        }

        return campaign.WithWarriors(warriors: [.. warriors.Select(selector: survivor => new WarriorSide
        {
            SurvivorId = survivor.Id,
            Side = sides[survivor.Id],
        })]);
    }

    /// <summary>
    /// Gets the stored side of a warrior, or the side that <see cref="Allot"/> would give it now. Null for a survivor
    /// that is no living warrior. Without a campaign only the people of the candidate count.
    /// </summary>
    internal static SiteSide? SideOf(RunDefinitions definitions, RunCampaign? campaign, CampBundle candidate,
            string survivorId)
    {
        RunSurvivor? survivor = candidate.Population.Survivors.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        if (survivor is null || !IsWarrior(definitions: definitions, survivor: survivor))
        {
            return null;
        }

        RunCampaign known = campaign ?? RunCampaign.Empty;
        return (Row(campaign: known, survivorId: survivorId) ?? Row(campaign: Allot(definitions: definitions,
                campaign: known, candidate: candidate), survivorId: survivorId))?.Side;
    }

    /// <summary>Gets the world x of the guard post of a side. The rule is <see cref="RoleDuty.GuardPost"/>.</summary>
    internal static long Post(CampBundle candidate, SiteSide side)
    {
        return RoleDuty.GuardPost(sites: candidate.Camp.Sites, world: candidate.World, side: side).X;
    }

    private static WarriorSide? Row(RunCampaign campaign, string survivorId)
    {
        return campaign.Warriors.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.SurvivorId,
                y: survivorId));
    }

    /// <summary>Is true for a living survivor of the camp whose role defends it.</summary>
    private static bool IsWarrior(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.EligibleForControl && !RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role);
    }

    private static bool Ordered(RunCampaign campaign, string survivorId)
    {
        return campaign.Orders.Any(predicate: order => order.Members.Contains(value: survivorId,
                comparer: StringComparer.Ordinal));
    }
}
