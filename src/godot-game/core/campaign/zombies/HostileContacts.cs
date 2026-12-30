using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Keeps the contact points of hostiles in the world at their bodies.</summary>
internal static class HostileContacts
{
    /// <summary>
    /// Runs in each step after the movement and before the camp tick, so camp rules see the hostiles where they stand
    /// now. A contact without a living hostile body stays as it is. When every contact is right, the same candidate
    /// comes back.
    /// </summary>
    internal static CampBundle Follow(CampBundle candidate)
    {
        RunWorld world = candidate.World;
        if (world.Hostiles.IsEmpty)
        {
            return candidate;
        }

        var bodies = candidate.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0)
                .ToDictionary(keySelector: row => row.Id, comparer: StringComparer.Ordinal);
        ImmutableArray<WorldHostile>.Builder? moved = null;
        for (int index = 0; index < world.Hostiles.Length; index++)
        {
            WorldHostile hostile = world.Hostiles[index];
            if (!bodies.TryGetValue(key: hostile.Id, value: out RunSurvivor? body))
            {
                continue;
            }

            WorldPoint contact = world.ActorContact(survivor: body);
            if (contact != hostile.Contact)
            {
                moved ??= world.Hostiles.ToBuilder();
                moved[index] = new WorldHostile(id: hostile.Id, contact: contact);
            }
        }

        return moved is null ? candidate : new CampBundle(camp: candidate.Camp, population: candidate.Population,
                inventory: candidate.Inventory, world: world.WithHostiles(hostiles: moved.ToImmutable()),
                combat: candidate.Combat);
    }

    /// <summary>
    /// Moves the contact of one hostile body that changed its place within a step. The same world comes back for
    /// everybody else and for a body that kept its place.
    /// </summary>
    internal static RunWorld Follow(RunWorld world, RunSurvivor before, RunSurvivor after)
    {
        if (!after.Hostile || before.PositionSubunitsExact == after.PositionSubunitsExact)
        {
            return world;
        }

        for (int index = 0; index < world.Hostiles.Length; index++)
        {
            if (StringComparer.Ordinal.Equals(x: world.Hostiles[index].Id, y: after.Id))
            {
                return world.WithHostiles(hostiles: world.Hostiles.SetItem(index: index, item: new WorldHostile(
                        id: after.Id, contact: world.ActorContact(survivor: after))));
            }
        }

        return world;
    }
}
