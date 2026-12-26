using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Says what a survivor can spare from its hands and its pack, and in which order it goes, when <see cref="PackRoom"/>
/// needs room. A survivor keeps one of each thing that it uses, and only the rest can go.
/// <para>
/// It never spares: what it wears; for each tool of its job the best usable one, and two weapons for a job that fights
/// hand to hand; its strongest usable weapon; the arrows of its job, or as many as the bell gives for a bow that is its
/// strongest weapon; armor in the pack that is better than what it wears; its food reserve; a bag that gives more room
/// than it takes; clothes or a bag with one of these things inside. The goods on its record are not asked here, they go
/// to the stash anyway.
/// </para>
/// <para>
/// That holds for room in the pack. A hand that the goods of the job need gets free from everything but the tool of the
/// job: <see cref="Held"/> lists what is in it.
/// </para>
/// <para>
/// The stash gives a survivor only two things back into the pack: food up to the reserve and arrows up to the number of
/// its job (<see cref="RunCampSupplies.TopUp"/>). Both are kept here up to the same numbers, so nothing that went to
/// the stash comes back and has to go again.
/// </para>
/// </summary>
internal static class PackSpares
{
    /// <summary>
    /// Gives three lists of item ids, each in ascending order, in the order in which they go: goods that serve nobody
    /// in a pack (money, wood, scraps, spare clothes, broken things), then spare gear (weapons, tools, arrows and armor
    /// beyond what the survivor uses), then food above the reserve. An item lies in one list at most. Clothes or a bag
    /// with something inside are spare when all of that is spare or goes with the record; they lie in the list of the
    /// thing inside that goes last, so everything inside goes before them or with them.
    /// </summary>
    internal static ImmutableArray<ImmutableArray<long>> Of(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        InventoryItem[] carried = [.. inventory.CarriedBy(survivorId: survivor.Id).Where(predicate: item =>
                inventory.PathTo(itemId: item.Id) is { } path
                        && !path.Items.Any(predicate: step => cargo.Contains(item: step.Id)))];
        HashSet<long> kept = [.. Armed(definitions: definitions, survivor: survivor, carried: carried),
            .. Armor(definitions: definitions, carried: carried), .. Food(definitions: definitions, carried: carried)];
        var ranks = new Dictionary<long, int>();
        foreach (InventoryItem item in carried.OrderByDescending(keySelector: item => StoreCarry.Depth(
                inventory: inventory, itemId: item.Id)))
        {
            long[] inside = [.. inventory.Items.Where(predicate: other => other.Location is ContainerCell cell
                    && cell.ContainerId == item.Id && !cargo.Contains(item: other.Id))
                    .Select(selector: other => other.Id)];
            if (!kept.Contains(item: item.Id) && !Roomy(definitions: definitions, item: item)
                    && (item.Location is ContainerCell || RunCombatRefill.InHand(item: item))
                    && inside.All(predicate: ranks.ContainsKey))
            {
                ranks.Add(key: item.Id, value: inside.Select(selector: id => ranks[id]).Append(element: Rank(
                        definitions: definitions, item: item)).Max());
            }
        }

        return [.. Enumerable.Range(start: 0, count: 3).Select(selector: rank => ranks.Where(predicate: row =>
                row.Value == rank).Select(selector: row => row.Key).Order().ToImmutableArray())];
    }

    /// <summary>
    /// Lists what the hands hold beside the usable tools of the job and the goods of the record, the least useful in a
    /// fight first: arrows and other things, then the weapon with less damage, ties by id.
    /// </summary>
    internal static ImmutableArray<long> Held(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo)
    {
        ImmutableArray<ImmutableArray<string>> tools = RoleEssentials.Essentials(definitions: definitions,
                role: survivor.Role);
        return [.. RunCombatRefill.Hands.Select(selector: hand => inventory.Equipped(survivorId: survivor.Id,
                slot: hand)).OfType<InventoryItem>().Where(predicate: item => !cargo.Contains(item: item.Id)
                        && !(RunCombatRefill.Usable(item: item) && tools.Any(predicate: group => group.Contains(
                                item: item.DefinitionId, equalityComparer: StringComparer.Ordinal))))
                .OrderBy(keySelector: item => Damage(definitions: definitions, item: item))
                .ThenBy(keySelector: item => item.Id).Select(selector: item => item.Id)];
    }

    /// <summary>Gets the place of a spare item in the order: 0 goods, 1 gear, 2 food.</summary>
    private static int Rank(RunDefinitions definitions, InventoryItem item)
    {
        if (definitions.Food.ContainsKey(key: item.DefinitionId))
        {
            return 2;
        }

        return RunCombatRefill.Usable(item: item) && (RunCombatRefill.IsArrow(item: item)
                || definitions.Combat.Weapons.ContainsKey(key: item.DefinitionId)
                || definitions.Combat.ArmorByItem.ContainsKey(key: item.DefinitionId)) ? 1 : 0;
    }

