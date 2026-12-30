using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Takes zombies that reached their portal out of the run.</summary>
internal static class ZombieExit
{
    /// <summary>
    /// Runs second, after the destruction of portals and before the clock. Without a living portal every retreat ends.
    /// Otherwise a retreating zombie at its living portal leaves with its belongings, and then one whose portal is gone
    /// gets the next one. At the end the dead zombies without a corpse go. Only time lets a zombie leave, so a command
    /// and a repeated settlement never do.
    /// </summary>
    internal static CampaignFrame Apply(CampaignFrame frame)
    {
        bool passes = frame.Moment.Interval.Now > frame.Moment.Interval.Previous;
        frame = Homecoming(frame: frame, passes: passes);
        return passes ? FallenRows.Apply(frame: frame) : frame;
    }

    /// <summary>
    /// Takes bodies out of the run: their rows, records and contacts, and their place in the aim and the memory of the
    /// archers.
    /// </summary>
    internal static CampaignFrame Remove(CampaignFrame frame, HashSet<string> ids, RunInventory inventory,
            CombatState combat)
    {
        CampBundle candidate = frame.Candidate;
        RunPopulation people = candidate.Population;
        var population = new RunPopulation(survivors: people.Survivors.RemoveAll(match: row => row.Hostile
                && ids.Contains(item: row.Id)), leases: people.Leases, issuedBindings: people.IssuedBindings,
                lastControlGeneration: people.LastControlGeneration);
        RunWorld world = candidate.World;
        ImmutableArray<WorldHostile> contacts = world.Hostiles.RemoveAll(match: row => ids.Contains(item: row.Id));
        return frame.WithCandidate(candidate: new CampBundle(camp: candidate.Camp.WithGuards(
                guards: RunCampGuards.Forget(state: candidate.Camp.Guards, survivorIds: ids)), population: population,
                inventory: inventory, world: contacts == world.Hostiles ? world
                        : world.WithHostiles(hostiles: contacts), combat: combat))
                .WithCampaign(campaign: frame.Campaign.WithZombies(zombies: frame.Campaign.Zombies.RemoveAll(
                        match: record => ids.Contains(item: record.Id))));
    }

    /// <summary>Ends every retreat without a living portal, or lets zombies leave or turn to the next one.</summary>
    private static CampaignFrame Homecoming(CampaignFrame frame, bool passes)
    {
        if (!frame.Campaign.Zombies.Any(predicate: record => record.Mode == ZombieMode.Retreat))
        {
            return frame;
        }

        Dictionary<string, long> portals = ZombieTargets.LivingPortals(frame: frame);
        if (portals.Count == 0)
        {
            return DawnRetreat.Stop(frame: frame);
        }

        HashSet<string> leavers = passes ? Arrived(frame: frame, portals: portals) : [];
        return DawnRetreat.Send(frame: leavers.Count == 0 ? frame : Leave(frame: frame, leavers: leavers),
                chosen: record => record.Mode == ZombieMode.Retreat
                        && (record.DestinationId is not { } portal || !portals.ContainsKey(key: portal)));
    }

    /// <summary>
    /// Lists the living retreating zombies that stand exactly at their living portal. In a step over a dusk only those
    /// count that were there by the dusk. One that was down when the step began does not leave, and one that winds up
    /// a blow lands it first.
    /// </summary>
    private static HashSet<string> Arrived(CampaignFrame frame, Dictionary<string, long> portals)
    {
        var arrived = new HashSet<string>(comparer: StringComparer.Ordinal);
        Dictionary<string, RunSurvivor> bodies = ZombieTargets.LivingBodies(population: frame.Candidate.Population);
        long origin = frame.Candidate.World.Origin.X;
        foreach (ZombieRecord record in frame.Campaign.Zombies)
        {
            if (record.Mode == ZombieMode.Retreat && record.DestinationId is { } destination
                    && portals.TryGetValue(key: destination, value: out long portal)
                    && bodies.TryGetValue(key: record.Id, value: out RunSurvivor? body)
                    && origin + body.PositionSubunitsExact == portal
                    && !body.IsDown(now: frame.Moment.Interval.Previous)
                    && !Striking(previous: frame.Moment.Previous, body: body))
            {
                _ = arrived.Add(item: record.Id);
            }
        }

        long? dusk = arrived.Count == 0 ? null : CampaignClock.Due(campaign: frame.Campaign,
                clock: frame.Candidate.Camp.Clock, interval: frame.Moment.Interval)
                .Where(predicate: turn => turn.night).Select(selector: turn => (long?)turn.at).FirstOrDefault();
        if (dusk is { } at)
        {
            _ = arrived.RemoveWhere(match: id => !Reached(previous: frame.Moment.Previous,
                    at: bodies[key: id].PositionSubunitsExact, id: id, by: at));
        }

        return arrived;
    }

    /// <summary>
    /// Is true while the zombie has a blow in the air that keeps it at its portal. One whose last blow ended in this
    /// step goes, also when it began the next one at once: a short interval must not hold it there for good.
    /// </summary>
    private static bool Striking(RunPublication previous, RunSurvivor body)
    {
        return body.LandsAt is { } at && (Before(previous: previous, id: body.Id)?.LandsAt is not { } last
                || last == at);
    }

    /// <summary>
    /// Is true when the zombie walked the way from its last place until the instant or earlier. Both sides are
    /// distances, so nothing is rounded.
    /// </summary>
    private static bool Reached(RunPublication previous, decimal at, string id, long by)
    {
        RunSurvivor? body = Before(previous: previous, id: id);
        return body is not null && Math.Abs(value: at - body.PositionSubunitsExact)
                <= ActorProfile.Of(definitions: previous.Definitions, survivor: body).WalkSpeed
                        * RunLocomotion.Load(inventory: previous.Inventory, definitions: previous.Definitions,
                                survivorId: id).Speed * (by - previous.ElapsedMilliseconds);
    }

    /// <summary>Finds the row as it was before the step, or null.</summary>
    private static RunSurvivor? Before(RunPublication previous, string id)
    {
        return previous.Population.Survivors.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }

    /// <summary>
    /// Lets the zombies leave together with everything they carry. No corpse, no death and no loot stays. An arrow end
    /// of this step at one of them goes too, because it would name a target that no longer exists.
    /// </summary>
    private static CampaignFrame Leave(CampaignFrame frame, HashSet<string> leavers)
    {
        CombatState combat = frame.Candidate.Combat;
        return Remove(frame: frame, ids: leavers, inventory: frame.Candidate.Inventory.WithoutCarriedBy(
                survivorIds: leavers), combat: new CombatState(fatalHits: combat.FatalHits, arrows: combat.Arrows,
                        impacts: combat.Impacts.RemoveAll(match: impact => impact.Kind == ProjectileKind.Survivor
                                && leavers.Contains(item: impact.TargetId)), lastArrowId: combat.LastArrowId,
                        marks: combat.Marks, portalHits: combat.PortalHits));
    }
}
