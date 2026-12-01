using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>Daily wildlife admission, animal-owned meat, friendly-arrow hits and flight from camp characters.</summary>
internal static partial class RunCampResources
{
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
        return "carcass." + animalId;
    }

    /// <summary>
    /// Applies one dawn's wildlife batch once: zones in ordinal ID order, species in authored order, within the
    /// living cap counted from the animals alive now. Skipped additions are never retried that day, earlier animals
    /// stay, and each admitted animal owns its real meat from admission. A camp without the authored map, or a day
    /// already applied, is returned unchanged.
    /// </summary>
    internal static RunCamp.Bundle AdmitWildlife(RunCamp.Bundle candidate, int day, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        State state = candidate.Camp.Resources;
        if (!AuthoredMap(camp: candidate.Camp) || day <= state.WildlifeDay)
        {
            return candidate;
        }

        var admission = new Admission(candidate: candidate, definitions: definitions, day: day);
        int remaining = definitions.Camp.Opening.LivingWildlifeCap - state.Animals.Length;
        foreach (RunCampDefinitions.Zone zone in definitions.Camp.Sites.WildlifeZones.OrderBy(
                keySelector: zone => zone.Id, comparer: StringComparer.Ordinal))
        {
            foreach (RunCampDefinitions.SpeciesCount entry in definitions.Camp.Wildlife.Batch)
            {
                for (int ordinal = 1; ordinal <= entry.Count && remaining > 0; ordinal++)
                {
                    remaining -= admission.Admit(zone: zone, species: entry.Species, ordinal: ordinal) ? 1 : 0;
                }
            }
        }

        return admission.Finish();
    }

    /// <summary>Collects one dawn's admissions over a lazily created wildlife replay stream.</summary>
    private sealed class Admission
    {
        internal Admission(RunCamp.Bundle candidate, RunDefinitions definitions, int day)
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
        internal bool Admit(RunCampDefinitions.Zone zone, string species, int ordinal)
        {
            string id = AnimalId(zone: zone.Id, day: _day, species: species, ordinal: ordinal);
            string carcass = CarcassId(animalId: id);
            if (!RunCamp.ValidId(id: id) || !RunCamp.ValidId(id: carcass) || _ids.Contains(item: id)
                    || _candidate.World.OccupiesId(id: carcass)
                    || !_definitions.Camp.Wildlife.Prey.TryGetValue(key: species,
                            value: out RunCampDefinitions.Prey? prey)
                    || !_definitions.Items.TryGetValue(key: _definitions.Camp.Wildlife.MeatItemId,
                            value: out RunDefinitions.Item? meat))
            {
                return false;
            }

            try
            {
                _inventory = _inventory.MintStacks(definition: meat, quantity: prey.Meat,
                        location: new RunInventory.AnimalBody(animalId: id));
            }
            catch (OverflowException)
            {
                return false;
            }

            decimal x = Draw() is long value ? zone.CenterSubunits - (zone.WidthSubunits / 2)
                    + (value % (zone.WidthSubunits + 1)) : zone.CenterSubunits;
            _animals.Add(item: new Animal(id: id, species: species, zone: zone.Id, day: _day, x: x,
                    facing: zone.CenterSubunits < 0 ? 1 : -1, health: prey.Health));
            _ = _ids.Add(item: id);
            return true;
        }

        /// <summary>Writes back the animals, stream position and applied day with the minted inventory.</summary>
        internal RunCamp.Bundle Finish()
        {
            State state = _candidate.Camp.Resources;
            State admitted = state.WithAnimals(animals: _animals.ToImmutable(),
                    wildlifeDraw: _random?.DrawPosition ?? state.WildlifeDraw).WithWildlifeDay(wildlifeDay: _day);
            return _candidate.WithCamp(camp: _candidate.Camp.WithResources(resources: admitted))
                    .WithInventory(inventory: _inventory);
        }

        private readonly RunCamp.Bundle _candidate;
        private readonly RunDefinitions _definitions;
        private readonly int _day;
        private readonly ImmutableArray<Animal>.Builder _animals;
        private readonly HashSet<string> _ids;
        private RunInventory _inventory;
        private ReplayRandom? _random;

        /// <summary>Draws the next placement value, or null at the end of the bounded stream.</summary>
        private long? Draw()
        {
            State state = _candidate.Camp.Resources;
            _random ??= new ReplayRandom(seed: state.WildlifeSeed, runtimeContract: ReplayRandom.PinnedRuntimeContract,
                    drawPosition: state.WildlifeDraw);
            return _random.DrawPosition < ReplayRandom.MaxDrawPosition ? _random.Draw() : null;
        }
    }
}
