using System;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Checks one item transfer request against the caller's access and the current items, and builds its candidate
/// inventory: a placement or split, a stack merge, a quick stash transfer, a drop on the ground or a food
/// assignment.
/// </summary>
internal static class ItemTransferPreparation
{
    internal static ItemActionStatus Prepare(ItemActionAccess access, ItemTransferRequest transfer,
            out RunInventory? candidate, out RunDeathAndLoot.DropSite? site)
    {
        candidate = null;
        site = null;
        RunInventory inventory = access.Root.Inventory;
        if (transfer.Expected.Items.IsDefaultOrEmpty || !Permits(access: access, token: transfer.Token,
                root: transfer.Expected.Root))
        {
            return ItemActionStatus.AccessLost;
        }

        RunInventory.Item? source = RunItemTransfer.Current(inventory: inventory, expected: transfer.Expected);
        if (source is null)
        {
            return ItemActionStatus.StaleItem;
        }

        return transfer switch
        {
            DropItemRequest drop => DropOnGround(access: access, drop: drop, candidate: out candidate, site: out site),
            MergeItemRequest merge => MergeStacks(access: access, merge: merge, source: source,
                    candidate: out candidate),
            PlaceItemRequest place => PlaceItem(access: access, place: place, source: source, candidate: out candidate),
            QuickTransferRequest quick => TransferQuick(access: access, quick: quick, candidate: out candidate),
            AssignItemRequest assignment => AssignFood(access: access, assignment: assignment,
                    candidate: out candidate),
            _ => ItemActionStatus.Incompatible,
        };
    }

    private static ItemActionStatus AssignFood(ItemActionAccess access, AssignItemRequest assignment,
            out RunInventory? candidate)
    {
        candidate = RunQuickReferences.Assign(inventory: access.Root.Inventory, definitions: access.Root.Definitions,
                survivorId: access.Lease.SurvivorId, slot: assignment.Slot, itemId: assignment.Expected.Item.Id);
        return ItemActionStatus.Incompatible;
    }

    private static ItemActionStatus PlaceItem(ItemActionAccess access, PlaceItemRequest place, RunInventory.Item source,
            out RunInventory? candidate)
    {
        candidate = null;
        RunInventory inventory = access.Root.Inventory;
        if (place.Destination is Ground)
        {
            return ItemActionStatus.Incompatible;
        }

        InventoryLocation root = place.Destination;
        if (place.Destination is RunInventory.ContainerCell cell)
        {
            if (place.Container is not { Items.IsDefaultOrEmpty: false } container
                    || container.Item.Id != cell.ContainerId
                    || !Permits(access: access, token: place.Token, root: container.Root))
            {
                return ItemActionStatus.AccessLost;
            }

            if (RunItemTransfer.Current(inventory: inventory, expected: container) is null)
            {
                return ItemActionStatus.StaleItem;
            }

            root = container.Root;
        }

        if (!Permits(access: access, token: place.Token, root: root))
        {
            return ItemActionStatus.AccessLost;
        }

        ItemActionStatus placement = RunItemTransfer.CheckPlacement(inventory: inventory, definition:
                access.Root.Definitions.Items[source.DefinitionId], population: access.Root.Population, source: source,
                destination: place.Destination, split: place.Amount.HasValue);
        if (placement != ItemActionStatus.Ready)
        {
            return placement;
        }

        candidate = place.Amount is { } amount
                ? RunItemTransfer.Split(inventory: inventory, expected: place.Expected, quantity: amount,
                        destination: place.Destination)
                : RunItemTransfer.Move(inventory: inventory, expected: place.Expected,
                        destination: place.Destination);
        return ItemActionStatus.Incompatible;
    }

