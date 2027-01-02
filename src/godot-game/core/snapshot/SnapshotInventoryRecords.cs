using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Captures and restores the inventory rows of a run snapshot: items with their saved layouts, item locations,
/// grid sizes and quick references.
/// </summary>
internal static class SnapshotInventoryRecords
{
    internal static SnapshotInventoryData CaptureInventory(RunInventory inventory, RunDefinitions definitions)
    {
        return new SnapshotInventoryData
        {
            StashGrid = Capture(row: inventory.StashGrid),
            LegacyStash = inventory.SavedLayout?.LegacyStash == true,
            StashPageCount = inventory.StashPageCount,
            NextItemId = inventory.NextItemId,
            MaximumContainerLevels = inventory.SavedLayout?.MaximumContainerLevels
                    ?? definitions.MaximumContainerLevels,
            Items = [.. inventory.Items.OrderBy(keySelector: item => item.Id).Select(selector: item =>
                    CaptureItem(item: item, saved: inventory.SavedLayout, definitions: definitions))],
            QuickReferences = [.. inventory.QuickReferences.OrderBy(keySelector: entry => entry.Key.survivor,
                    comparer: StringComparer.Ordinal).ThenBy(keySelector: entry => entry.Key.slot)
                    .Select(selector: entry => new SnapshotQuickReferenceData
                    {
                        SurvivorId = entry.Key.survivor, Slot = entry.Key.slot, ItemId = entry.Value,
                    })],
        };
    }

    /// <summary>
    /// Restores the items. A thing that follows the present rule gets no mark, also when the save says that it is an
    /// old one. A run whose things all follow the present rules gets no saved rules, so it goes on like a new one.
    /// </summary>
    internal static RunInventory RestoreInventory(SnapshotInventoryData row, RunDefinitions definitions)
    {
        ImmutableArray<InventoryItem>.Builder items =
                ImmutableArray.CreateBuilder<InventoryItem>(initialCapacity: row.Items.Length);
        ImmutableDictionary<long, (ItemDefinition definition, bool legacy)>.Builder layouts =
                ImmutableDictionary.CreateBuilder<long, (ItemDefinition definition, bool legacy)>();
        foreach (SnapshotItemData item in row.Items.OrderBy(keySelector: item => item.Id))
        {
            if (!definitions.Items.TryGetValue(key: item.DefinitionId, value: out ItemDefinition? current))
            {
                throw new InvalidDataException(message: $"RUN_SNAPSHOT_DEFINITION {item.DefinitionId}");
            }

            ItemDefinition original = RestoreLayout(row: item.Layout, current: current);
            RunSavedLayout.Validate(item: original);
            if (RunSavedLayout.IsDifferent(saved: original, current: current))
            {
                layouts.Add(key: item.Id, value: (original, true));
            }

            items.Add(item: new InventoryItem(id: item.Id, definitionId: item.DefinitionId, quantity: item.Quantity,
                    condition: item.Condition, location: Restore(row: item.Location), storageGrid:
                    item.Storage is { } storage ? Restore(row: storage) : null));
        }

        if (row.MaximumContainerLevels <= 0)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_CONTAINER_LIMIT");
        }

