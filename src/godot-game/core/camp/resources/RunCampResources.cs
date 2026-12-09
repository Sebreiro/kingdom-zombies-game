using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Camp.Resources.CampPlantResources;
using static KingdomZombies.Core.Camp.Resources.CampWildlifeResources;

namespace KingdomZombies.Core.Camp.Resources;

/// <summary>Holds the camp food plants, the living wildlife and the wildlife replay stream.</summary>
internal static class RunCampResources
{
    internal static CampResourcesState Initial(string sessionKey)
    {
        uint hash = 2166136261;
        foreach (char unit in "camp.wildlife:" + sessionKey)
        {
            hash = unchecked((hash ^ unit) * 16777619);
        }

        return new CampResourcesState(plants: [], animals: [], wildlifeSeed: unchecked((int)hash), wildlifeDraw: 0,
                wildlifeDay: 0, plantDay: 0, harvests: []);
    }

    /// <summary>
    /// Runs the resources slot of the camp tick: the opening plants, gathering work and collection, then this step's
    /// wildlife hits and wildlife flight.
    /// </summary>
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        return AdvanceWildlife(candidate: AdvanceGathering(candidate: SeedPlants(candidate: candidate,
                definitions: interval.Definitions), interval: interval), interval: interval);
    }

    internal static CampResourcesState Reconcile(CampResourcesState state, RunPopulation population,
            RunInventory inventory, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state;
    }

    /// <summary>Refills every plant to its dawn stock once at dawn of the given day through the plant refill.</summary>
    internal static RunCamp.Bundle RefillPlants(RunCamp.Bundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: day, other: 1);
        return RefillToLimit(candidate: candidate, day: day, definitions: definitions);
    }

    /// <summary>Introduces the day's wildlife batch at dawn through the wildlife admission.</summary>
    internal static RunCamp.Bundle IntroduceWildlife(RunCamp.Bundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: day, other: 1);
        return AdmitWildlife(candidate: candidate, day: day, definitions: definitions);
    }

    internal static CampResourcesData Capture(CampResourcesState state)
    {
        return new CampResourcesData
        {
            Plants = [.. state.Plants.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new CampPlantData
                    {
                        Id = row.Id, Food = row.Food, X = row.X, Stock = row.Stock,
                    })],
            Animals = [.. state.Animals.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new CampAnimalData
                    {
                        Id = row.Id, Species = row.Species, Zone = row.Zone, Day = row.Day, X = row.X,
                        Facing = row.Facing, Health = row.Health,
                    })],
            WildlifeSeed = state.WildlifeSeed,
            WildlifeDraw = state.WildlifeDraw,
            WildlifeDay = state.WildlifeDay,
            PlantDay = state.PlantDay,
            Harvests = [.. state.Harvests.OrderBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new CampHarvestData
                    {
                        SurvivorId = row.SurvivorId, PlantId = row.PlantId, WorkMilliseconds = row.WorkMilliseconds,
                    })],
            RuntimeContract = ReplayRandom.PinnedRuntimeContract,
        };
    }

    internal static CampResourcesState Restore(CampResourcesData data)
    {
        RunCamp.Require(valid: StringComparer.Ordinal.Equals(x: data.RuntimeContract,
                y: ReplayRandom.PinnedRuntimeContract), problem: "WILDLIFE_RANDOM");
        return new CampResourcesState(
                plants: [.. data.Plants.Select(selector: row => new CampPlant(id: row.Id, food: row.Food, x: row.X,
                        stock: row.Stock))],
                animals: [.. data.Animals.Select(selector: row => new CampAnimal(id: row.Id, species: row.Species,
                        zone: row.Zone, day: row.Day, x: row.X, facing: row.Facing, health: row.Health))],
                wildlifeSeed: data.WildlifeSeed, wildlifeDraw: data.WildlifeDraw, wildlifeDay: data.WildlifeDay,
                plantDay: data.PlantDay, harvests: [.. data.Harvests.Select(selector: row => new CampHarvest(
                        survivorId: row.SurvivorId, plantId: row.PlantId, workMilliseconds: row.WorkMilliseconds))]);
    }

    internal static void Validate(FoundationSession.RunPublication root, CampResourcesState state)
    {
        RunCamp.Require(valid: state.WildlifeDraw is >= 0 and <= ReplayRandom.MaxDrawPosition,
                problem: "WILDLIFE_RANDOM");
        var plants = new HashSet<string>(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Plants.All(predicate: plant => RunCamp.ValidId(id: plant.Id)
                && plants.Add(item: plant.Id) && RunCamp.ValidId(id: plant.Food) && RunCamp.ValidX(x: plant.X)
                && plant.Stock >= 0), problem: "PLANT");
        var animals = new HashSet<string>(comparer: StringComparer.Ordinal);
        int today = root.Camp.Clock.Day;
        RunCamp.Require(valid: state.Animals.All(predicate: animal => RunCamp.ValidId(id: animal.Id)
                && animals.Add(item: animal.Id) && RunCamp.ValidId(id: animal.Species)
                && RunCamp.ValidId(id: animal.Zone) && animal.Day >= 1 && animal.Day <= today
                && animal.X is >= -1_000_000_000 and <= 1_000_000_000 && animal.Facing is -1 or 1
                && animal.Health > 0), problem: "ANIMAL");
        RunCamp.Require(valid: state.WildlifeDay >= 0 && state.WildlifeDay <= today, problem: "WILDLIFE_DAY");
        ImmutableDictionary<string, Prey> prey = root.Definitions.Camp.Wildlife.Prey;
        foreach (CampAnimal animal in state.Animals)
        {
            Prey? species = prey.GetValueOrDefault(key: animal.Species);
            RunCamp.Require(valid: species is not null, problem: "WILDLIFE_SPECIES");
            RunCamp.Require(valid: species is not null && animal.Health <= species.Health, problem: "WILDLIFE_HEALTH");
            RunCamp.Require(valid: Math.Abs(value: animal.X) <= RunWorld.TravelLimitSubunits,
                    problem: "WILDLIFE_POSITION");
            string carcass = CarcassId(animalId: animal.Id);
            RunCamp.Require(valid: RunCamp.ValidId(id: carcass) && !root.World.OccupiesId(id: carcass),
                    problem: "WILDLIFE_CARCASS");
        }

        ValidatePlants(root: root, state: state);
        ValidateHarvests(root: root, state: state);
        ValidateAuthored(root: root, state: state);
    }

    /// <summary>
    /// Checks the applied refill day against the clock and, on the authored map, the plant set: no plant before the
    /// opening dawn (PlantDay 0), and once it ran the exact DT-09 plant set (ID, food and X); every plant that names a
    /// DT-09 site holds at most the configuration-independent DT-08 dawn-stock ceiling (AC-43, AC-45); a stock above a
    /// lowered configured limit is kept, and the next dawn refills to the current limit (AC-44).
    /// </summary>
    internal static void ValidatePlants(FoundationSession.RunPublication root, CampResourcesState state)
    {
        RunCamp.Require(valid: state.PlantDay >= 0 && state.PlantDay <= root.Camp.Clock.Day, problem: "PLANT_DAY");
        if (!AuthoredMap(camp: root.Camp))
        {
            return;
        }

        RunDefinitions definitions = root.Definitions;
        ImmutableArray<PlantSite> sites = definitions.Camp.Sites.Plants;
        bool exact = state.PlantDay == 0 ? state.Plants.IsEmpty : state.Plants.Length == sites.Length
                && sites.All(predicate: site => state.Plants.Count(predicate: plant => Grows(
                        definitions: definitions, plant: plant, site: site)) == 1);
        RunCamp.Require(valid: exact, problem: "PLANT_SET");
        RunCamp.Require(valid: state.Plants.All(predicate: plant => Limit(definitions: definitions,
                plantId: plant.Id) is null || plant.Stock <= MaximumDawnStock), problem: "PLANT_STOCK");
    }

    /// <summary>
    /// Checks the harvest rows: ascending by survivor ID with one row per survivor, a non-hostile survivor of the
    /// population (alive or dead), a plant of this section and work strictly between 0 and the
    /// configuration-independent gather ceiling; progress above a lowered per-item time counts toward one collection
    /// on the next Step (AC-44).
    /// </summary>
    internal static void ValidateHarvests(FoundationSession.RunPublication root, CampResourcesState state)
    {
        string? previous = null;
        foreach (CampHarvest row in state.Harvests)
        {
            RunCamp.Require(valid: (previous is null
                    || StringComparer.Ordinal.Compare(x: previous, y: row.SurvivorId) < 0)
                    && root.Population.Survivors.Any(predicate: survivor => !survivor.Hostile
                            && StringComparer.Ordinal.Equals(x: survivor.Id, y: row.SurvivorId))
                    && state.Plants.Any(predicate: plant => StringComparer.Ordinal.Equals(x: plant.Id,
                            y: row.PlantId))
                    && row.WorkMilliseconds > 0 && row.WorkMilliseconds < MaximumGatherMilliseconds,
                    problem: "PLANT_HARVEST");
            previous = row.SurvivorId;
        }
    }

    internal static ImmutableArray<CampPlantRow> PlantRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Resources.Plants.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new CampPlantRow(id: row.Id, food: row.Food, x: row.X, stock: row.Stock))];
    }

    internal static ImmutableArray<CampWildlifeRow> WildlifeRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Resources.Animals.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new CampWildlifeRow(id: row.Id, species: row.Species, x: row.X,
                        facing: row.Facing))];
    }

    /// <summary>The DT-02 dawn event that refills the plants (the clock's dawn processing spelling).</summary>
    private const string RefillPlantsEvent = "refill-plants";

    /// <summary>
    /// The configuration-independent restore ceiling of a plant's Stock: the DT-08 <c>dawnStock</c> loader range
    /// maximum (food-wildlife.json and map-sites.json, at most 10 000), so a stock captured under a higher limit still
    /// restores after the limit is lowered (AC-44, 07-32 planning decision 2).
    /// </summary>
    private const int MaximumDawnStock = 10_000;

    /// <summary>
    /// The configuration-independent restore ceiling of Harvest progress: the DT-08 <c>secondsPerItem</c> loader range
    /// maximum, <see cref="RunDefinitions.MaximumDurationSeconds"/> seconds in milliseconds (07-32 decision 2).
    /// </summary>
    private const decimal MaximumGatherMilliseconds = RunDefinitions.MaximumDurationSeconds * 1000m;

    /// <summary>The DT-02 dawn event that admits the day's wildlife batch.</summary>
    private const string IntroduceWildlifeEvent = "introduce-wildlife";

    /// <summary>
    /// Checks the authored-map-only rules (plain sessions keep free-form animals and section days 0 while their clock
    /// processes dawns). Each animal names a DT-09 wildlife zone and carries its canonical admission identity
    /// <c>{zone}.d{day}.{species}.{n}</c> with n at least 1. A processed current-day refill or batch has advanced its
    /// section day to the clock day, so that dawn's work is never lost. An animal's day never requires a processed ID:
    /// a restore may drop the current day's batch identity while that day's animals remain (E045).
    /// </summary>
    private static void ValidateAuthored(FoundationSession.RunPublication root, CampResourcesState state)
    {
        if (!AuthoredMap(camp: root.Camp))
        {
            return;
        }

        ImmutableArray<WildlifeZone> zones = root.Definitions.Camp.Sites.WildlifeZones;
        foreach (CampAnimal animal in state.Animals)
        {
            RunCamp.Require(valid: zones.Any(predicate: zone => StringComparer.Ordinal.Equals(x: zone.Id,
                    y: animal.Zone)), problem: "WILDLIFE_ZONE");
            RunCamp.Require(valid: Canonical(animal: animal), problem: "WILDLIFE_ID");
        }

        RunCampClock.State clock = root.Camp.Clock;
        RunCamp.Require(valid: !Processed(clock: clock, dawnEvent: RefillPlantsEvent) || state.PlantDay == clock.Day,
                problem: "PLANT_REFILL_DAY");
        RunCamp.Require(valid: !Processed(clock: clock, dawnEvent: IntroduceWildlifeEvent)
                || state.WildlifeDay == clock.Day, problem: "WILDLIFE_BATCH_DAY");
    }

    /// <summary>
    /// Is true when the animal's ID rebuilds exactly from its zone, day and species and the ordinal after the last dot;
    /// the rebuild rejects leading zeros, signs and non-ASCII digits.
    /// </summary>
    private static bool Canonical(CampAnimal animal)
    {
        string ordinal = animal.Id[(animal.Id.LastIndexOf(value: '.') + 1)..];
        return int.TryParse(s: ordinal, style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                result: out int n) && n >= 1 && StringComparer.Ordinal.Equals(x: animal.Id, y: AnimalId(
                        zone: animal.Zone, day: animal.Day, species: animal.Species, ordinal: n));
    }

    /// <summary>Is true when the clock holds the current day's identity of the dawn event.</summary>
    private static bool Processed(RunCampClock.State clock, string dawnEvent)
    {
        return clock.Processed.Contains(value: RunCampClock.DawnEventId(day: clock.Day, dawnEvent: dawnEvent),
                comparer: StringComparer.Ordinal);
    }
}
