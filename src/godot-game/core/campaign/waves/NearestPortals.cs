using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>
/// The one rule for the closest living portal of a side. Only the campaign says whether a portal lives; the territory
/// gives its side and its place. Equal distances are decided by the ordinal ID.
/// </summary>
internal static class NearestPortals
{
    /// <summary>
    /// Gets the living portal of each side that is closest to the main building: no, one or two IDs, the closest first.
    /// </summary>
    internal static ImmutableArray<string> Of(RunCampaign campaign, CampTerritoryState territory, long mainX)
    {
        IEnumerable<TerritoryPortal> closest = Living(campaign: campaign, territory: territory)
                .GroupBy(keySelector: portal => portal.Side)
                .Select(selector: side => ByDistance(portals: side, x: mainX).First());
        return [.. ByDistance(portals: closest, x: mainX).Select(selector: portal => portal.Id)];
    }

    /// <summary>
    /// Gets the living portal of a side that is closest to a world x, or null when the side has none.
    /// </summary>
    internal static string? On(RunCampaign campaign, CampTerritoryState territory, SiteSide side, decimal x)
    {
        return ByDistance(portals: Living(campaign: campaign, territory: territory)
                .Where(predicate: portal => portal.Side == side), x: x).FirstOrDefault()?.Id;
    }

    /// <summary>
    /// Gets the living portal to which a zombie at a world x goes home: the closest of the side of the main building on
    /// which it stands, or without one the closest anywhere. A zombie exactly at the main building belongs to the side
    /// of its source. The result is null when no portal lives.
    /// </summary>
    internal static string? Home(RunCampaign campaign, CampTerritoryState territory, long mainX, decimal x,
            string sourceId)
    {
        SiteSide side = x < mainX ? SiteSide.Left : x > mainX ? SiteSide.Right : territory.Portals.First(
                predicate: portal => StringComparer.Ordinal.Equals(x: portal.Id, y: sourceId)).Side;
        return On(campaign: campaign, territory: territory, side: side, x: x) ?? ByDistance(portals: Living(
                campaign: campaign, territory: territory), x: x).FirstOrDefault()?.Id;
    }

    private static IEnumerable<TerritoryPortal> Living(RunCampaign campaign, CampTerritoryState territory)
    {
        return territory.Portals.Where(predicate: portal => campaign.Portals.Any(predicate: row =>
                row.DestroyedAt is null && StringComparer.Ordinal.Equals(x: row.Id, y: portal.Id)));
    }

    private static IOrderedEnumerable<TerritoryPortal> ByDistance(IEnumerable<TerritoryPortal> portals, decimal x)
    {
        return portals.OrderBy(keySelector: portal => Math.Abs(value: portal.X - x))
                .ThenBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal);
    }
}