        GridSize stash = Restore(row: row.StashGrid);
        bool oldStash = stash != definitions.StashGrid;
        bool old = oldStash || row.MaximumContainerLevels > definitions.MaximumContainerLevels || layouts.Count > 0;
        RunSavedLayout? saved = old ? new RunSavedLayout(maximumContainerLevels: row.MaximumContainerLevels,
                legacyStash: oldStash, items: layouts.ToImmutable(), definitions: definitions) : null;
        return new RunInventory(items: items.MoveToImmutable(), stashGrid: stash,
                stashPageCount: row.StashPageCount, nextItemId: row.NextItemId, savedLayout: saved,
                quickReferences: row.QuickReferences.ToImmutableDictionary(
                        keySelector: reference => (reference.SurvivorId, reference.Slot),
                        elementSelector: reference => reference.ItemId));
    }

    private static SnapshotItemData CaptureItem(InventoryItem item, RunSavedLayout? saved, RunDefinitions definitions)
    {
        ItemDefinition rule = definitions.Items[item.DefinitionId];
        bool legacy = false;
        if (saved is not null && saved.Items.TryGetValue(key: item.Id,
                value: out (ItemDefinition definition, bool legacy) original))
        {
            (rule, legacy) = original;
        }

        return new SnapshotItemData
        {
            Id = item.Id,
            DefinitionId = item.DefinitionId,
            Quantity = item.Quantity,
            Condition = item.Condition,
            Storage = item.StorageGrid is { } storage ? Capture(row: storage) : null,
            Location = Capture(row: item.Location),
            Layout = CaptureLayout(rule: rule, legacy: legacy),
        };
    }

    private static SnapshotItemLayoutData CaptureLayout(ItemDefinition rule, bool legacy)
    {
        return new SnapshotItemLayoutData
        {
            Footprint = Capture(row: rule.Footprint),
            Rotatable = rule.Rotatable,
            MaximumStack = rule.MaxStack,
            Storage = rule.Storage is { } storage ? Capture(row: storage) : null,
            MaximumCondition = rule.MaximumCondition,
            Slot = rule.Slot,
            Pack = rule.Appearance.Pack,
            Icon = rule.Appearance.CanonicalIcon,
            FitFile = rule.Appearance.FitFile,
            FitItem = rule.Appearance.FitItem,
            Legacy = legacy,
        };
    }

    private static ItemDefinition RestoreLayout(SnapshotItemLayoutData row, ItemDefinition current)
    {
        var appearance = new ItemAppearance(pack: row.Pack, canonicalIcon: row.Icon,
                fitFile: row.FitFile, fitItem: row.FitItem);
        return new ItemDefinition(id: current.Id, footprint: Restore(row: row.Footprint),
                maxStack: row.MaximumStack, weightKilograms: current.WeightKilograms, rotatable: row.Rotatable,
                slot: row.Slot, storage: row.Storage is { } storage ? Restore(row: storage) : null,
                maximumCondition: row.MaximumCondition, appearance: appearance);
    }

    private static SnapshotLocationData Capture(InventoryLocation row)
    {
        (SnapshotLocationKind kind, string? target, string? slot) = row switch
        {
            Equipment held => (SnapshotLocationKind.Equipment, held.SurvivorId, held.Slot),
            CorpseEquipment corpse => (SnapshotLocationKind.CorpseEquipment, corpse.CorpseId, corpse.Slot),
            Ground pile => (SnapshotLocationKind.Ground, pile.PileId, null),
            AnimalBody body => (SnapshotLocationKind.AnimalBody, body.AnimalId, null),
            StashCell => (SnapshotLocationKind.Stash, null, null),
            ContainerCell => (SnapshotLocationKind.Container, null, null),
            _ => throw new InvalidDataException(message: "RUN_SNAPSHOT_LOCATION"),
        };
        var cell = row as GridCell;
        return new SnapshotLocationData
        {
            Kind = kind,
            TargetId = target,
            Slot = slot,
            GridId = cell?.Grid.id,
            X = cell?.X,
            Y = cell?.Y,
            Rotated = cell?.Rotated,
            Footprint = cell is null ? null : Capture(row: cell.Footprint),
        };
    }

    private static InventoryLocation Restore(SnapshotLocationData row)
    {
        if (row.TargetId is null && row.Slot is null && row.GridId is { } grid && row.X is { } x
                && row.Y is { } y && row.Rotated is { } rotated && row.Footprint is { } footprint)
        {
            GridSize size = Restore(row: footprint);
            if (row.Kind is SnapshotLocationKind.Stash && grid is >= 0 and <= int.MaxValue)
            {
                return new StashCell(page: (int)grid, x: x, y: y, rotated: rotated, footprint: size);
            }

            if (row.Kind is SnapshotLocationKind.Container)
            {
                return new ContainerCell(containerId: grid, x: x, y: y, rotated: rotated, footprint: size);
            }
        }

        if (row is { TargetId: { } target, GridId: null, X: null, Y: null, Rotated: null, Footprint: null })
        {
            return row.Kind switch
            {
                SnapshotLocationKind.Equipment when row.Slot is { } slot =>
                    new Equipment(survivorId: target, slot: slot),
                SnapshotLocationKind.CorpseEquipment when row.Slot is { } slot =>
                    new CorpseEquipment(corpseId: target, slot: slot),
                SnapshotLocationKind.Ground when row.Slot is null => new Ground(pileId: target),
                SnapshotLocationKind.AnimalBody when row.Slot is null => new AnimalBody(animalId: target),
                _ => throw new InvalidDataException(message: "RUN_SNAPSHOT_LOCATION"),
            };
        }

        throw new InvalidDataException(message: "RUN_SNAPSHOT_LOCATION");
    }

    private static SnapshotSizeData Capture(GridSize row)
    {
        return new SnapshotSizeData
        {
            Width = row.Width,
            Height = row.Height,
        };
    }

    private static GridSize Restore(SnapshotSizeData row)
    {
        return new GridSize(width: row.Width, height: row.Height);
    }
}
