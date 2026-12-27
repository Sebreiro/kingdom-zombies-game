using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Resources;

/// <summary>Daily wildlife admission, animal-owned meat, friendly-arrow hits and flight from camp characters.</summary>
internal static class CampWildlifeResources
{
    /// <summary>Half the width of a rabbit's arrow box: the drawn body is 0.4 u wide (specification 17.3).</summary>
    internal const long RabbitHalfWidthSubunits = 200;

    /// <summary>The height of a rabbit's arrow box above its ground contact: 0.4 u (specification 17.3).</summary>
    internal const long RabbitHeightSubunits = 400;

    /// <summary>Half the width of a deer's arrow box: the drawn body is 2 u long (specification 17.3).</summary>
    internal const long DeerHalfWidthSubunits = 1000;

    /// <summary>
    /// The height of a deer's arrow box above its ground contact: 1.5 u, its shoulder, below the 1.6 u character
    /// release height so a level shot flies over it (specification 17.3).
    /// </summary>
    internal const long DeerHeightSubunits = 1500;

    /// <summary>Gets whether the camp holds the authored DT-09 map; only such a camp admits wildlife.</summary>
    internal static bool AuthoredMap(RunCamp camp)
    {
        return !camp.Territory.Portals.IsDefaultOrEmpty;
    }

