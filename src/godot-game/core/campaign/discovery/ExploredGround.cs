using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;

namespace KingdomZombies.Core.Campaign.Discovery;

/// <summary>Keeps the ground that survivors have seen. The whole camp shares it, and it never shrinks.</summary>
internal static class ExploredGround
{
    /// <summary>
    /// Runs after the squads and only while the run is not lost. It adds the surroundings of every living survivor to
    /// the explored ground, with or without a player. A step also adds the whole way that a survivor walked in it. The
    /// empty interval of a command has no way: it may put a survivor somewhere, and only the new place counts.
    /// </summary>
    internal static CampaignFrame Reveal(CampaignFrame frame)
    {
        SiteMap map = frame.Moment.Interval.Definitions.Camp.Sites;
        Dictionary<string, decimal> starts = Starts(moment: frame.Moment);
        ImmutableArray<ExploredSpan> known = frame.Campaign.Explored;
        ImmutableArray<ExploredSpan> explored = Merge(spans: known.Concat(second: frame.Candidate.Population.Ordinary()
                .Select(selector: survivor =>
                {
                    decimal x = RunCampSafety.ContactX(world: frame.Candidate.World, survivor: survivor);
                    return Sight(map: map, from: starts.GetValueOrDefault(key: survivor.Id, defaultValue: x), to: x);
                }).Where(predicate: span => span.From <= span.To)));
        return explored.SequenceEqual(second: known) ? frame
                : frame.WithCampaign(campaign: frame.Campaign.WithExplored(explored: explored));
    }

    /// <summary>Is true when a survivor has seen the world x. Both ends of a span count.</summary>
    internal static bool Contains(RunCampaign campaign, decimal x)
    {
        return Contains(campaign: campaign, from: x, to: x);
    }

    /// <summary>
    /// Is true when a survivor has seen the whole way between two places. Two spans always have a gap between them.
    /// </summary>
    internal static bool Contains(RunCampaign campaign, decimal from, decimal to)
    {
        return campaign.Explored.Any(predicate: span => from >= span.From && to <= span.To);
    }

    /// <summary>Gets where each living survivor stood before a step. An empty interval gives nothing.</summary>
    private static Dictionary<string, decimal> Starts(CampaignMoment moment)
    {
        return moment.Interval.Now <= moment.Interval.Previous ? [] : moment.Previous.Population.Ordinary()
                .ToDictionary(keySelector: survivor => survivor.Id, elementSelector: survivor =>
                        RunCampSafety.ContactX(world: moment.Previous.World, survivor: survivor),
                        comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets what a survivor sees on its way between two places: whole subunits that are really in reach, so a part of
    /// a subunit does not count, and only inside the map. Outside the map the span ends before it starts.
    /// </summary>
    private static ExploredSpan Sight(SiteMap map, decimal from, decimal to)
    {
        decimal low = decimal.Ceiling(d: Math.Min(val1: from, val2: to) - map.RevealSubunits);
        decimal high = decimal.Floor(d: Math.Max(val1: from, val2: to) + map.RevealSubunits);
        return new ExploredSpan
        {
            From = decimal.ToInt64(d: Math.Max(val1: low, val2: map.LeftEdgeSubunits)),
            To = decimal.ToInt64(d: Math.Min(val1: high, val2: map.RightEdgeSubunits)),
        };
    }

    /// <summary>Sorts the spans from left to right and joins those with no unexplored subunit between.</summary>
    private static ImmutableArray<ExploredSpan> Merge(IEnumerable<ExploredSpan> spans)
    {
        ImmutableArray<ExploredSpan>.Builder merged = ImmutableArray.CreateBuilder<ExploredSpan>();
        foreach (ExploredSpan next in spans.OrderBy(keySelector: span => span.From))
        {
            if (merged.Count == 0 || next.From > merged[^1].To + 1)
            {
                merged.Add(item: next);
            }
            else if (next.To > merged[^1].To)
            {
                merged[^1] = merged[^1] with { To = next.To };
            }
        }

        return merged.ToImmutable();
    }
}
