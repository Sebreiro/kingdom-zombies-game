using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds the private item rows of the inventory windows: each item with its display rule, its location and the
/// SHA-256 stamp of its visible container path, which item requests send back. The row of a container also tells how
/// many items lie directly inside it, so its icon can show that it is not empty while it is closed.
/// </summary>
internal static class ItemProjections
{
    internal static ImmutableArray<JsonElement> Rows(RunPublication root,
            ImmutableArray<InventoryItem> items, Func<InventoryItem, bool> scope)
    {
        return EncodeRows(root: root, available: items, selected: items.Where(predicate: scope));
    }

    internal static ImmutableArray<JsonElement> EncodeRows(RunPublication root,
            ImmutableArray<InventoryItem> available, IEnumerable<InventoryItem> selected)
    {
        var lookup = available.ToDictionary(keySelector: item => item.Id);
        return [.. selected.OrderBy(keySelector: item => item.Id)
                .Select(selector: item => PrivateItem(root: root, item: item, lookup: lookup))];
    }

    internal static string Stamp(ImmutableArray<InventoryItem> path)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value: path.Select(selector: item => new
        {
            item.Id,
            item.DefinitionId,
            item.Quantity,
            item.Condition,
            StorageWidth = item.StorageGrid?.Width,
            StorageHeight = item.StorageGrid?.Height,
            Location = Location(item: item),
        }));
        return Convert.ToHexString(inArray: SHA256.HashData(source: bytes));
    }

    private static JsonElement PrivateItem(RunPublication root, InventoryItem item,
            Dictionary<long, InventoryItem> lookup)
    {
        ItemDefinition rule = root.Definitions.Items[item.DefinitionId];
        bool legacy = root.Inventory.SavedLayout?.Items.TryGetValue(key: item.Id,
                value: out (ItemDefinition definition, bool legacy) original) == true && original.legacy;
        ItemDefinition display = root.Inventory.SavedLayout?.RuleFor(item: item, current: rule) ?? rule;
        return JsonSerializer.SerializeToElement(value: new
        {
            item.Id,
            item.DefinitionId,
            item.Quantity,
            item.Condition,
            StorageWidth = item.StorageGrid?.Width,
            StorageHeight = item.StorageGrid?.Height,
            ContentCount = item.StorageGrid is null ? (int?)null
                    : root.Inventory.InContainer(containerId: item.Id).Count(),
            FootprintWidth = display.Footprint.Width,
            FootprintHeight = display.Footprint.Height,
            display.Appearance.CanonicalIcon,
            display.Rotatable,
            display.MaxStack,
            display.MaximumCondition,
            display.WeightKilograms,
            EquipmentSlot = rule.Slot,
            Food = root.Definitions.Food.ContainsKey(key: rule.Id),
            Legacy = legacy,
            Location = Location(item: item),
            Stamp = Stamp(path: VisiblePath(item: item, lookup: lookup)),
        });
    }

    private static ImmutableArray<InventoryItem> VisiblePath(InventoryItem item,
            Dictionary<long, InventoryItem> lookup)
    {
        ImmutableArray<InventoryItem>.Builder path = ImmutableArray.CreateBuilder<InventoryItem>();
        path.Add(item: item);
        while (item.Location is ContainerCell cell
                && lookup.TryGetValue(key: cell.ContainerId, value: out InventoryItem? parent))
        {
            path.Add(item: parent);
            item = parent;
        }

        return path.ToImmutable();
    }

    private static JsonElement Location(InventoryItem item)
    {
        return item.Location switch
        {
            Equipment slot => JsonSerializer.SerializeToElement(value:
                    new { Kind = "equipment", TargetId = slot.SurvivorId, slot.Slot }),
            CorpseEquipment slot => JsonSerializer.SerializeToElement(value:
                    new { Kind = "corpse", TargetId = slot.CorpseId, slot.Slot }),
            Ground pile => JsonSerializer.SerializeToElement(value:
                    new { Kind = "ground", TargetId = pile.PileId }),
            GridCell cell => JsonSerializer.SerializeToElement(value: new
            {
                Kind = cell is StashCell ? "stash" : "container",
                GridId = cell.Grid.id,
                cell.X,
                cell.Y,
                cell.Rotated,
                Width = cell.Footprint.Width,
                Height = cell.Footprint.Height,
            }),
            _ => throw new InvalidDataException(message: "RUN_VIEW_LOCATION"),
        };
    }
}