    /// <summary>Builds the stable animal identity <c>{zone}.d{day}.{species}.{ordinal}</c>.</summary>
    internal static string AnimalId(string zone, int day, string species, int ordinal)
    {
        return zone + ".d" + day.ToString(provider: CultureInfo.InvariantCulture) + "." + species + "."
                + ordinal.ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Builds the ground pile identity that receives a dead animal's own items.</summary>
    internal static string CarcassId(string animalId)
    {
        return CarcassPrefix + animalId;
    }

    /// <summary>Gets whether a pile is where an animal died.</summary>
    internal static bool IsCarcass(string pileId)
    {
        return pileId.StartsWith(value: CarcassPrefix, comparisonType: StringComparison.Ordinal);
    }

    /// <summary>
    /// Applies one dawn's wildlife batch once: zones in ordinal ID order, species in authored order, within the
    /// living cap counted from the animals alive now. Skipped additions are never retried that day, earlier animals
    /// stay, and each admitted animal owns its real meat from admission. A camp without the authored map, or a day
    /// already applied, is returned unchanged.
    /// </summary>
    internal static CampBundle AdmitWildlife(CampBundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        CampResourcesState state = candidate.Camp.Resources;
        if (!AuthoredMap(camp: candidate.Camp) || day <= state.WildlifeDay)
        {
            return candidate;
        }

        var admission = new Admission(candidate: candidate, definitions: definitions, day: day);
        int remaining = definitions.Camp.Opening.LivingWildlifeCap - state.Animals.Length;
        foreach (WildlifeZone zone in definitions.Camp.Sites.WildlifeZones.OrderBy(
                keySelector: zone => zone.Id, comparer: StringComparer.Ordinal))
        {
            foreach (SpeciesCount entry in definitions.Camp.Wildlife.Batch)
            {
                for (int ordinal = 1; ordinal <= entry.Count && remaining > 0; ordinal++)
                {
                    remaining -= admission.Admit(zone: zone, species: entry.Species, ordinal: ordinal) ? 1 : 0;
                }
            }
        }

        return admission.Finish();
    }

    /// <summary>
    /// Returns a species' arrow contact box size, sized from the drawn animal (specification 17.3). Content loading
    /// (CampWorldReader.ReadPrey) admits only the rabbit and deer prey, so another species never reaches here; one
    /// that does fails closed with WILDLIFE_SPECIES.
    /// </summary>
    internal static (long HalfWidth, long Height) BoxSize(string species)
    {
        return species switch
        {
            "rabbit" => (RabbitHalfWidthSubunits, RabbitHeightSubunits),
            "deer" => (DeerHalfWidthSubunits, DeerHeightSubunits),
            _ => throw new InvalidOperationException(message: "WILDLIFE_SPECIES " + species),
        };
    }

    /// <summary>
    /// Returns an animal's arrow contact box: its species' drawn size (specification 17.3), centred on its X and
    /// rising from the ground line. Animal X is world x, the axis of every DT-09 row, bounded by the DT-09 map edges at
    /// ±TravelLimitSubunits (07-29 1B-IN-04, C-07).
    /// </summary>
    internal static (decimal left, decimal bottom, decimal right, decimal top) Box(RunWorld world, CampAnimal animal)
    {
        (long halfWidth, long height) = BoxSize(species: animal.Species);
        decimal x = animal.X;
        decimal ground = world.Origin.Y + world.GroundContactSubunits;
        return (x - halfWidth, ground, x + halfWidth, ground + height);
    }

    /// <summary>
    /// Applies this step's wildlife arrow impacts once, only over a non-empty interval (a zero-length step keeps the
    /// previous step's impacts), then moves animals away from camp characters. It never touches population or combat
    /// and changes the world only to add a carcass pile; an unchanged camp keeps its instance.
    /// </summary>
    internal static CampBundle AdvanceWildlife(CampBundle candidate, CampInterval interval)
    {
        bool hit = candidate.Combat.Impacts.Any(predicate: impact => impact.Kind == ProjectileKind.Wildlife);
        if (candidate.Camp.Resources.Animals.IsEmpty && !hit)
        {
            return candidate;
        }

        CampBundle result = hit && interval.Now > interval.Previous ? ApplyWildlifeHits(candidate: candidate)
                : candidate;
        return MoveWildlife(candidate: result, interval: interval);
    }

    private const string CarcassPrefix = "carcass.";

    /// <summary>
    /// Lowers each struck animal's health by its impacts in (At, ArrowId) order; an animal at 0 leaves the
    /// collection and its own items move unchanged to the pile <c>carcass.{id}</c> at its ground contact.
    /// </summary>
    private static CampBundle ApplyWildlifeHits(CampBundle candidate)
    {
        CampResourcesState state = candidate.Camp.Resources;
        var health = state.Animals.ToDictionary(keySelector: animal => animal.Id, elementSelector: animal =>
                animal.Health, comparer: StringComparer.Ordinal);
        foreach (ProjectileImpact impact in candidate.Combat.Impacts.Where(predicate: impact =>
                impact.Kind == ProjectileKind.Wildlife).OrderBy(keySelector: impact => impact.At)
                .ThenBy(keySelector: impact => impact.ArrowId))
        {
            if (health.TryGetValue(key: impact.TargetId, value: out decimal current) && current > 0)
            {
                health[impact.TargetId] = Math.Max(val1: 0, val2: current - impact.Damage);
            }
        }

        if (state.Animals.All(predicate: animal => health[animal.Id] == animal.Health))
        {
            return candidate;
        }

        RunWorld world = candidate.World;
        RunInventory inventory = candidate.Inventory;
        ImmutableArray<CampAnimal>.Builder living = ImmutableArray.CreateBuilder<CampAnimal>();
        foreach (CampAnimal animal in state.Animals)
        {
            decimal left = health[animal.Id];
            if (left > 0)
            {
                living.Add(item: Moved(animal: animal, x: animal.X, facing: animal.Facing, health: left));
                continue;
            }

            (world, inventory) = Carcass(world: world, inventory: inventory, animal: animal);
        }

        return new CampBundle(camp: candidate.Camp.WithResources(resources: state.WithAnimals(
                animals: living.ToImmutable(), wildlifeDraw: state.WildlifeDraw)), population: candidate.Population,
                inventory: inventory, world: world, combat: candidate.Combat);
    }

    /// <summary>Moves a dead animal's own items to its carcass pile, adding the anchor when the ID is free.</summary>
    private static (RunWorld world, RunInventory inventory) Carcass(RunWorld world, RunInventory inventory,
            CampAnimal animal)
    {
        string id = CarcassId(animalId: animal.Id);
        RunInventory moved = inventory.MoveAnimalRemains(animalId: animal.Id, pileId: id);
        if (ReferenceEquals(objA: moved, objB: inventory))
        {
            return (world, inventory);
        }

        var contact = new WorldPoint(x: decimal.ToInt64(d: decimal.Truncate(d: animal.X)),
                y: world.Origin.Y + world.GroundContactSubunits);
        RunWorld placed = world.OccupiesId(id: id) ? world : world.WithAnchors(anchors: world.Anchors.Add(
                item: new WorldAnchor(id: id, contact: contact, kind: WorldAccess.Pile)));
        return (placed, moved);
    }

    /// <summary>
    /// Moves each animal away from the nearest living non-hostile camp character at or within the danger distance,
    /// at its species speed over the part of the interval after its admission dawn, until one subunit past
    /// detection and never beyond the travel limit. Portal barriers are ignored.
    /// </summary>
    private static CampBundle MoveWildlife(CampBundle candidate, CampInterval interval)
    {
        CampResourcesState state = candidate.Camp.Resources;
        if (state.Animals.IsEmpty || interval.Now <= interval.Previous)
        {
            return candidate;
        }

        RunSurvivor[] characters = [.. candidate.Population.Survivors.Where(predicate: survivor =>
                survivor.Health > 0 && !survivor.Hostile).OrderBy(keySelector: survivor => survivor.Id,
                        comparer: StringComparer.Ordinal)];
        ImmutableArray<ClockSegment> segments = RunCampClock.Segments(state: candidate.Camp.Clock,
                interval: interval);
        ImmutableArray<CampAnimal> animals = [.. state.Animals.Select(selector: animal => Flee(animal: animal,
                world: candidate.World, characters: characters, segments: segments, interval: interval))];
        return animals.SequenceEqual(second: state.Animals) ? candidate : candidate.WithCamp(
                camp: candidate.Camp.WithResources(resources: state.WithAnimals(animals: animals,
                        wildlifeDraw: state.WildlifeDraw)));
    }

    private static CampAnimal Flee(CampAnimal animal, RunWorld world, RunSurvivor[] characters,
            ImmutableArray<ClockSegment> segments, CampInterval interval)
    {
        WildlifeSettings wildlife = interval.Definitions.Camp.Wildlife;
        RunSurvivor? nearest = null;
        decimal distance = 0;
        foreach (RunSurvivor character in characters)
        {
            decimal gap = Math.Abs(value: animal.X - RunCampSafety.ContactX(world: world, survivor: character));
            if (nearest is null || gap < distance)
            {
                nearest = character;
                distance = gap;
            }
        }

        if (nearest is null || distance > wildlife.DangerDistanceSubunits
                || !wildlife.Prey.TryGetValue(key: animal.Species, value: out Prey? prey))
        {
            return animal;
        }

        int direction = Math.Sign(value: animal.X - RunCampSafety.ContactX(world: world, survivor: nearest)) is var sign
                and not 0 ? sign
                : animal.Facing;
        long start = segments.FirstOrDefault(predicate: segment => segment.Day == animal.Day)?.From
                ?? interval.Previous;
        decimal move = Math.Min(val1: prey.FleeSpeedUnitsPerSecond * (interval.Now - start),
                val2: wildlife.DangerDistanceSubunits + 1 - distance);
        decimal x = Math.Clamp(value: animal.X + (direction * Math.Max(val1: 0, val2: move)),
                min: -RunWorld.TravelLimitSubunits, max: RunWorld.TravelLimitSubunits);
        return x == animal.X ? animal : Moved(animal: animal, x: x, facing: direction, health: animal.Health);
    }

    private static CampAnimal Moved(CampAnimal animal, decimal x, int facing, decimal health)
    {
        return new CampAnimal(id: animal.Id, species: animal.Species, zone: animal.Zone, day: animal.Day, x: x,
                facing: facing, health: health);
    }

    /// <summary>Collects one dawn's admissions over a lazily created wildlife replay stream.</summary>
    private sealed class Admission
    {
        internal Admission(CampBundle candidate, RunDefinitions definitions, int day)
        {
            _candidate = candidate;
            _definitions = definitions;
            _day = day;
            _animals = candidate.Camp.Resources.Animals.ToBuilder();
            _ids = new HashSet<string>(collection: _animals.Select(selector: animal => animal.Id),
                    comparer: StringComparer.Ordinal);
            _inventory = candidate.Inventory;
        }

        /// <summary>Admits one addition, or skips it without a draw when its identity or meat cannot exist.</summary>
        internal bool Admit(WildlifeZone zone, string species, int ordinal)
        {
            string id = AnimalId(zone: zone.Id, day: _day, species: species, ordinal: ordinal);
            string carcass = CarcassId(animalId: id);
            if (!RunCamp.ValidId(id: id) || !RunCamp.ValidId(id: carcass) || _ids.Contains(item: id)
                    || _candidate.World.OccupiesId(id: carcass)
                    || !_definitions.Camp.Wildlife.Prey.TryGetValue(key: species,
                            value: out Prey? prey)
                    || !_definitions.Items.TryGetValue(key: _definitions.Camp.Wildlife.MeatItemId,
                            value: out ItemDefinition? meat))
            {
                return false;
            }

            try
            {
                _inventory = _inventory.MintStacks(definition: meat, quantity: prey.Meat,
                        location: new AnimalBody(animalId: id));
            }
            catch (OverflowException)
            {
                return false;
            }

            decimal x = Draw() is long value ? zone.CenterSubunits - (zone.WidthSubunits / 2)
                    + (value % (zone.WidthSubunits + 1)) : zone.CenterSubunits;
            _animals.Add(item: new CampAnimal(id: id, species: species, zone: zone.Id, day: _day, x: x,
                    facing: zone.CenterSubunits < 0 ? 1 : -1, health: prey.Health));
            _ = _ids.Add(item: id);
            return true;
        }

        /// <summary>Writes back the animals, stream position and applied day with the minted inventory.</summary>
        internal CampBundle Finish()
        {
            CampResourcesState state = _candidate.Camp.Resources;
            CampResourcesState admitted = state.WithAnimals(animals: _animals.ToImmutable(),
                    wildlifeDraw: _random?.DrawPosition ?? state.WildlifeDraw).WithWildlifeDay(wildlifeDay: _day);
            return _candidate.WithCamp(camp: _candidate.Camp.WithResources(resources: admitted))
                    .WithInventory(inventory: _inventory);
        }

        private readonly CampBundle _candidate;
        private readonly RunDefinitions _definitions;
        private readonly int _day;
        private readonly ImmutableArray<CampAnimal>.Builder _animals;
        private readonly HashSet<string> _ids;
        private RunInventory _inventory;
        private ReplayRandom? _random;

        /// <summary>Draws the next placement value, or null at the end of the bounded stream.</summary>
        private long? Draw()
        {
            CampResourcesState state = _candidate.Camp.Resources;
            _random ??= new ReplayRandom(seed: state.WildlifeSeed, runtimeContract: ReplayRandom.PinnedRuntimeContract,
                    drawPosition: state.WildlifeDraw);
            return _random.DrawPosition < ReplayRandom.MaxDrawPosition ? _random.Draw() : null;
        }
    }
}