    /// <summary>
    /// Lists the tools of the job, the strongest weapon and the arrows. A bow counts as a weapon only with an arrow. A
    /// job that fights hand to hand holds a weapon in each hand, so it keeps two.
    /// </summary>
    private static List<long> Armed(RunDefinitions definitions, RunSurvivor survivor, InventoryItem[] carried)
    {
        InventoryItem[] ready = [.. carried.Where(predicate: RunCombatRefill.Usable)
                .OrderByDescending(keySelector: item => Damage(definitions: definitions, item: item))
                .ThenByDescending(keySelector: RunCombatRefill.InHand)
                .ThenByDescending(keySelector: item => item.Condition ?? decimal.MaxValue)
                .ThenByDescending(keySelector: item => item.Quantity).ThenBy(keySelector: item => item.Id)];
        InventoryItem[] arrows = [.. ready.Where(predicate: RunCombatRefill.IsArrow)];
        InventoryItem? weapon = ready.FirstOrDefault(predicate: item => definitions.Combat.Weapons.ContainsKey(
                key: item.DefinitionId) && (arrows.Length > 0 || !RunCombatRefill.IsBow(item: item)));
        int count = RunCampSupplies.MeleeRole(definitions: definitions, role: survivor.Role) ? 2 : 1;
        List<long> kept = [.. RoleEssentials.Essentials(definitions: definitions, role: survivor.Role)
                .SelectMany(selector: group => ready.Where(predicate: item => !RunCombatRefill.IsArrow(item: item)
                        && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal))
                        .Take(count: count)).Select(selector: item => item.Id)];
        if (weapon is not null)
        {
            kept.Add(item: weapon.Id);
        }

        int needed = RunCampSupplies.BowRole(definitions: definitions, role: survivor.Role)
                ? RunCampSupplies.ArrowTarget(definitions: definitions, role: survivor.Role)
                : weapon is not null && RunCombatRefill.IsBow(item: weapon)
                        ? definitions.Camp.Buildings.Alarm.BorrowedArrows : 0;
        kept.AddRange(collection: Stacks(ordered: arrows, needed: needed));
        return kept;
    }

    /// <summary>
    /// Lists the best usable armor of each slot, worn or in the pack. So a piece in the pack is spare only when the
    /// survivor has one that protects at least as well.
    /// </summary>
    private static IEnumerable<long> Armor(RunDefinitions definitions, InventoryItem[] carried)
    {
        return carried.Where(predicate: item => RunCombatRefill.Usable(item: item)
                && definitions.Combat.ArmorByItem.ContainsKey(key: item.DefinitionId))
                .GroupBy(keySelector: item => definitions.Items[item.DefinitionId].Slot,
                        comparer: StringComparer.Ordinal)
                .Select(selector: slot => slot.OrderByDescending(keySelector: item =>
                        definitions.Combat.ArmorByItem[item.DefinitionId].Reduction)
                        .ThenByDescending(keySelector: item => item.Location is Equipment)
                        .ThenByDescending(keySelector: item => item.Condition ?? 0)
                        .ThenBy(keySelector: item => item.Id).First().Id);
    }

    /// <summary>Lists the food reserve: the largest stacks, up to the number of items that a survivor keeps.</summary>
    private static List<long> Food(RunDefinitions definitions, InventoryItem[] carried)
    {
        return Stacks(ordered: carried.Where(predicate: item => definitions.Food.ContainsKey(key: item.DefinitionId))
                .OrderByDescending(keySelector: item => item.Quantity).ThenBy(keySelector: item => item.Id),
                needed: definitions.Camp.Food.NpcReserveItems);
    }

    /// <summary>Lists whole stacks in the given order until they hold the needed number of items.</summary>
    private static List<long> Stacks(IEnumerable<InventoryItem> ordered, int needed)
    {
        var kept = new List<long>();
        foreach (InventoryItem item in ordered)
        {
            if (needed <= 0)
            {
                break;
            }

            kept.Add(item: item.Id);
            needed -= item.Quantity;
        }

        return kept;
    }

    /// <summary>Is true for a bag that gives more cells than it takes, so it makes room where it is.</summary>
    private static bool Roomy(RunDefinitions definitions, InventoryItem item)
    {
        GridSize taken = definitions.Items[item.DefinitionId].Footprint;
        return item.StorageGrid is { } given && given.Width * given.Height > taken.Width * taken.Height;
    }

    private static decimal Damage(RunDefinitions definitions, InventoryItem item)
    {
        return definitions.Combat.Weapons.TryGetValue(key: item.DefinitionId, value: out AttackDefinition? attack)
                ? attack.Damage : 0;
    }
}
