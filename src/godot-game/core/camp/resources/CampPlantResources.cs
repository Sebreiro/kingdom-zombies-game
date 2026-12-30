using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Camp.Resources.CampWildlifeResources;

namespace KingdomZombies.Core.Camp.Resources;

/// <summary>
/// Finite camp plants, their daily refill to the limit, and gathering work and collection into real carried storage
/// (spec R05; game spec 6.3).
/// </summary>
internal static class CampPlantResources
{
    /// <summary>Gets the DT-09 plant site with the given ID (ordinal), or null.</summary>
    internal static PlantSite? Site(RunDefinitions definitions, string plantId)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        return definitions.Camp.Sites.Plants.FirstOrDefault(predicate: site => StringComparer.Ordinal.Equals(
                x: site.Id, y: plantId));
    }

    /// <summary>
    /// Creates the six DT-09 plants at their DT-08 dawn stock on the first tick after the opening dawn: only on the
    /// authored map, only while no plant exists and only once the opening refill day is applied. It mints no item and
    /// appends no event; otherwise the candidate comes back unchanged.
    /// </summary>
    internal static CampBundle SeedPlants(CampBundle candidate, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        CampResourcesState state = candidate.Camp.Resources;
        if (!AuthoredMap(camp: candidate.Camp) || !state.Plants.IsEmpty || state.PlantDay < 1)
        {
            return candidate;
        }

        ImmutableArray<CampPlant> plants = [.. definitions.Camp.Sites.Plants
                .OrderBy(keySelector: site => site.Id, comparer: StringComparer.Ordinal)
                .Where(predicate: site => definitions.Camp.Food.Plants.ContainsKey(key: site.Kind))
                .Select(selector: site => new CampPlant(id: site.Id,
                        food: definitions.Camp.Food.Plants[site.Kind].ItemId, x: site.XSubunits,
                        stock: definitions.Camp.Food.Plants[site.Kind].DawnStock))];
        return plants.IsEmpty ? candidate
                : candidate.WithCamp(camp: candidate.Camp.WithResources(resources: state.WithPlants(plants: plants)));
    }

    /// <summary>
    /// Applies one dawn's plant refill once: on the authored map and only for a day above PlantDay, every plant that
    /// names a DT-09 site is set to its kind's dawn stock, never adding to leftovers, and PlantDay becomes the day.
    /// Harvest rows stay. With no plants yet (the opening dawn) only PlantDay changes.
    /// </summary>
    internal static CampBundle RefillToLimit(CampBundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        CampResourcesState state = candidate.Camp.Resources;
        if (!AuthoredMap(camp: candidate.Camp) || day <= state.PlantDay)
        {
            return candidate;
        }

        ImmutableArray<CampPlant> plants = [.. state.Plants.Select(selector: plant => Limit(definitions: definitions,
                plantId: plant.Id) is { } limit
                ? new CampPlant(id: plant.Id, food: plant.Food, x: plant.X, stock: limit)
                : plant)];
        return candidate.WithCamp(camp: candidate.Camp.WithResources(resources: state.WithPlants(plants: plants)
                .WithPlantDay(plantDay: day)));
    }

    /// <summary>Gets the DT-08 dawn stock of the plant site's kind, or null for an unknown site or kind.</summary>
    internal static int? Limit(RunDefinitions definitions, string plantId)
    {
        return Site(definitions: definitions, plantId: plantId) is { } site
                && definitions.Camp.Food.Plants.TryGetValue(key: site.Kind, value: out PlantKind? kind)
                ? kind.DawnStock : null;
    }

    /// <summary>Is true when the plant is the site's plant: the site's ID and X and its kind's DT-08 food.</summary>
    internal static bool Grows(RunDefinitions definitions, CampPlant plant, PlantSite site)
    {
        return StringComparer.Ordinal.Equals(x: plant.Id, y: site.Id) && plant.X == site.XSubunits
                && definitions.Camp.Food.Plants.TryGetValue(key: site.Kind, value: out PlantKind? kind)
                && StringComparer.Ordinal.Equals(x: plant.Food, y: kind.ItemId);
    }

    /// <summary>
    /// Credits gathering work and collects plant food (AC-08). Work accrues only for a living, unleased, ordinary
    /// survivor whose activity is Gathering at Stage 1 on an existing plant within its inclusive interaction radius,
    /// over a passable route with no hostile at or within the danger range of the route or plant, and for an exterior
    /// plant only over the step's daylight segments. Each full per-item time collects one unit while stock remains
    /// and the unit fits the gatherer's carried storage; uncollected work stays as a Harvest row, and every other row
    /// is dropped. Stored progress counts at most one per-item time, so progress restored under a slower rate yields at
    /// most one collection (AC-44). It never touches world, population or combat, appends no event and never throws.
    /// </summary>
    internal static CampBundle AdvanceGathering(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        CampResourcesState state = candidate.Camp.Resources;
        if (!AuthoredMap(camp: candidate.Camp) || state.Plants.IsEmpty || interval.Now == interval.Previous)
        {
            return candidate;
        }

        var collection = new Collection(candidate: candidate, interval: interval);
        foreach (RunSurvivor survivor in candidate.Population.Ordinary())
        {
            collection.Work(survivor: survivor);
        }

        return collection.Finish();
    }

    /// <summary>One gathering pass over a step candidate: plants, harvests, activities and inventory.</summary>
    private sealed class Collection
    {
        internal Collection(CampBundle candidate, CampInterval interval)
        {
            _candidate = candidate;
            _definitions = interval.Definitions;
            _since = interval.Previous;
            _perItem = interval.Definitions.Camp.Food.GatherMillisecondsPerItem;
            _segments = RunCampClock.Segments(state: candidate.Camp.Clock, interval: interval);
            _plants = candidate.Camp.Resources.Plants.ToBuilder();
            _people = candidate.Camp.People;
            _inventory = candidate.Inventory;
        }

        /// <summary>Credits one survivor's work and collects every unit it completes.</summary>
        internal void Work(RunSurvivor survivor)
        {
            CampActivity? activity = _people.ActivityOf(survivorId: survivor.Id);
            int index = activity is { Kind: CampActivityKind.Gathering, Stage: 1, TargetId: { } target }
                    ? IndexOf(plantId: target) : -1;
            if (activity is null || index < 0 || survivor.IsDown(now: _since)
                    || _candidate.Population.Leased(survivorId: survivor.Id)
                    || Site(definitions: _definitions, plantId: _plants[index].Id) is not { } site)
            {
                return;
            }

            CampPlant plant = _plants[index];
            RunWorld world = _candidate.World;
            decimal x = RunCampSafety.ContactX(world: world, survivor: survivor);
            if (Math.Abs(value: x - plant.X) > site.InteractionRadiusSubunits
                    || !RunCampTerritory.Passable(world: world, fromX: x, toX: plant.X)
                    || !RunCampSafety.RouteClear(world: world, from: x, to: plant.X))
            {
                return;
            }

            bool interior = RunCampSafety.Interior(world: world, x: plant.X);
            decimal worked = _segments.Where(predicate: segment => interior || !segment.Night)
                    .Sum(selector: segment => (decimal)(segment.To - segment.From));
            CampHarvest? previous = _candidate.Camp.Resources.Harvests.FirstOrDefault(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivor.Id)
                            && StringComparer.Ordinal.Equals(x: row.PlantId, y: plant.Id));
            decimal restored = Math.Min(val1: previous?.WorkMilliseconds ?? 0, val2: _perItem);
            Collect(survivorId: survivor.Id, activity: activity, index: index, total: restored + worked);
        }

        /// <summary>Writes back plants, harvests, activities and inventory; unchanged when nothing changed.</summary>
        internal CampBundle Finish()
        {
            CampResourcesState state = _candidate.Camp.Resources;
            ImmutableArray<CampPlant> plants = _plants.ToImmutable();
            ImmutableArray<CampHarvest> harvests = [.. _harvests.OrderBy(keySelector: row => row.SurvivorId,
                    comparer: StringComparer.Ordinal)];
            bool same = plants.SequenceEqual(second: state.Plants) && harvests.SequenceEqual(second: state.Harvests);
            CampResourcesState resources = same ? state
                    : state.WithPlants(plants: plants).WithHarvests(harvests: harvests);
            RunCamp camp = _candidate.Camp.WithResources(resources: resources).WithPeople(people: _people);
            CampBundle result = ReferenceEquals(objA: camp, objB: _candidate.Camp) ? _candidate
                    : _candidate.WithCamp(camp: camp);
            return ReferenceEquals(objA: _inventory, objB: result.Inventory) ? result
                    : result.WithInventory(inventory: _inventory);
        }

        private readonly CampBundle _candidate;
        private readonly RunDefinitions _definitions;
        private readonly decimal _since;
        private readonly decimal _perItem;
        private readonly ImmutableArray<ClockSegment> _segments;
        private readonly ImmutableArray<CampPlant>.Builder _plants;
        private readonly List<CampHarvest> _harvests = [];
        private CampPeopleState _people;
        private RunInventory _inventory;

        private int IndexOf(string plantId)
        {
            for (int index = 0; index < _plants.Count; index++)
            {
                if (StringComparer.Ordinal.Equals(x: _plants[index].Id, y: plantId))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        /// Collects one unit per full per-item time while the plant has stock and the unit fits; an exhausted plant or
        /// a full carrier stops the work and discards the remainder, otherwise the remainder stays as a Harvest row.
        /// </summary>
        private void Collect(string survivorId, CampActivity activity, int index, decimal total)
        {
            ImmutableArray<long> cargo = activity.Cargo;
            bool stopped = false;
            while (total >= _perItem)
            {
                CampPlant plant = _plants[index];
                RunInventory? placed = plant.Stock > 0
                        ? Place(survivorId: survivorId, food: plant.Food, cargo: cargo) : null;
                if (placed is null)
                {
                    stopped = true;
                    break;
                }

                long? received = Received(before: _inventory, after: placed, survivorId: survivorId, food: plant.Food);
                _inventory = placed;
                cargo = received is not { } id || cargo.Contains(item: id) ? cargo : cargo.Add(item: id);
                _plants[index] = new CampPlant(id: plant.Id, food: plant.Food, x: plant.X,
                        stock: checked(plant.Stock - 1));
                total -= _perItem;
            }

            if (!stopped && total > 0)
            {
                _harvests.Add(item: new CampHarvest(survivorId: survivorId, plantId: _plants[index].Id,
                        workMilliseconds: total));
            }

            if (cargo != activity.Cargo)
            {
                _people = _people.WithActivity(activity: new CampActivity(survivorId: survivorId,
                        kind: activity.Kind, targetId: activity.TargetId, stage: activity.Stage,
                        reason: activity.Reason, cargo: cargo, decidedAt: activity.DecidedAt));
            }
        }

        /// <summary>
        /// Places one unit of the food in the survivor's carried storage, topping up only a cargo stack so a personal
        /// reserve of the same food never joins the cargo (AC-26, 07-29 1B-WR-01); null when it does not fit.
        /// </summary>
        private RunInventory? Place(string survivorId, string food, ImmutableArray<long> cargo)
        {
            try
            {
                return RunStash.PlaceNewCarried(inventory: _inventory, definitions: _definitions,
                        population: _candidate.Population, survivorId: survivorId, definitionId: food, quantity: 1,
                        topUp: cargo);
            }
            catch (OverflowException)
            {
                return null;
            }
        }

        /// <summary>
        /// Finds the item that received the unit: the newly minted item at the previous NextItemId, otherwise the
        /// survivor's carried stack of that food whose quantity rose.
        /// </summary>
        private static long? Received(RunInventory before, RunInventory after, string survivorId, string food)
        {
            if (after.NextItemId > before.NextItemId)
            {
                return before.NextItemId;
            }

            return after.CarriedBy(survivorId: survivorId).FirstOrDefault(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.DefinitionId, y: food)
                            && (before.Find(itemId: item.Id) is not { } old || old.Quantity < item.Quantity))?.Id;
        }
    }
}
