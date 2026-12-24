using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Role essentials (owner 07-14, NPC-03): the essential groups a role derives from its DT-07 required items,
/// the groups a survivor carries no usable item for, and whether direct stash cells can supply them. Roles'
/// Waiting decision and 07-15's Equipment hook (through RunCampEquipment) read the same derivation; nothing
/// here publishes.
/// </summary>
internal static class RoleEssentials
{
    /// <summary>
    /// Derives the role's essential groups from its DT-07 required items in authored order: every required
    /// melee weapon (a combat weapon with a reach) joins one melee group, every required bow (a combat weapon
    /// without a reach) one ranged group, and every other item forms its own group; an unknown role has none.
    /// </summary>
    internal static ImmutableArray<ImmutableArray<string>> Essentials(RunDefinitions definitions, string role)
    {
        if (!definitions.Camp.Jobs.TryGetRole(id: role, role: out JobRole? found))
        {
            return [];
        }

        var groups = new List<List<string>>();
        List<string>? melee = null;
        List<string>? ranged = null;
        foreach (string id in found.RequiredItems)
        {
            if (!definitions.Combat.Weapons.TryGetValue(key: id, value: out AttackDefinition? attack))
            {
                groups.Add(item: [id]);
                continue;
            }

            List<string> group = attack.Reach is null ? ranged ??= Open(groups: groups) : melee ??= Open(
                    groups: groups);
            group.Add(item: id);
        }

        return [.. groups.Select(selector: group => group.ToImmutableArray())];
    }

    /// <summary>
    /// Lists the survivor's essential groups for which it carries no usable item (quantity at least 1 and a
    /// null or positive condition), wherever the item sits on it; moving one into a hand is 07-15's decision.
    /// </summary>
    internal static ImmutableArray<ImmutableArray<string>> Missing(RunInventory inventory,
            RunDefinitions definitions, RunSurvivor survivor)
    {
        ImmutableArray<ImmutableArray<string>> essentials = Essentials(definitions: definitions,
                role: survivor.Role);
        if (essentials.IsEmpty)
        {
            return [];
        }

        ImmutableArray<InventoryItem> carried = inventory.CarriedBy(survivorId: survivor.Id);
        return [.. essentials.Where(predicate: group => !carried.Any(predicate: item =>
                RunCombatRefill.Usable(item: item)
                        && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)))];
    }

    /// <summary>
    /// Is true when the survivor carries a usable item of every essential group of its job, so that it can do the
    /// work of the job. A job without essentials always can.
    /// </summary>
    internal static bool Equipped(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor)
    {
        return Missing(inventory: inventory, definitions: definitions, survivor: survivor).IsEmpty;
    }

    /// <summary>
    /// Is true when every missing group has a usable item in a direct stash cell (07-05's stash-stock rule), so
    /// 07-15's Equipment hook can acquire it; Roles then yields the decision.
    /// </summary>
    internal static bool Supplies(RunInventory inventory, ImmutableArray<ImmutableArray<string>> missing)
    {
        return missing.All(predicate: group => inventory.Items.Any(predicate: item =>
                item.Location is StashCell && RunCombatRefill.Usable(item: item)
                        && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)));
    }

    private static List<string> Open(List<List<string>> groups)
    {
        var group = new List<string>();
        groups.Add(item: group);
        return group;
    }
}
