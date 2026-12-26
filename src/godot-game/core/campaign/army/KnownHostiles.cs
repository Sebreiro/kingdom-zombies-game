using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Lists the hostiles that the camp knows about.</summary>
internal static class KnownHostiles
{
    /// <summary>
    /// Gets the contact points of all living hostiles on explored ground, in ID order. A hostile on unexplored ground
    /// is left out as in <see cref="SideAttacks"/>, because people that act on it would tell the player what nobody has
    /// seen. Without a campaign nothing is known.
    /// </summary>
    internal static ImmutableArray<(decimal x, decimal y)> Of(RunCampaign? campaign, CampBundle candidate)
    {
        return campaign is null ? [] : [.. candidate.Population.Survivors.Where(predicate: body => body.Hostile
                && body.Health > 0 && ExploredGround.Contains(campaign: campaign, x: RunCampSafety.ContactX(
                        world: candidate.World, survivor: body)))
                .OrderBy(keySelector: body => body.Id, comparer: StringComparer.Ordinal)
                .Select(selector: body => RunCombat.Contact(world: candidate.World, survivor: body))];
    }
}
