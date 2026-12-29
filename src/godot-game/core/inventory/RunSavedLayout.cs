using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Keeps the rules of a save for the things that do not follow the present rules. Such a thing has a mark and stays
/// legal in its place until somebody touches it. Each edit of the items goes through <see cref="Resettled"/>, which
/// gives a touched thing the present rules, part by part, and takes the mark away when no old part is left. Without a
/// mark, an old stash grid and an old depth there is no saved layout at all, and the run is an ordinary one.
/// </summary>
internal sealed class RunSavedLayout
{
    /// <summary>
    /// Makes the saved rules of a run. A lower limit of container levels than the present one does not count, because
    /// everything that it allowed is still legal.
    /// </summary>
    internal RunSavedLayout(int maximumContainerLevels, bool legacyStash,
            ImmutableDictionary<long, (ItemDefinition definition, bool legacy)> items, RunDefinitions definitions,
            bool refused = false)
    {
        MaximumContainerLevels = Math.Max(val1: maximumContainerLevels, val2: definitions.MaximumContainerLevels);
        LegacyStash = legacyStash;
        Items = items;
        _present = definitions;
        Refused = refused;
    }

    internal int MaximumContainerLevels { get; }

    /// <summary>Is true while the stash has the grid of the save, because a thing lies outside of the present one.
    /// </summary>
    internal bool LegacyStash { get; }

    /// <summary>Gets the saved rule of each thing that does not follow the present one.</summary>
    internal ImmutableDictionary<long, (ItemDefinition definition, bool legacy)> Items { get; }

    /// <summary>
    /// Is true when an edit broke a present rule: a thing moved to a place where its present size does not fit, a stack
    /// above its limit grew, or a container went too deep. An inventory with this layout is never valid.
    /// </summary>
    internal bool Refused { get; }

    internal ItemDefinition RuleFor(InventoryItem item, ItemDefinition current)
    {
        return Items.TryGetValue(key: item.Id, value: out (ItemDefinition definition, bool legacy) saved)
                && saved.legacy
                ? saved.definition : current;
    }

    internal static bool IsDifferent(ItemDefinition saved, ItemDefinition current)
    {
        return saved.Footprint != current.Footprint || saved.Rotatable != current.Rotatable
                || saved.MaxStack != current.MaxStack || saved.Storage != current.Storage
                || saved.MaximumCondition != current.MaximumCondition
                || !StringComparer.Ordinal.Equals(x: saved.Slot, y: current.Slot)
                || saved.Appearance != current.Appearance;
    }

