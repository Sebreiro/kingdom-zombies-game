using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Says which side of the camp zombies attack.</summary>
internal static class SideAttacks
{
    /// <summary>
    /// A side is attacked while a living zombie in Attack stands on explored ground on it. A zombie exactly at the main
    /// building attacks both sides. Zombies on unexplored ground, zombies on their way home and waves that still wait
    /// do not count, because warriors that act on them would tell the player what nobody has seen. Without a campaign
    /// nothing is attacked.
    /// </summary>
    internal static (bool left, bool right) Of(RunCampaign? campaign, CampBundle candidate)
    {
        (bool left, bool right) = (false, false);
        HashSet<string> attackers = campaign is null ? [] : campaign.Zombies.Where(predicate: record =>
                record.Mode == ZombieMode.Attack).Select(selector: record => record.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        if (campaign is null || attackers.Count == 0)
        {
            return (left, right);
        }

        long main = candidate.World.MainBuilding.X;
        foreach (RunSurvivor body in candidate.Population.Survivors)
        {
            decimal x = RunCampSafety.ContactX(world: candidate.World, survivor: body);
            bool news = body.Hostile && body.Health > 0 && (x <= main && !left || x >= main && !right);
            if (news && attackers.Contains(item: body.Id) && ExploredGround.Contains(campaign: campaign, x: x))
            {
                left |= x <= main;
                right |= x >= main;
            }

            if (left && right)
            {
                break;
            }
        }

        return (left, right);
    }
}
