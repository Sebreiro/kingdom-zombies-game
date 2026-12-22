using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Campaign.Loadout;

/// <summary>
/// Makes the real belongings of one zombie from the DT-13 table and its random stream. The result depends on nothing
/// else, and no other place creates belongings: a death only moves these items.
/// </summary>
internal static class ZombieBelongings
{
    /// <summary>
    /// Gets the items of a new zombie with the local IDs 1, 2, 3 and so on. A cell names the local ID of its
    /// container; <see cref="InventoryBatch.Insert"/> gives the real IDs.
    /// </summary>
    internal static ImmutableArray<InventoryItem> Generate(RunDefinitions definitions, string archetypeId,
            string quality, ReplayRandom random, string zombieId)
    {
        QualitySettings row = QualityOf(loot: definitions.Campaign.Loot, quality: quality);
        return Build(definitions: definitions, archetypeId: archetypeId, quality: row, rolls: LoadoutRolls.Draw(
                definitions: definitions, quality: row, random: random), zombieId: zombieId);
    }

    /// <summary>Makes the items from rolled numbers: first everything the zombie must have, then the rest.</summary>
    internal static ImmutableArray<InventoryItem> Build(RunDefinitions definitions, string archetypeId,
            QualitySettings quality, LoadoutRolls rolls, string zombieId)
    {
        var outfit = new Outfit(zombieId: zombieId);
        AddMandatory(outfit: outfit, definitions: definitions, archetypeId: archetypeId, quality: quality,
                rolls: rolls);
        return outfit.Items;
    }

    private const string WeaponHand = "right-hand";
    private const string OtherHand = "left-hand";

    /// <summary>
    /// A restored wave can name a quality that the present table no longer has. Then the closest earlier quality in
    /// ID order counts, or the first one.
    /// </summary>
    private static QualitySettings QualityOf(ZombieLootSettings loot, string quality)
    {
        if (loot.Qualities.TryGetValue(key: quality, value: out QualitySettings? row))
        {
            return row;
        }

        QualitySettings[] rows = [.. loot.Qualities.Values.OrderBy(keySelector: item => item.Id,
                comparer: StringComparer.Ordinal)];
        return rows.LastOrDefault(predicate: item => StringComparer.Ordinal.Compare(x: item.Id, y: quality) < 0)
                ?? rows[0];
    }

    /// <summary>
    /// Adds trousers, money, the guarantee of the archetype, the weapon and its arrows. The table loads only when all
    /// of them fit, so a missing place is a fault of the program.
    /// </summary>
    private static void AddMandatory(Outfit outfit, RunDefinitions definitions, string archetypeId,
            QualitySettings quality, LoadoutRolls rolls)
    {
        ZombieLootSettings loot = definitions.Campaign.Loot;
        ImmutableDictionary<string, ItemDefinition> items = definitions.Items;
        bool archer = archetypeId is "archer";
        Demand(placed: outfit.Wear(item: items[loot.TrousersItem]), archetypeId: archetypeId, id: loot.TrousersItem);
        Demand(placed: outfit.StoreStacks(item: items[loot.MoneyItem], quantity: rolls[RollKind.Money]),
                archetypeId: archetypeId, id: loot.MoneyItem);
        if (archetypeId is "armored")
        {
            string armor = ArmorOf(loot: loot, plated: rolls[RollKind.BodyArmorPlated] < quality.PlatedSharePercent);
            Demand(placed: outfit.Wear(item: items[armor], percent: rolls[RollKind.BodyArmorCondition]),
                    archetypeId: archetypeId, id: armor);
        }

        string weapon = archer ? loot.BowItem
                : loot.WeaponPool[quality.WeaponWeights.Pick(roll: rolls[RollKind.Weapon])];
        if (!definitions.Combat.Weapons.TryGetValue(key: weapon, value: out AttackDefinition? attack))
        {
            return;
        }

        Demand(placed: outfit.Hold(hand: WeaponHand, item: items[weapon], percent: rolls[RollKind.WeaponCondition]),
                archetypeId: archetypeId, id: weapon);
        if (attack.Reach is null)
        {
            int arrows = rolls[archer ? RollKind.ArcherArrows : RollKind.BowArrows];
            int held = Math.Min(val1: arrows, val2: loot.HandArrows);
            ItemDefinition arrow = items[loot.ArrowsItem];
            Demand(placed: outfit.Hold(hand: OtherHand, item: arrow, quantity: held)
                    && outfit.StoreStacks(item: arrow, quantity: arrows - held), archetypeId: archetypeId,
                    id: arrow.Id);
        }
    }

