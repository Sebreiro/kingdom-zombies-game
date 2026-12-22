using System;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign;

/// <summary>
/// Refuses a restored run whose campaign cannot have come from play. The limits are fixed and do not follow the
/// tables, so a changed table never refuses a snapshot.
/// </summary>
internal static class CampaignChecks
{
    internal const int PortalCount = 6;
    internal const decimal MaximumPortalHealth = 1_000_000;

    internal static void Validate(RunPublication root)
    {
        ValidatePortals(campaign: root.Campaign, territory: root.Camp.Territory);
    }

    /// <summary>
    /// Accepts no portal, or the six of the territory in ordinal order. A destroyed portal needs a territory row that
    /// is not active. The reverse is no rule: a territory row can be inactive while the campaign portal lives.
    /// </summary>
    private static void ValidatePortals(RunCampaign campaign, CampTerritoryState territory)
    {
        if (campaign.IsEmpty)
        {
            return;
        }

        Require(valid: campaign.Portals.Length == PortalCount && campaign.Portals.Select(selector: portal => portal.Id)
                .SequenceEqual(second: territory.Portals.Select(selector: portal => portal.Id)
                        .Order(comparer: StringComparer.Ordinal), comparer: StringComparer.Ordinal),
                problem: "PORTALS");
        foreach (CampaignPortal portal in campaign.Portals)
        {
            bool destroyed = portal.DestroyedAt is not null;
            Require(valid: portal.Health is >= 0 and <= MaximumPortalHealth && (portal.Health == 0) == destroyed
                    && !(destroyed && territory.Portals.Any(predicate: row => row.Active
                            && StringComparer.Ordinal.Equals(x: row.Id, y: portal.Id))), problem: "PORTALS");
        }
    }

    private static void Require(bool valid, string problem)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_CAMPAIGN_" + problem);
        }
    }
}
