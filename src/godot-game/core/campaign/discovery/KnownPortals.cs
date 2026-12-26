using System;
using System.Linq;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;

namespace KingdomZombies.Core.Campaign.Discovery;

/// <summary>Finds the portal that stands between the camp and the rest of a side.</summary>
internal static class KnownPortals
{
    /// <summary>
    /// Gets the living portal of a side that is nearest to the center of the map, ties by ordinal ID, or null when the
    /// side has none. It also names an unexplored portal, so the caller decides what a player may see. Only the
    /// campaign says whether a portal lives; the territory gives its side and its place.
    /// </summary>
    internal static KnownPortal? Next(RunCampaign campaign, CampTerritoryState territory, SiteSide side)
    {
        TerritoryPortal? next = territory.Portals.Where(predicate: portal => portal.Side == side
                && campaign.Portals.Any(predicate: row => row.DestroyedAt is null
                        && StringComparer.Ordinal.Equals(x: row.Id, y: portal.Id)))
                .OrderBy(keySelector: portal => Math.Abs(value: portal.X))
                .ThenBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal).FirstOrDefault();
        return next is null ? null : new KnownPortal
        {
            Id = next.Id,
            X = next.X,
            Explored = ExploredGround.Contains(campaign: campaign, x: next.X),
        };
    }
}
