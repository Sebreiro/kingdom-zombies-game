using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Sends the zombies home at dawn and back to the attack at dusk.</summary>
internal static class DawnRetreat
{
    /// <summary>
    /// Runs at the dawn of a day, after the regular waves ended. It gives every zombie a living portal to go back to.
    /// Without a living portal nobody gets an order.
    /// </summary>
    internal static CampaignFrame Order(CampaignFrame frame, int day, long at)
    {
        return Send(frame: frame, chosen: _ => true);
    }

    /// <summary>
    /// Runs at the dusk of a day, after the new regular waves. Zombies that are still on their way attack again.
    /// </summary>
    internal static CampaignFrame End(CampaignFrame frame, int day, long at)
    {
        return Stop(frame: frame);
    }

    /// <summary>
    /// Sends each chosen living zombie from its place to the nearest living portal of its side, or without one to the
    /// nearest anywhere. Its way starts with the choice at the end of the moment.
    /// </summary>
    internal static CampaignFrame Send(CampaignFrame frame, Func<ZombieRecord, bool> chosen)
    {
        if (frame.Campaign.Portals.All(predicate: portal => portal.DestroyedAt is not null))
        {
            return frame;
        }

        Dictionary<string, RunSurvivor> bodies = ZombieTargets.LivingBodies(population: frame.Candidate.Population);
        return Edit(frame: frame, edit: record => chosen(arg: record)
                && bodies.TryGetValue(key: record.Id, value: out RunSurvivor? body)
                ? record with
                {
                    Mode = ZombieMode.Retreat,
                    DestinationId = NearestPortals.Home(campaign: frame.Campaign,
                            territory: frame.Candidate.Camp.Territory, mainX: frame.Candidate.World.MainBuilding.X,
                            x: frame.Candidate.World.Origin.X + body.PositionSubunitsExact,
                            sourceId: record.SourceId),
                } : record);
    }

    /// <summary>Lets every zombie attack again from its place.</summary>
    internal static CampaignFrame Stop(CampaignFrame frame)
    {
        return Edit(frame: frame, edit: record => record.Mode == ZombieMode.Attack && record.DestinationId is null
                ? record : record with { Mode = ZombieMode.Attack, DestinationId = null });
    }

    private static CampaignFrame Edit(CampaignFrame frame, Func<ZombieRecord, ZombieRecord> edit)
    {
        ImmutableArray<ZombieRecord> records = frame.Campaign.Zombies;
        ImmutableArray<ZombieRecord> edited = [.. records.Select(selector: edit)];
        return edited.SequenceEqual(second: records) ? frame
                : frame.WithCampaign(campaign: frame.Campaign.WithZombies(zombies: edited));
    }
}
