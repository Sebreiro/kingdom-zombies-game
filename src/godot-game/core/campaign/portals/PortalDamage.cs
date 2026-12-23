using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Portals;

/// <summary>Says where a portal can be hit, and turns the hits of a moment into lost portal health.</summary>
internal static class PortalDamage
{
    /// <summary>
    /// Lists the living portals in ordinal ID order with their DT-09 hit boxes on the ground of the world.
    /// </summary>
    internal static ImmutableArray<(string id, (decimal left, decimal bottom, decimal right, decimal top) bounds)>
            Boxes(RunPublication current)
    {
        long ground = current.World.Origin.Y + current.World.GroundContactSubunits;
        var living = current.Campaign.Portals.Where(predicate: portal => portal.DestroyedAt is null)
                .Select(selector: portal => portal.Id).ToHashSet(comparer: StringComparer.Ordinal);
        ImmutableDictionary<string, PortalProfile> profiles = current.Definitions.Campaign.Portals.Profiles;
        return [.. current.Camp.Territory.Portals.Where(predicate: portal => living.Contains(item: portal.Id)
                && profiles.ContainsKey(key: portal.Id))
                .OrderBy(keySelector: portal => portal.Id, comparer: StringComparer.Ordinal)
                .Select(selector: portal =>
                {
                    SubunitRect box = profiles[portal.Id].HitBox;
                    return (portal.Id, ((decimal)portal.X + box.X, (decimal)ground - box.Y - box.Height,
                            (decimal)portal.X + box.X + box.Width, (decimal)ground - box.Y));
                })];
    }

    /// <summary>
    /// Runs first in a moment. It takes the sum of the hits of the moment from the health of their portals, so their
    /// order changes nothing. A portal at 0 is destroyed at the end of the moment, opens its way and loses its waves,
    /// before any other rule reads the portals. A hit on a portal that does not live or is not known has no effect.
    /// </summary>
    internal static CampaignFrame Apply(CampaignFrame frame)
    {
        ImmutableArray<PortalHit> hits = frame.Candidate.Combat.PortalHits;
        if (hits.IsEmpty)
        {
            return frame;
        }

        long now = frame.Moment.Interval.Now;
        var portals = frame.Campaign.Portals.ToBuilder();
        var destroyed = new HashSet<string>(comparer: StringComparer.Ordinal);
        for (int index = 0; index < portals.Count; index++)
        {
            CampaignPortal portal = portals[index];
            decimal damage = hits.Where(predicate: hit => hit.Damage > 0
                    && StringComparer.Ordinal.Equals(x: hit.PortalId, y: portal.Id)).Sum(selector: hit => hit.Damage);
            if (damage == 0 || portal.DestroyedAt is not null)
            {
                continue;
            }

            bool falls = damage >= portal.Health;
            portals[index] = portal with
            {
                Health = falls ? 0 : portal.Health - damage,
                DestroyedAt = falls ? now : null,
            };
            if (falls)
            {
                _ = destroyed.Add(item: portal.Id);
            }
        }

        if (portals.SequenceEqual(second: frame.Campaign.Portals))
        {
            return frame;
        }

        frame = frame.WithCampaign(campaign: frame.Campaign.WithPortals(portals: portals.ToImmutable()));
        return destroyed.Count == 0 ? frame : frame.WithCampaign(campaign: frame.Campaign.WithWaves(
                waves: [.. frame.Campaign.Waves.Where(predicate: wave => !destroyed.Contains(item: wave.SourceId))]))
                .WithCandidate(candidate: RunCampTerritory.WithDestroyed(candidate: frame.Candidate,
                        map: frame.Moment.Interval.Definitions.Camp.Sites, portalIds: destroyed));
    }
}
