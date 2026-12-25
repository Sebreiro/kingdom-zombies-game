using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Loadout;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Creates the zombies of the campaign. No other place does.</summary>
internal static class ZombieSpawner
{
    /// <summary>
    /// Gives each due spawn, in the given order, the next zombie number, a body at its portal, a contact, a record and
    /// its belongings. Type and belongings come from the stream of the wave and the place in it and from the captured
    /// inputs of the wave, so the present stage and the living zombies have no part in them. When the numbers of the
    /// zombies or of the items have run out, no more zombies come and the run goes on.
    /// </summary>
    internal static CampaignFrame Spawn(CampaignFrame frame, IReadOnlyList<DueSpawn> due)
    {
        if (due.Count == 0 || !InventoryBatch.HasNumbers(inventory: frame.Candidate.Inventory))
        {
            return frame;
        }

        RunDefinitions definitions = frame.Moment.Interval.Definitions;
        RunCampaign campaign = frame.Campaign;
        CampBundle before = frame.Candidate;
        var taken = before.Population.Survivors.Select(selector: row => row.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        List<RunSurvivor> bodies = [];
        List<ZombieRecord> records = [];
        List<ImmutableArray<InventoryItem>> lots = [];
        long number = campaign.LastZombie;
        foreach (DueSpawn spawn in due)
        {
            if (NextId(taken: taken, number: ref number) is not { } id)
            {
                break;
            }

            ReplayRandom random = SpawnRandom.For(secret: campaign.Secret,
                    contract: campaign.RuntimeContract, waveId: spawn.Wave.Id, index: spawn.Index);
            string archetype = Archetype(inputs: spawn.Wave.Inputs, random: random);
            bodies.Add(item: Body(definitions: definitions, world: before.World, id: id, archetype: archetype,
                    source: spawn.Wave.SourceId));
            records.Add(item: new ZombieRecord
            {
                Id = id,
                WaveId = spawn.Wave.Id,
                SourceId = spawn.Wave.SourceId,
                Mode = ZombieMode.Attack,
                DestinationId = null,
                TargetId = null,
                Direction = 0,
                StopX = null,
            });
            lots.Add(item: ZombieBelongings.Generate(definitions: definitions, archetypeId: archetype,
                    quality: spawn.Wave.Inputs.Quality, random: random, zombieId: id));
        }

        if (bodies.Count == 0)
        {
            return frame;
        }

        RunPopulation people = before.Population;
        var population = new RunPopulation(survivors: people.Survivors.AddRange(items: bodies), leases: people.Leases,
                issuedBindings: people.IssuedBindings, lastControlGeneration: people.LastControlGeneration);
        RunWorld world = before.World.WithHostiles(hostiles: before.World.Hostiles.AddRange(items: bodies.Select(
                selector: body => new WorldHostile(id: body.Id, contact: before.World.ActorContact(survivor: body)))));
        return frame.WithCandidate(candidate: new CampBundle(camp: before.Camp, population: population,
                inventory: InventoryBatch.Insert(inventory: before.Inventory, lots: lots, definitions: definitions,
                        population: population), world: world, combat: before.Combat))
                .WithCampaign(campaign: campaign.WithZombies(zombies: campaign.Zombies.AddRange(items: records))
                        .WithIssued(nextTrigger: campaign.NextTrigger, lastZombie: number,
                                lastOrder: campaign.LastOrder));
    }

    /// <summary>
    /// Takes the next number that no body has. A restored run can hold a body with a higher number than the last one,
    /// and two bodies with one ID would break the run. The result is null after the highest number.
    /// </summary>
    private static string? NextId(HashSet<string> taken, ref long number)
    {
        while (number < CampaignChecks.MaximumZombies)
        {
            number++;
            string id = FormattableString.Invariant(formattable: $"zombie-{number:D6}");
            if (taken.Add(item: id))
            {
                return id;
            }
        }

        return null;
    }

    /// <summary>Draws the type. It is always the first draw of a zombie.</summary>
    private static string Archetype(WaveInputs inputs, ReplayRandom random)
    {
        var weights = new WeightTable(weights: inputs.Weights);
        return ProgressionReader.ArchetypeIds[weights.Pick(roll: SpawnRandom.Below(random: random,
                limit: WeightTable.Total))];
    }

    /// <summary>Makes a rested body with full health that stands outside its portal and looks at the camp.</summary>
    private static RunSurvivor Body(RunDefinitions definitions, RunWorld world, string id, string archetype,
            string source)
    {
        PortalProfile portal = definitions.Campaign.Portals.Profiles[source];
        var body = new RunSurvivor(id: id, positionSubunits: portal.SpawnX - world.Origin.X,
                facing: portal.Side == MapSide.Left ? 1 : -1, health: 0, stamina: 0, role: archetype)
        {
            Hostile = true,
        };
        var profile = ActorProfile.Of(definitions: definitions, survivor: body);
        return body with { Health = profile.MaximumHealth, Stamina = profile.MaximumStamina };
    }
}