    internal static void Validate(ItemDefinition item)
    {
        if (!ValidSize(size: item.Footprint) || item.Storage is { } storage && !ValidSize(size: storage)
                || item.MaxStack is < 1 or > 10000 || item.MaximumCondition is < 1 or > 10000
                || !ValidDisplay(value: item.Appearance.Pack) || !ValidDisplay(value: item.Appearance.CanonicalIcon)
                || item.Appearance.FitFile is { } file && !ValidDisplay(value: file)
                || item.Appearance.FitItem is { } fit && !ValidDisplay(value: fit)
                || item.Slot is { } slot && slot is not "either-logical-hand"
                        && !RunDefinitions.EquipmentSlots.Contains(value: slot, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_ITEM_LAYOUT");
        }
    }

    internal static bool ValidSize(GridSize size)
    {
        return size.Width is >= 1 and <= 64 && size.Height is >= 1 and <= 64;
    }

    /// <summary>
    /// Gives the items, the stash grid and the saved rules after an edit. A touched thing takes each present rule that
    /// it can keep: the size, the slot and the look in its new place, the stack limit when the stack is not above it,
    /// the best condition when the thing is not better, and the storage when it is empty. A thing that nobody touched
    /// keeps its mark. No layout comes back when nothing old is left.
    /// </summary>
    internal (ImmutableArray<InventoryItem> items, GridSize stash, RunSavedLayout? layout) Resettled(
            RunInventory before, ImmutableArray<InventoryItem> items)
    {
        if (items.IsDefault || Refused)
        {
            return (items, before.StashGrid, this);
        }

        var index = new ItemIndex(items: items);
        ImmutableDictionary<long, (ItemDefinition definition, bool legacy)> marks = Items;
        foreach ((long id, (ItemDefinition saved, bool legacy)) in Items)
        {
            if (index.Find(itemId: id) is not { } item || !legacy)
            {
                marks = marks.Remove(key: id);
                continue;
            }

            bool empty = !index.IsFilled(containerId: id);
            InventoryItem? old = before.Find(itemId: id);
            if (item == old && !(empty && before.IsFilled(containerId: id)))
            {
                continue;
            }

            ItemDefinition present = _present.Items[item.DefinitionId];
            ItemDefinition rule = Touched(item: item, saved: saved, present: present, empty: empty,
                    moved: item.Location != old?.Location && item.Location is GridCell or Equipment or Ground);
            marks = IsDifferent(saved: rule, current: present) ? marks.SetItem(key: id, value: (rule, true))
                    : marks.Remove(key: id);
            if (rule.Storage != item.StorageGrid)
            {
                items = items.Replace(oldValue: item, newValue: new InventoryItem(id: id,
                        definitionId: item.DefinitionId, quantity: item.Quantity, condition: item.Condition,
                        location: item.Location, storageGrid: rule.Storage));
            }
        }

        bool outside = LegacyStash && items.Any(predicate: item => item.Location is StashCell cell
                && !RunInventoryRules.InBounds(cell: cell, bounds: _present.StashGrid));
        int levels = _present.MaximumContainerLevels;
        bool deep = MaximumContainerLevels > levels && items.Any(predicate: item => item.StorageGrid.HasValue
                && Depth(path: index.PathTo(itemId: item.Id)) > levels);
        bool refused = !Allows(before: before, items: items, index: index);
        return (items, outside ? before.StashGrid : _present.StashGrid,
                refused || outside || deep || !marks.IsEmpty ? new RunSavedLayout(
                        maximumContainerLevels: deep ? MaximumContainerLevels : levels, legacyStash: outside,
                        items: marks, definitions: _present, refused: refused) : null);
    }

    /// <summary>
    /// Is true when the run may go on from these items to those: no edit on the way broke a present rule, no thing got
    /// a new mark, and the stash grid is the same or the present one.
    /// </summary>
    internal bool AllowsContinuation(RunInventory before, RunInventory after)
    {
        return after.SavedLayout is not { Refused: true }
                && after.SavedLayout?.Items.Keys.All(predicate: Items.ContainsKey) != false
                && (after.StashGrid == before.StashGrid || after.StashGrid == _present.StashGrid)
                && Allows(before: before, items: after.Items, index: new ItemIndex(items: after.Items));
    }

    /// <summary>Is true when the thing had a mark and now has the present storage in place of the saved one.</summary>
    internal bool HasPresentStorage(InventoryItem item)
    {
        return Items.ContainsKey(key: item.Id) && _present.Items[item.DefinitionId].Storage == item.StorageGrid;
    }

    /// <summary>
    /// Gets the part of the stash grid that takes things: it is inside of the saved grid and of the present one.
    /// </summary>
    internal GridSize StashRoom(RunInventory inventory)
    {
        return Smaller(first: inventory.StashGrid, second: _present.StashGrid);
    }

    /// <summary>
    /// Gets the part of the container that takes a thing of this kind. It is inside of the saved storage and of the
    /// present one. Null when it takes nothing: the present container has no storage, or it lies so deep that another
    /// container would go below the present limit.
    /// </summary>
    internal GridSize? RoomIn(RunInventory inventory, InventoryItem container, ItemDefinition definition)
    {
        return container.StorageGrid is { } saved && _present.Items[container.DefinitionId].Storage is { } present
                && (definition.Storage is null || Depth(path: inventory.PathTo(itemId: container.Id))
                        < _present.MaximumContainerLevels) ? Smaller(first: saved, second: present) : null;
    }

    private readonly RunDefinitions _present;

    private static GridSize Smaller(GridSize first, GridSize second)
    {
        return new GridSize(width: Math.Min(val1: first.Width, val2: second.Width),
                height: Math.Min(val1: first.Height, val2: second.Height));
    }

    private static int Depth(ItemPath? path)
    {
        return path?.Items.Length ?? 0;
    }

    /// <summary>Joins the present parts that a touched thing can keep with the saved parts that it needs.</summary>
    private static ItemDefinition Touched(InventoryItem item, ItemDefinition saved, ItemDefinition present, bool moved,
            bool empty)
    {
        ItemDefinition shape = moved ? present : saved;
        bool keepsCondition = present.MaximumCondition is { } maximum ? item.Condition <= maximum
                : item.Condition is null;
        return new ItemDefinition(id: present.Id, footprint: shape.Footprint,
                maxStack: item.Quantity <= present.MaxStack ? present.MaxStack : saved.MaxStack,
                weightKilograms: present.WeightKilograms, rotatable: shape.Rotatable, slot: shape.Slot,
                storage: empty ? present.Storage : saved.Storage,
                maximumCondition: keepsCondition ? present.MaximumCondition : saved.MaximumCondition,
                appearance: shape.Appearance);
    }

    /// <summary>
    /// Judges an edit by the present rules. No stack above its limit grows, a new or moved thing lies inside of the
    /// present grid with its present size, and no container goes deeper than the present limit. What lay there before
    /// may stay.
    /// </summary>
    private bool Allows(RunInventory before, ImmutableArray<InventoryItem> items, ItemIndex index)
    {
        bool deep = MaximumContainerLevels > _present.MaximumContainerLevels;
        foreach (InventoryItem item in items)
        {
            InventoryItem? old = before.Find(itemId: item.Id);
            if (!_present.Items.TryGetValue(key: item.DefinitionId, value: out ItemDefinition? rule)
                    || item.Quantity > rule.MaxStack && item.Quantity > (old?.Quantity ?? 0)
                    || item.Location is GridCell cell && old?.Location != item.Location
                            && !FitsPresent(index: index, rule: rule, cell: cell)
                    || deep && item.StorageGrid.HasValue && Depth(path: index.PathTo(itemId: item.Id)) is int levels
                            && levels > _present.MaximumContainerLevels
                            && levels > Depth(path: before.PathTo(itemId: item.Id)))
            {
                return false;
            }
        }

        return true;
    }

    private bool FitsPresent(ItemIndex index, ItemDefinition rule, GridCell cell)
    {
        GridSize? bounds = cell is ContainerCell nested ? index.Find(itemId: nested.ContainerId) is { } parent
                && _present.Items.TryGetValue(key: parent.DefinitionId, value: out ItemDefinition? container)
                ? container.Storage : null : _present.StashGrid;
        return bounds is { } grid && (!cell.Rotated || rule.Rotatable)
                && cell.Footprint == RunInventoryRules.Footprint(definition: rule, rotated: cell.Rotated)
                && RunInventoryRules.InBounds(cell: cell, bounds: grid);
    }

    private static bool ValidDisplay(string value)
    {
        return !string.IsNullOrWhiteSpace(value: value) && value.Length <= 512;
    }
}
