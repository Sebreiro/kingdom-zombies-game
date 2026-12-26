using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Adds the belongings of many new owners with one check. New owners share no slot and no container with an older
/// item, so the check reads only the new items, and its cost does not grow with the items that lie in the world.
/// </summary>
internal static class InventoryBatch
{
    /// <summary>
    /// Is true while the inventory has numbers for every batch that one step can add. Only a changed save has used them
    /// up.
    /// </summary>
    internal static bool HasNumbers(RunInventory inventory)
    {
        return inventory.NextItemId < long.MaxValue - int.MaxValue;
    }

    /// <summary>
    /// Adds one lot for each new owner. The items of a lot have the local IDs 1, 2, 3 and so on, and a cell names the
    /// local ID of its container. The real IDs follow from <see cref="RunInventory.NextItemId"/> in the order of the
    /// lots. The population must already hold the owners.
    /// </summary>
    internal static RunInventory Insert(RunInventory inventory, IReadOnlyList<ImmutableArray<InventoryItem>> lots,
            RunDefinitions definitions, RunPopulation population)
    {
        if (lots.Count == 0)
        {
            return inventory;
        }

        var owners = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<InventoryItem>.Builder rows = ImmutableArray.CreateBuilder<InventoryItem>();
        foreach (ImmutableArray<InventoryItem> lot in lots)
        {
            Require(condition: owners.Add(item: OwnerOf(lot: lot))
                    && lot.Length < long.MaxValue - inventory.NextItemId - rows.Count);
            long before = inventory.NextItemId + rows.Count - 1;
            rows.AddRange(items: lot.Select(selector: item => Numbered(item: item, before: before)));
        }

        Require(condition: !inventory.Items.Any(predicate: item => item.Location is Equipment place
                && owners.Contains(item: place.SurvivorId)));
        RunInventory added = inventory.WithItems(items: rows.ToImmutable(),
                nextItemId: inventory.NextItemId + rows.Count);
        Require(condition: RunInventoryRules.IsValid(inventory: added, definitions: definitions,
                population: population));
        return inventory.WithItems(items: inventory.Items.AddRange(items: added.Items), nextItemId: added.NextItemId);
    }

    /// <summary>Gets the one owner of a lot. Every other item must lie in a container of the same lot.</summary>
    private static string OwnerOf(ImmutableArray<InventoryItem> lot)
    {
        Require(condition: !lot.IsDefaultOrEmpty);
        string? owner = null;
        foreach ((int index, InventoryItem item) in lot.Index())
        {
            Require(condition: item.Id == index + 1 && item.Location switch
            {
                Equipment place => StringComparer.Ordinal.Equals(x: owner ??= place.SurvivorId, y: place.SurvivorId),
                ContainerCell cell => cell.ContainerId >= 1 && cell.ContainerId <= lot.Length,
                _ => false,
            });
        }

        return owner ?? throw Refuse();
    }

    private static InventoryItem Numbered(InventoryItem item, long before)
    {
        return new InventoryItem(id: before + item.Id, definitionId: item.DefinitionId, quantity: item.Quantity,
                condition: item.Condition, location: item.Location is ContainerCell cell ? new ContainerCell(
                        containerId: before + cell.ContainerId, x: cell.X, y: cell.Y, rotated: cell.Rotated,
                        footprint: cell.Footprint) : item.Location, storageGrid: item.StorageGrid);
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw Refuse();
        }
    }

    private static InvalidDataException Refuse()
    {
        return new InvalidDataException(message: "RUN_INVENTORY_BATCH");
    }
}
