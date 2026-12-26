using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;

namespace KingdomZombies.Core.Campaign;

/// <summary>Brings every dusk and dawn of a moment to the rules of the campaign.</summary>
internal static class CampaignClock
{
    /// <summary>
    /// Runs third in a moment. For each dusk and dawn inside the interval, in order and once, it runs the releases
    /// that were due before it and then the rules of that boundary. Then the day marker moves.
    /// </summary>
    internal static CampaignFrame Cross(CampaignFrame frame)
    {
        foreach ((int day, bool night, long at) in Due(campaign: frame.Campaign, clock: frame.Candidate.Camp.Clock,
                interval: frame.Moment.Interval))
        {
            frame = ReleaseQueue.Release(frame: frame, until: at, inclusive: false);
            frame = night ? Dusk(frame: frame, day: day, at: at) : Dawn(frame: frame, day: day, at: at);
        }

        return frame;
    }

    /// <summary>
    /// Lists the dusks and dawns inside (previous, now] from the oldest to the newest, without those up to the day
    /// markers of the campaign: these acted before. The clock stands at the end of the interval, and all instants are
    /// its own. The camp clock limits the parts of one interval, so a step over more boundaries than that, which play
    /// never makes, lists only the newest ones. A phase that starts exactly at now has no part of its own yet, so its
    /// start is added.
    /// </summary>
    internal static ImmutableArray<(int day, bool night, long at)> Due(RunCampaign campaign,
            CampClockState clock, CampInterval interval)
    {
        if (clock.PhaseStartedAt <= interval.Previous)
        {
            return [];
        }

        IEnumerable<(int day, bool night, long at)> starts = RunCampClock.Segments(state: clock,
                interval: interval).Skip(count: 1).Select(selector: part => (part.Day, part.Night, part.From));
        if (clock.PhaseStartedAt == interval.Now)
        {
            starts = starts.Append(element: (clock.Day, clock.Night, clock.PhaseStartedAt));
        }

        return [.. starts.Where(predicate: turn => turn.day > (turn.night ? campaign.LastNightDay
                : campaign.LastDawnDay))];
    }

    private static CampaignFrame Dusk(CampaignFrame frame, int day, long at)
    {
        frame = RegularWaves.Nightfall(frame: frame, day: day, at: at);
        frame = DawnRetreat.End(frame: frame, day: day, at: at);
        return frame.WithCampaign(campaign: frame.Campaign.WithBoundaries(lastNightDay: day,
                lastDawnDay: frame.Campaign.LastDawnDay));
    }

    private static CampaignFrame Dawn(CampaignFrame frame, int day, long at)
    {
        frame = RegularWaves.Dawn(frame: frame, day: day, at: at);
        frame = DawnRetreat.Order(frame: frame, day: day, at: at);
        return frame.WithCampaign(campaign: frame.Campaign.WithBoundaries(lastNightDay: frame.Campaign.LastNightDay,
                lastDawnDay: day));
    }
}
