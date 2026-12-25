using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>
/// Starts and ends the waves of the night. A step over more whole days than the clock replays
/// (<c>RunCampClock.ReplayedCycles</c>, 128 days), which play never makes, replays only its newest dusks and dawns; the
/// nights before them have no waves.
/// </summary>
internal static class RegularWaves
{
    /// <summary>
    /// Runs at the dusk of a day, after the releases that were due before it. From the first scheduled night on it
    /// gives the nearest living portal of each side its wave of this night, with the present values of the stage table.
    /// </summary>
    internal static CampaignFrame Nightfall(CampaignFrame frame, int day, long at)
    {
        RunCampaign campaign = frame.Campaign;
        ProgressionSettings progression = frame.Moment.Interval.Definitions.Campaign.Progression;
        if (campaign.IsEmpty || day < progression.FirstScheduledNight)
        {
            return frame;
        }

        StageSettings stage = progression.Stages[CampaignStage.Of(definitions: frame.Moment.Interval.Definitions,
                day: day)];
        var inputs = new WaveInputs
        {
            Stage = stage.Index,
            Count = stage.Regular,
            Weights = stage.Weights.Weights,
            Quality = stage.Quality,
            WindowMs = decimal.ToInt64(d: decimal.Ceiling(d: progression.RegularRelease)),
        };
        long trigger = campaign.NextTrigger;
        List<CampaignWave> waves = [.. campaign.Waves];
        foreach (string source in NearestPortals.Of(campaign: campaign, territory: frame.Candidate.Camp.Territory,
                mainX: frame.Candidate.World.MainBuilding.X).Order(comparer: StringComparer.Ordinal))
        {
            string id = FormattableString.Invariant(formattable: $"wave.regular.{day}.{source}");
            if (WaveLimits.HasRoom(waves: waves, trigger: trigger, count: inputs.Count)
                    && !waves.Exists(match: wave => StringComparer.Ordinal.Equals(x: wave.Id, y: id)))
            {
                waves.Add(item: new CampaignWave
                {
                    Id = id,
                    Kind = WaveKind.Regular,
                    SourceId = source,
                    Trigger = trigger,
                    TriggeredAt = at,
                    ReadyAt = at,
                    Inputs = inputs,
                    StartedAt = null,
                    Released = 0,
                });
                trigger = checked(trigger + 1);
            }
        }

        return trigger == campaign.NextTrigger ? frame : frame.WithCampaign(campaign: campaign.WithWaves(
                waves: [.. waves.OrderBy(keySelector: wave => wave.Id, comparer: StringComparer.Ordinal)])
                .WithIssued(nextTrigger: trigger, lastZombie: campaign.LastZombie, lastOrder: campaign.LastOrder));
    }

    /// <summary>
    /// Runs at the dawn of a day, after the releases that were due before it. It drops the regular waves that still
    /// have unspawned zombies. A source that becomes free here starts its next wave at the dawn and not before it, so
    /// its waiting waves are ready from the dawn on. A regular wave without unspawned zombies keeps its source busy
    /// until its window ends.
    /// </summary>
    internal static CampaignFrame Dawn(CampaignFrame frame, int day, long at)
    {
        ImmutableArray<CampaignWave> waves = frame.Campaign.Waves;
        if (!waves.Any(predicate: Unfinished))
        {
            return frame;
        }

        var freed = waves.Where(predicate: wave => Unfinished(wave: wave) && wave.StartedAt is not null)
                .Select(selector: wave => wave.SourceId).ToHashSet(comparer: StringComparer.Ordinal);
        return frame.WithCampaign(campaign: frame.Campaign.WithWaves(waves: [.. waves
                .Where(predicate: wave => !Unfinished(wave: wave)).Select(selector: wave => wave.StartedAt is null
                        && wave.ReadyAt < at && freed.Contains(item: wave.SourceId) ? wave with { ReadyAt = at }
                        : wave)]));
    }

    private static bool Unfinished(CampaignWave wave)
    {
        return wave.Kind is WaveKind.Regular && wave.Released < wave.Inputs.Count;
    }
}
