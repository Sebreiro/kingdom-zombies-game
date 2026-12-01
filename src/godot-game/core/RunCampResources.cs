using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Holds the camp food plants, the living wildlife and the wildlife replay stream.</summary>
internal static partial class RunCampResources
{
    internal static State Initial(string sessionKey)
    {
        uint hash = 2166136261;
        foreach (char unit in "camp.wildlife:" + sessionKey)
        {
            hash = unchecked((hash ^ unit) * 16777619);
        }

        return new State(plants: [], animals: [], wildlifeSeed: unchecked((int)hash), wildlifeDraw: 0, wildlifeDay: 0);
    }

    /// <summary>Runs the resources slot of the camp tick: this step's wildlife hits, then wildlife flight.</summary>
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        return AdvanceWildlife(candidate: candidate, interval: interval);
    }

    internal static State Reconcile(State state, RunPopulation population, RunInventory inventory, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state;
    }

    /// <summary>Refills plant stock at dawn of the given day; the plants plan implements it.</summary>
    internal static RunCamp.Bundle RefillPlants(RunCamp.Bundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: day, other: 1);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        return candidate;
    }

    /// <summary>Introduces the day's wildlife batch at dawn through the wildlife admission.</summary>
    internal static RunCamp.Bundle IntroduceWildlife(RunCamp.Bundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: day, other: 1);
        return AdmitWildlife(candidate: candidate, day: day, definitions: definitions);
    }

    internal static Data Capture(State state)
    {
        return new Data
        {
            Plants = [.. state.Plants.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new PlantData
                    {
                        Id = row.Id, Food = row.Food, X = row.X, Stock = row.Stock,
                    })],
            Animals = [.. state.Animals.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new AnimalData
                    {
                        Id = row.Id, Species = row.Species, Zone = row.Zone, Day = row.Day, X = row.X,
                        Facing = row.Facing, Health = row.Health,
                    })],
            WildlifeSeed = state.WildlifeSeed,
            WildlifeDraw = state.WildlifeDraw,
            WildlifeDay = state.WildlifeDay,
            RuntimeContract = ReplayRandom.PinnedRuntimeContract,
        };
    }

    internal static State Restore(Data data)
    {
        RunCamp.Require(valid: StringComparer.Ordinal.Equals(x: data.RuntimeContract,
                y: ReplayRandom.PinnedRuntimeContract), problem: "WILDLIFE_RANDOM");
        return new State(
                plants: [.. data.Plants.Select(selector: row => new Plant(id: row.Id, food: row.Food, x: row.X,
                        stock: row.Stock))],
                animals: [.. data.Animals.Select(selector: row => new Animal(id: row.Id, species: row.Species,
                        zone: row.Zone, day: row.Day, x: row.X, facing: row.Facing, health: row.Health))],
                wildlifeSeed: data.WildlifeSeed, wildlifeDraw: data.WildlifeDraw, wildlifeDay: data.WildlifeDay);
    }

    internal static void Validate(FoundationSession.RunPublication root, State state)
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
        ImmutableDictionary<string, RunCampDefinitions.Prey> prey = root.Definitions.Camp.Wildlife.Prey;
        foreach (Animal animal in state.Animals)
        {
            RunCampDefinitions.Prey? species = prey.GetValueOrDefault(key: animal.Species);
            RunCamp.Require(valid: species is not null, problem: "WILDLIFE_SPECIES");
            RunCamp.Require(valid: species is not null && animal.Health <= species.Health, problem: "WILDLIFE_HEALTH");
            RunCamp.Require(valid: Math.Abs(value: animal.X) <= RunWorld.TravelLimitSubunits,
                    problem: "WILDLIFE_POSITION");
            string carcass = CarcassId(animalId: animal.Id);
            RunCamp.Require(valid: RunCamp.ValidId(id: carcass) && !root.World.OccupiesId(id: carcass),
                    problem: "WILDLIFE_CARCASS");
        }
    }

    internal static ImmutableArray<PlantRow> PlantRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Resources.Plants.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new PlantRow(id: row.Id, food: row.Food, x: row.X, stock: row.Stock))];
    }

    internal static ImmutableArray<WildlifeRow> WildlifeRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Resources.Animals.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new WildlifeRow(id: row.Id, species: row.Species, x: row.X,
                        facing: row.Facing))];
    }

    internal sealed record Plant
    {
        internal Plant(string id, string food, long x, int stock)
        {
            Id = id;
            Food = food;
            X = x;
            Stock = stock;
        }

        internal string Id { get; }
        internal string Food { get; }
        internal long X { get; }
        internal int Stock { get; }
    }

    internal sealed record Animal
    {
        internal Animal(string id, string species, string zone, int day, decimal x, int facing, decimal health)
        {
            Id = id;
            Species = species;
            Zone = zone;
            Day = day;
            X = x;
            Facing = facing;
            Health = health;
        }

        internal string Id { get; }
        internal string Species { get; }
        internal string Zone { get; }
        internal int Day { get; }
        internal decimal X { get; }
        internal int Facing { get; }
        internal decimal Health { get; }
    }

    internal sealed record State
    {
        internal State(ImmutableArray<Plant> plants, ImmutableArray<Animal> animals, int wildlifeSeed,
                long wildlifeDraw, int wildlifeDay)
        {
            Plants = plants;
            Animals = animals;
            WildlifeSeed = wildlifeSeed;
            WildlifeDraw = wildlifeDraw;
            WildlifeDay = wildlifeDay;
        }

        internal ImmutableArray<Plant> Plants { get; }
        internal ImmutableArray<Animal> Animals { get; }
        internal int WildlifeSeed { get; }
        internal long WildlifeDraw { get; }

        /// <summary>Gets the last dawn day whose wildlife batch this section applied; 0 before the first.</summary>
        internal int WildlifeDay { get; }

        internal State WithPlants(ImmutableArray<Plant> plants)
        {
            return new State(plants: plants, animals: Animals, wildlifeSeed: WildlifeSeed, wildlifeDraw: WildlifeDraw,
                    wildlifeDay: WildlifeDay);
        }

        internal State WithAnimals(ImmutableArray<Animal> animals, long wildlifeDraw)
        {
            return new State(plants: Plants, animals: animals, wildlifeSeed: WildlifeSeed, wildlifeDraw: wildlifeDraw,
                    wildlifeDay: WildlifeDay);
        }

        internal State WithWildlifeDay(int wildlifeDay)
        {
            return new State(plants: Plants, animals: Animals, wildlifeSeed: WildlifeSeed, wildlifeDraw: WildlifeDraw,
                    wildlifeDay: wildlifeDay);
        }
    }

    internal sealed record PlantRow
    {
        internal PlantRow(string id, string food, long x, int stock)
        {
            Id = id;
            Food = food;
            X = x;
            Stock = stock;
        }

        internal string Id { get; }
        internal string Food { get; }
        internal long X { get; }
        internal int Stock { get; }
    }

    internal sealed record WildlifeRow
    {
        internal WildlifeRow(string id, string species, decimal x, int facing)
        {
            Id = id;
            Species = species;
            X = x;
            Facing = facing;
        }

        internal string Id { get; }
        internal string Species { get; }
        internal decimal X { get; }
        internal int Facing { get; }
    }

    internal sealed class Data
    {
        public required PlantData[] Plants { get; init; }
        public required AnimalData[] Animals { get; init; }
        public required int WildlifeSeed { get; init; }
        public required long WildlifeDraw { get; init; }
        public required int WildlifeDay { get; init; }
        public required string RuntimeContract { get; init; }
    }

    internal sealed class PlantData
    {
        public required string Id { get; init; }
        public required string Food { get; init; }
        public required long X { get; init; }
        public required int Stock { get; init; }
    }

    internal sealed class AnimalData
    {
        public required string Id { get; init; }
        public required string Species { get; init; }
        public required string Zone { get; init; }
        public required int Day { get; init; }
        public required decimal X { get; init; }
        public required int Facing { get; init; }
        public required decimal Health { get; init; }
    }
}
