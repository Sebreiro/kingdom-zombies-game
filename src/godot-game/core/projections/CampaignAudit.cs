#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Reads the hidden facts of a campaign for test drivers: the secret, the waves, every portal, every living zombie with
/// its items, and the orders. Only the owner of the session can call it. It is in no public world, no private view
/// and no message, and a release build does not contain it. A missing value is null and never left out.
/// </summary>
internal static class CampaignAudit
{
    /// <summary>Builds one row of a publication. It changes nothing, and lists keep the order of the state.</summary>
    internal static JsonElement Read(RunPublication root)
    {
        RunCampaign campaign = root.Campaign;
        CampaignOutcome outcome = campaign.Outcome;
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = root.ElapsedMilliseconds,
            RunCampClock.Header(camp: root.Camp).Day,
            campaign.Secret,
            campaign.RuntimeContract,
            campaign.NextTrigger,
            campaign.LastZombie,
            campaign.LastOrder,
            campaign.LastMark,
            Waves = Waves(campaign: campaign),
            Zombies = Zombies(root: root),
            People = People(root: root),
            StashFunds = RunStash.StashQuantity(inventory: root.Inventory,
                    definitionId: root.Definitions.Camp.Jobs.MoneyItemId),
            Portals = Portals(root: root),
            PortalHits = PortalHits(root: root),
            Explored = campaign.Explored.Select(selector: span => new { span.From, span.To }),
            Warriors = campaign.Warriors.Select(selector: row => new { row.SurvivorId, Side = row.Side.ToString() }),
            Orders = Orders(campaign: campaign),
            Outcome = new
            {
                outcome.VictoryAt,
                outcome.VictoryDay,
                outcome.Dismissed,
                outcome.DefeatAt,
                outcome.DefeatDay,
                outcome.MainDestroyed,
                outcome.NoSurvivors,
            },
        });
    }

    private static IEnumerable<object> Waves(RunCampaign campaign)
    {
        return campaign.Waves.Select(selector: wave => new
        {
            wave.Id,
            Kind = wave.Kind.ToString(),
            wave.SourceId,
            wave.Trigger,
            wave.TriggeredAt,
            wave.ReadyAt,
            wave.StartedAt,
            wave.Released,
            Inputs = new
            {
                wave.Inputs.Stage,
                wave.Inputs.Count,
                wave.Inputs.WindowMs,
                wave.Inputs.Weights,
                wave.Inputs.Quality,
            },
        });
    }

    /// <summary>
    /// Gives the living zombies that have a record. A dead one is a corpse, one that left has no row any more, and a
    /// test stand-in is no zombie.
    /// </summary>
    private static IEnumerable<object> Zombies(RunPublication root)
    {
        var bodies = root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0)
                .ToDictionary(keySelector: row => row.Id, comparer: StringComparer.Ordinal);
        return root.Campaign.Zombies.Where(predicate: record => bodies.ContainsKey(key: record.Id))
                .Select(selector: record => Zombie(root: root, record: record, body: bodies[record.Id]));
    }

    private static object Zombie(RunPublication root, ZombieRecord record, RunSurvivor body)
    {
        return new
        {
            record.Id,
            Archetype = body.Role,
            record.WaveId,
            record.SourceId,
            Mode = record.Mode.ToString(),
            record.DestinationId,
            record.TargetId,
            X = RunCombat.Contact(world: root.World, survivor: body).x,
            Pushed = body.PushedSubunits,
            body.Hits,
            Strike = Strike(body: body),
            body.Health,
            Maximum = ActorProfile.Of(definitions: root.Definitions, survivor: body).MaximumHealth,
            Items = Items(root: root, survivorId: body.Id),
        };
    }

    /// <summary>
    /// Gives the last melee blow of a zombie with its target and the end of its interval, or null after a shot and
    /// before the first blow. The public row names no target and shows a blow longer than its interval lasts. In the
    /// air the blow has its planned landing, and after that the time at which it landed, on somebody or as a miss. A
    /// cancelled blow has neither.
    /// </summary>
    private static object? Strike(RunSurvivor body)
    {
        return body.StrikeAt is not { } at || body.StruckId is not { } targetId ? null
                : new
                {
                    At = at,
                    TargetId = targetId,
                    ReadyAt = body.AttackAvailableAt,
                    body.LandsAt,
                    LandedAt = body.LandedAt >= at ? body.LandedAt : null,
                };
    }

    /// <summary>Gives the living people, whose health and gear no public row holds.</summary>
    private static IEnumerable<object> People(RunPublication root)
    {
        return root.Population.Survivors.Where(predicate: row => !row.Hostile && row.Health > 0)
                .Select(selector: row => new { row.Id, row.Health, Items = Items(root: root, survivorId: row.Id) });
    }

    private static IEnumerable<object> Items(RunPublication root, string survivorId)
    {
        return root.Inventory.CarriedBy(survivorId: survivorId).Select(selector: item => new
        {
            item.Id,
            Definition = item.DefinitionId,
            item.Quantity,
            Durability = item.Condition,
        });
    }

    private static IEnumerable<object> Portals(RunPublication root)
    {
        return root.Campaign.Portals.Select(selector: portal =>
        {
            PortalProfile profile = root.Definitions.Campaign.Portals.Profiles[key: portal.Id];
            return new
            {
                portal.Id,
                profile.X,
                portal.Health,
                Maximum = profile.Health,
                portal.DestroyedAt,
                portal.LastDefenseAt,
                portal.Defenses,
            };
        });
    }

    /// <summary>
    /// Gives the arrows that met a portal in this publication. A blow by hand and a hit of the fixture leave no row.
    /// </summary>
    private static IEnumerable<object> PortalHits(RunPublication root)
    {
        return root.Combat.Impacts.Where(predicate: impact => impact.Kind == ProjectileKind.Portal)
                .Select(selector: impact => new { impact.SourceId, impact.TargetId, impact.At, impact.Damage });
    }

    private static IEnumerable<object> Orders(RunCampaign campaign)
    {
        return campaign.Orders.Select(selector: order => new
        {
            order.Id,
            Side = order.Side.ToString(),
            order.PortalId,
            Phase = order.Phase.ToString(),
            order.Members,
            order.Payer,
            order.StartedAt,
        });
    }
}
#endif
