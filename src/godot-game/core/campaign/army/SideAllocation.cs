using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>
/// Shares the warriors out between the left and the right side. A warrior is stationed on its side while it is on no
/// squad order, also when it hauls loot or still walks to its post.
/// </summary>
internal static class SideAllocation
{
    /// <summary>
    /// Runs after the outcome and only while the run is not lost. It gives each warrior a side, and a step that reaches
    /// a new mark (a multiple of the rebalance interval) evens out the sides. The empty interval of a command never
    /// does. A step over several marks evens out once: the camp knows only at the end of a step who fights and where
    /// everybody stands, so a second pass would move nobody. Only tests step so far; the game steps once for each
    /// frame.
    /// </summary>
    internal static CampaignFrame Settle(CampaignFrame frame)
    {
        CampInterval interval = frame.Moment.Interval;
        RunCampaign campaign = Allot(definitions: interval.Definitions, campaign: frame.Campaign,
                candidate: frame.Candidate);
        long mark = decimal.ToInt64(d: decimal.Floor(d: interval.Now
                / interval.Definitions.Campaign.Assault.RebalanceInterval));
        if (interval.Now > interval.Previous && mark > campaign.LastMark)
        {
            campaign = Rebalance(definitions: interval.Definitions, campaign: campaign, candidate: frame.Candidate)
                    .WithMark(lastMark: mark);
        }

        return frame.WithCampaign(campaign: campaign);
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

    /// <summary>Lists the living warriors of a side that are on no squad order, in ID order.</summary>
    internal static ImmutableArray<RunSurvivor> Stationed(RunDefinitions definitions, RunCampaign campaign,
            CampBundle candidate, SiteSide side)
    {
        RunCampaign allotted = Allot(definitions: definitions, campaign: campaign, candidate: candidate);
        var members = allotted.Warriors.Where(predicate: row => row.Side == side && !Ordered(campaign: allotted,
                survivorId: row.SurvivorId)).Select(selector: row => row.SurvivorId)
                .ToHashSet(comparer: StringComparer.Ordinal);
        return [.. candidate.Population.Ordinary().Where(predicate: survivor => members.Contains(item: survivor.Id))];
    }

    /// <summary>
    /// Gets the distance in subunits at which a survivor answers a hostile. For a warrior it is the firing range with
    /// a usable bow and arrows, and the engagement range with everything else. For a civilian it is the danger range.
    /// A bow that the survivor only carries to the stash does not count.
    /// </summary>
    internal static long Reach(RunDefinitions definitions, CampBundle bundle, RunSurvivor survivor)
    {
        if (RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role))
        {
            return bundle.World.Settings.DangerUnits * RunWorld.SubunitsPerUnit;
        }

        AssaultSettings assault = definitions.Campaign.Assault;
        ImmutableHashSet<long> goods = RunCampSupplies.Cargo(activity: bundle.Camp.People.ActivityOf(
                survivorId: survivor.Id));
        return RoleDuty.StrikeReach(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                goods: goods) is null
                && RunCombatRefill.Ready(inventory: bundle.Inventory, definitions: definitions, survivorId: survivor.Id)
                ? assault.ArcherFiring : assault.ThreatEngagement;
    }

    /// <summary>
    /// Gets the nearest hostile when it is within the reach of the survivor, the border included. Most of them have
    /// nobody near, so a check of the ground distance comes before the search for the nearest one.
    /// </summary>
    internal static RunSurvivor? Threat(RunDefinitions definitions, CampBundle bundle, RunSurvivor survivor)
    {
        decimal reach = Reach(definitions: definitions, bundle: bundle, survivor: survivor);
        if (!bundle.Population.Survivors.Any(predicate: target => target.Hostile && target.Health > 0 && Math.Abs(
                value: target.PositionSubunitsExact - survivor.PositionSubunitsExact) <= reach)
                || RunCampPolicy.NearestHostile(bundle: bundle, survivor: survivor) is not { } hostile)
        {
            return null;
        }

        (decimal x, decimal y) from = RunCombat.Contact(world: bundle.World, survivor: survivor);
        (decimal x, decimal y) to = RunCombat.Contact(world: bundle.World, survivor: hostile);
        return (to.x - from.x) * (to.x - from.x) + (to.y - from.y) * (to.y - from.y) <= reach * reach ? hostile : null;
    }

    /// <summary>
    /// Moves free warriors from the fuller side to the other one until the sides differ by at most one or nobody is
    /// free. The shortest walk to the other post goes first, then the lower ID. Only the side changes; the warrior
    /// walks there by its duty. A warrior under player control, in a fight or on a squad order is not free.
    /// </summary>
    private static RunCampaign Rebalance(RunDefinitions definitions, RunCampaign campaign, CampBundle candidate)
    {
        ImmutableArray<RunSurvivor> left = Stationed(definitions: definitions, campaign: campaign,
                candidate: candidate, side: SiteSide.Left);
        ImmutableArray<RunSurvivor> right = Stationed(definitions: definitions, campaign: campaign,
                candidate: candidate, side: SiteSide.Right);
        SiteSide other = left.Length > right.Length ? SiteSide.Right : SiteSide.Left;
        long post = Post(candidate: candidate, side: other);
        var moved = (other == SiteSide.Right ? left : right).Where(predicate: survivor => Free(candidate: candidate,
                survivorId: survivor.Id)).OrderBy(keySelector: survivor => Math.Abs(value: RunCampSafety.ContactX(
                        world: candidate.World, survivor: survivor) - post))
                .ThenBy(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal)
                .Take(count: Math.Abs(value: left.Length - right.Length) / 2).Select(selector: survivor => survivor.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        return moved.Count == 0 ? campaign : campaign.WithWarriors(warriors: [.. campaign.Warriors.Select(
                selector: row => moved.Contains(item: row.SurvivorId) ? row with { Side = other } : row)]);
    }

    private static bool Free(CampBundle candidate, string survivorId)
    {
        return !candidate.Population.Leased(survivorId: survivorId)
                && candidate.Camp.People.ActivityOf(survivorId: survivorId)?.Kind != CampActivityKind.Defending;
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