    private static string ArmorOf(ZombieLootSettings loot, bool plated)
    {
        return loot.ArmorPool[plated ? 1 : 0];
    }

    private static void Demand(bool placed, string archetypeId, string id)
    {
        if (!placed)
        {
            throw new InvalidDataException(message: "RUN_LOADOUT_GUARANTEE " + archetypeId + " " + id);
        }
    }

    /// <summary>Collects the items of one zombie and knows its taken slots and cells.</summary>
    private sealed class Outfit
    {
        internal Outfit(string zombieId)
        {
            _zombieId = zombieId;
        }

        internal ImmutableArray<InventoryItem> Items => _items.ToImmutable();

        /// <summary>Puts the item into its own slot; false when something is there.</summary>
        internal bool Wear(ItemDefinition item, int percent = WeightTable.Total)
        {
            return item.Slot is { } slot && Hold(hand: slot, item: item, percent: percent);
        }

        internal bool Hold(string hand, ItemDefinition item, int quantity = 1, int percent = WeightTable.Total)
        {
            if (!_slots.Add(item: hand))
            {
                return false;
            }

            Add(item: item, quantity: quantity, percent: percent, location: new Equipment(survivorId: _zombieId,
                    slot: hand));
            return true;
        }

        /// <summary>Puts the item into the first free cell of the containers; false when none is free.</summary>
        internal bool Store(ItemDefinition item, int quantity = 1, int percent = WeightTable.Total)
        {
            GridCell? cell = _containers.Select(selector: container => InventoryCellSearch.FindCell(
                    bounds: container.grid, occupied: _cells, definition: item, cellAt: (x, y, rotated) =>
                            RunItemTransfer.Container(definition: item, containerId: container.id, x: x, y: y,
                                    rotated: rotated))).FirstOrDefault(predicate: found => found is not null);
            if (cell is null)
            {
                return false;
            }

            _cells.Add(item: cell);
            Add(item: item, quantity: quantity, percent: percent, location: cell);
            return true;
        }

        /// <summary>Stores any amount as full stacks and a rest.</summary>
        internal bool StoreStacks(ItemDefinition item, int quantity)
        {
            for (int left = quantity; left > 0; left -= item.MaxStack)
            {
                if (!Store(item: item, quantity: Math.Min(val1: left, val2: item.MaxStack)))
                {
                    return false;
                }
            }

            return true;
        }

        private readonly string _zombieId;
        private readonly ImmutableArray<InventoryItem>.Builder _items = ImmutableArray.CreateBuilder<InventoryItem>();
        private readonly HashSet<string> _slots = new(comparer: StringComparer.Ordinal);
        private readonly List<GridCell> _cells = [];
        private readonly List<(long id, GridSize grid)> _containers = [];

        private void Add(ItemDefinition item, int quantity, int percent, InventoryLocation location)
        {
            long id = _items.Count + 1;
            _items.Add(item: new InventoryItem(id: id, definitionId: item.Id, quantity: quantity,
                    condition: item.MaximumCondition * percent / WeightTable.Total, location: location,
                    storageGrid: item.Storage));
            if (item.Storage is { } grid)
            {
                _containers.Add(item: (id, grid));
            }
        }
    }
}
