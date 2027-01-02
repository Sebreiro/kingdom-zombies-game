using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using static KingdomZombies.Core.Inventory.InventoryCellSearch;

namespace KingdomZombies.Core.Inventory;

/// <summary>Finds the place on a survivor for an item that it takes from outside: carried storage or a free slot.
/// </summary>
internal static class CarriedPlacement
{
    /// <summary>Puts an item into the first free place of the containers a survivor carries.</summary>
    internal static RunInventory? InStorage(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, ItemPath expected, InventoryItem[] carried)
    {
        ILookup<long, ContainerCell> grids = inventory.Items
                .Select(selector: item => item.Location).OfType<ContainerCell>()
                .ToLookup(keySelector: cell => cell.ContainerId);
        ItemDefinition definition = definitions.Items[expected.Item.DefinitionId];
        foreach (InventoryItem container in carried)
        {
            if (RoomIn(inventory: inventory, container: container, definition: definition) is not { } bounds)
            {
                continue;
            }

            var cell = (ContainerCell?)FindCell(bounds: bounds, occupied: grids[container.Id],
                    definition: definition, cellAt: (x, y, rotated) => RunItemTransfer.Container(
                            definition: definition, containerId: container.Id, x: x, y: y, rotated: rotated));
            RunInventory? moved = cell is null ? null : RunItemTransfer.Move(inventory: inventory,
                    expected: expected, destination: cell);
            if (moved is not null && RunInventoryRules.IsValid(inventory: moved, definitions: definitions,
                    population: population))
            {
                return moved;
            }
        }

        return null;
    }

    /// <summary>Equips an item in the first free slot that takes it, the right hand before the left.</summary>
    internal static RunInventory? InSlot(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, ItemPath expected, string survivorId)
    {
        ItemDefinition definition = definitions.Items[expected.Item.DefinitionId];
        if (definition.MaxStack > 1)
        {
            return null;
        }

        foreach (string slot in RunDefinitions.EquipmentSlots.OrderByDescending(
                keySelector: slot => slot is "right-hand"))
        {
            var place = new Equipment(survivorId: survivorId, slot: slot);
            RunInventory? moved = RunItemTransfer.CheckPlacement(inventory: inventory,
                    definition: definition, population: population,
                    source: expected.Item, destination: place, split: false) == ItemActionStatus.Ready
                    ? RunItemTransfer.Move(inventory: inventory, expected: expected, destination: place) : null;
            if (moved is not null && RunInventoryRules.IsValid(inventory: moved, definitions: definitions,
                    population: population))
            {
                return moved;
            }
        }

        return null;
    }
}
