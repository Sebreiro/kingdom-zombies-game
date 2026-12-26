using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>
/// Answers the destruction of a portal with an attack on the camp. Like the defenders it is silent: no event, notice or
/// public row tells a player about it.
/// </summary>
internal static class PortalRetaliation
{
    /// <summary>
    /// Runs directly after the new defense waves. Each portal that was destroyed in this moment gives the nearest
    /// living portal of each side one wave that is ready at once, with the values of the present stage. All
    /// destruction of the moment comes first, so a portal that fell together with another is never a source.
    /// </summary>
    internal static CampaignFrame Commit(CampaignFrame frame)
    {
        RunCampaign campaign = frame.Campaign;
        string[] fallen = Fallen(frame: frame);
        if (fallen.Length == 0)
        {
            return frame;
        }

        string[] sources = [.. NearestPortals.Of(campaign: campaign, territory: frame.Candidate.Camp.Territory,
                mainX: frame.Candidate.World.MainBuilding.X).Order(comparer: StringComparer.Ordinal)];
        long now = frame.Moment.Interval.Now;
        long trigger = campaign.NextTrigger;
        WaveInputs inputs = Inputs(frame: frame);
        List<CampaignWave> waves = [.. campaign.Waves];
        foreach ((string destroyed, string source) in fallen.SelectMany(collectionSelector: _ => sources,
                resultSelector: (portal, source) => (portal, source)))
        {
            string id = IdOf(destroyed: destroyed, source: source);
            if (WaveLimits.HasRoom(waves: waves, trigger: trigger, count: inputs.Count)
                    && !waves.Exists(match: wave => StringComparer.Ordinal.Equals(x: wave.Id, y: id)))
            {
                waves.Add(item: new CampaignWave
                {
                    Id = id,
                    Kind = WaveKind.Retaliation,
                    SourceId = source,
                    Trigger = trigger,
                    TriggeredAt = now,
                    ReadyAt = now,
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

    /// <summary>Gets the ID of the wave that a living portal sends for a destroyed one.</summary>
    internal static string IdOf(string destroyed, string source)
    {
        return "wave.retaliation." + destroyed + "." + source;
    }

    /// <summary>
    /// Lists the portals that lived at the start of the moment and do not live any more, in ID order. The destruction
    /// time cannot say this, because a command can follow a step at the same millisecond.
    /// </summary>
    private static string[] Fallen(CampaignFrame frame)
    {
        return [.. frame.Moment.Campaign.Portals.Where(predicate: before => before.DestroyedAt is null
                && frame.Campaign.Portals.Any(predicate: portal => portal.DestroyedAt is not null
                        && StringComparer.Ordinal.Equals(x: portal.Id, y: before.Id)))
                .Select(selector: portal => portal.Id).Order(comparer: StringComparer.Ordinal)];
    }

    private static WaveInputs Inputs(CampaignFrame frame)
    {
        RunDefinitions definitions = frame.Moment.Interval.Definitions;
        StageSettings stage = definitions.Campaign.Progression.Stages[CampaignStage.Of(definitions: definitions,
                day: frame.Candidate.Camp.Clock.Day)];
        return new WaveInputs
        {
            Stage = stage.Index,
            Count = stage.Retaliation,
            Weights = stage.Weights.Weights,
            Quality = stage.Quality,
            WindowMs = decimal.ToInt64(d: decimal.Ceiling(d: definitions.Campaign.Portals.RetaliationRelease)),
        };
    }
}
