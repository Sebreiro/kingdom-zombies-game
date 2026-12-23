using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Says which zombie may strike which target in a step.</summary>
internal static class ContactSlots
{
    /// <summary>
    /// Gives each living zombie the target of its record when that target is in the reach of its hands, in ordinal ID
    /// order.
    /// </summary>
    internal static ImmutableArray<(string zombieId, string targetId)> Grant(RunPublication root)
    {
        return [.. root.Campaign.Zombies.Where(predicate: record => InReach(root: root, record: record))
                .Select(selector: record => (record.Id, record.TargetId ?? string.Empty))];
    }

    private static bool InReach(RunPublication root, ZombieRecord record)
    {
        RunSurvivor? zombie = Living(root: root, id: record.Id);
        if (zombie is null || RunCombat.MeleeReach(definitions: root.Definitions, inventory: root.Inventory,
                survivor: zombie) is not { } reach)
        {
            return false;
        }

        (decimal x, decimal y) place = RunCombat.Contact(world: root.World, survivor: zombie);
        if (Living(root: root, id: record.TargetId) is { } person)
        {
            (decimal x, decimal y) = RunCombat.Contact(world: root.World, survivor: person);
            return (x - place.x) * (x - place.x) + (y - place.y) * (y - place.y) <= reach * reach;
        }

        return record.TargetId is { } id && RunCampSites.DefenseOf(world: root.World, id: id) is { Living: true }
                defense && Math.Abs(value: NearThreats.Box(definitions: root.Definitions, defense: defense)
                        .FaceFrom(x: place.x) - place.x) <= reach;
    }

    private static RunSurvivor? Living(RunPublication root, string? id)
    {
        return root.Population.Survivors.FirstOrDefault(predicate: row => row.Health > 0
                && StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }
}
