using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>
/// Answers a hit on a portal with defenders. It is silent on purpose: no event, notice or public row tells a player
/// that defenders come. Only the damage itself can be seen.
/// </summary>
internal static class PortalDefenders
{
    /// <summary>
    /// The start of the ID of every defense wave. A zombie keeps the ID, so it still says that it is a defender.
    /// </summary>
    internal const string WavePrefix = "wave.defense.";

    /// <summary>
    /// Runs fourth, after the clock. A portal that lost health in this moment, still lives and is outside its cooldown
    /// gets one defense wave with the values of the present stage or of its own lowest stage. The delay counts from
    /// the end of the moment. Neither the distance of a person nor the number of living defenders has a part in it.
    /// </summary>
    internal static CampaignFrame Provoke(CampaignFrame frame)
    {
        ImmutableArray<PortalHit> hits = frame.Candidate.Combat.PortalHits;
        if (hits.IsEmpty)
        {
            return frame;
        }

        RunCampaign campaign = frame.Campaign;
        RunCampaignDefinitions tables = frame.Moment.Interval.Definitions.Campaign;
        long now = frame.Moment.Interval.Now;
        long trigger = campaign.NextTrigger;
        var portals = campaign.Portals.ToBuilder();
        List<CampaignWave> waves = [.. campaign.Waves];
        for (int index = 0; index < portals.Count; index++)
        {
            CampaignPortal portal = portals[index];
            if (!Provoked(portal: portal, hits: hits, now: now, cooldown: tables.Portals.DefenseCooldown)
                    || !tables.Portals.Profiles.TryGetValue(key: portal.Id, value: out PortalProfile? profile))
            {
                continue;
            }

            WaveInputs inputs = Inputs(frame: frame, profile: profile);
            if (!WaveLimits.HasRoom(waves: waves, trigger: trigger, count: inputs.Count))
            {
                continue;
            }

            portal = portal with { LastDefenseAt = now, Defenses = checked(portal.Defenses + 1) };
            portals[index] = portal;
            waves.Add(item: new CampaignWave
            {
                Id = FormattableString.Invariant(formattable: $"{WavePrefix}{portal.Id}.{portal.Defenses}"),
                Kind = WaveKind.Defense,
                SourceId = portal.Id,
                Trigger = trigger,
                TriggeredAt = now,
                ReadyAt = now + decimal.ToInt64(d: decimal.Ceiling(d: tables.Portals.DefenseDelay)),
                Inputs = inputs,
                StartedAt = null,
                Released = 0,
            });
            trigger = checked(trigger + 1);
        }

        return trigger == campaign.NextTrigger ? frame : frame.WithCampaign(campaign: campaign
                .WithPortals(portals: portals.ToImmutable())
                .WithWaves(waves: [.. waves.OrderBy(keySelector: wave => wave.Id, comparer: StringComparer.Ordinal)])
                .WithIssued(nextTrigger: trigger, lastZombie: campaign.LastZombie, lastOrder: campaign.LastOrder));
    }

    private static bool Provoked(CampaignPortal portal, ImmutableArray<PortalHit> hits, long now, decimal cooldown)
    {
        return portal.DestroyedAt is null && !(now - portal.LastDefenseAt < cooldown)
                && hits.Any(predicate: hit => hit.Damage > 0
                        && StringComparer.Ordinal.Equals(x: hit.PortalId, y: portal.Id));
    }

    private static WaveInputs Inputs(CampaignFrame frame, PortalProfile profile)
    {
        RunDefinitions definitions = frame.Moment.Interval.Definitions;
        StageSettings stage = definitions.Campaign.Progression.Stages[Math.Max(val1: profile.MinimumStage,
                val2: CampaignStage.Of(definitions: definitions, day: frame.Candidate.Camp.Clock.Day))];
        return new WaveInputs
        {
            Stage = stage.Index,
            Count = profile.Defenders,
            Weights = stage.Weights.Weights,
            Quality = stage.Quality,
            WindowMs = decimal.ToInt64(d: decimal.Ceiling(d: definitions.Campaign.Portals.DefenseRelease)),
        };
    }
}