    private static ItemActionStatus TransferQuick(ItemActionAccess access, QuickTransferRequest quick,
            out RunInventory? candidate)
    {
        candidate = null;
        if (access.Progress.Selection is not { } selected || quick.Token != selected.Token)
        {
            return ItemActionStatus.AccessLost;
        }

        FoundationSession.RunPublication root = access.Root;
        string survivor = access.Lease.SurvivorId;
        if (quick.Direction == QuickTransferDirection.Deposit && selected.Target.Kind == RunWorld.Access.Stash
                && quick.Expected.IsCarriedBy(survivorId: survivor))
        {
            candidate = RunStash.Deposit(inventory: root.Inventory, definitions: root.Definitions,
                    expected: quick.Expected);
            return ItemActionStatus.Capacity;
        }

        if (quick.Direction == QuickTransferDirection.Withdraw && RunExternalAccess.Contains(selection: selected,
                location: quick.Expected.Root))
        {
            candidate = RunStash.WithdrawToCarried(inventory: root.Inventory, definitions: root.Definitions,
                    population: root.Population, expected: quick.Expected, survivorId: survivor);
            return ItemActionStatus.Capacity;
        }

        return ItemActionStatus.Incompatible;
    }

    private static ItemActionStatus MergeStacks(ItemActionAccess access, MergeItemRequest merge,
            RunInventory.Item source, out RunInventory? candidate)
    {
        candidate = null;
        if (merge.Target.Items.IsDefaultOrEmpty || !Permits(access: access, token: merge.Token,
                root: merge.Target.Root))
        {
            return ItemActionStatus.AccessLost;
        }

        RunInventory inventory = access.Root.Inventory;
        RunInventory.Item? target = RunItemTransfer.Current(inventory: inventory, expected: merge.Target);
        if (target is null)
        {
            return ItemActionStatus.StaleItem;
        }

        RunDefinitions definitions = access.Root.Definitions;
        if (source.Id == target.Id || !StringComparer.Ordinal.Equals(x: source.DefinitionId, y: target.DefinitionId)
                || source.Condition != target.Condition
                || target.Location is RunInventory.Equipment or CorpseEquipment
                || target.StorageGrid.HasValue)
        {
            return ItemActionStatus.Incompatible;
        }

        if (target.Quantity >= definitions.Items[target.DefinitionId].MaxStack)
        {
            return ItemActionStatus.Capacity;
        }

        candidate = RunItemTransfer.Merge(inventory: inventory, definitions: definitions,
                expectedSource: merge.Expected, expectedDestination: merge.Target, amount: merge.Amount);
        return ItemActionStatus.Incompatible;
    }

    private static ItemActionStatus DropOnGround(ItemActionAccess access, DropItemRequest drop,
            out RunInventory? candidate, out RunDeathAndLoot.DropSite? site)
    {
        candidate = null;
        site = null;
        if (!drop.Expected.IsCarriedBy(survivorId: access.Lease.SurvivorId))
        {
            return ItemActionStatus.AccessLost;
        }

        string? id = drop.PileId;
        if (id is null)
        {
            site = RunDeathAndLoot.PreparePile(current: access.Root,
                    owner: access.Root.Population.ForLease(lease: access.Lease));
            if (site is null)
            {
                return ItemActionStatus.Capacity;
            }

            id = site.Id;
        }
        else if (!RunExternalAccess.Allows(current: access.Root, participant: access.Participant,
                target: new ExternalAccessTarget(kind: RunWorld.Access.Pile, id: id)))
        {
            return ItemActionStatus.AccessLost;
        }

        candidate = RunItemTransfer.Drop(inventory: access.Root.Inventory, expected: drop.Expected,
                pileId: id);
        return ItemActionStatus.Incompatible;
    }

    private static bool Permits(ItemActionAccess access, long? token, InventoryLocation root)
    {
        return root is RunInventory.Equipment equipment
                && StringComparer.Ordinal.Equals(x: equipment.SurvivorId, y: access.Lease.SurvivorId)
                || access.Progress.Selection is { } current && token == current.Token
                        && RunExternalAccess.Contains(selection: current, location: root);
    }
}
