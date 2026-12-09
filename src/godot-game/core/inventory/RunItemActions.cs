using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Inventory;

/// <summary>Resolves one inventory request and its scoped correction on the host's authority lock.</summary>
internal sealed class RunItemActions
{
    internal RunItemActions(FoundationSession session)
    {
        _session = session;
    }

    internal ItemActionView? Read(ItemActionController controller)
    {
        return _session.UnderInventoryAuthority(action: current =>
        {
            Access? access = Authenticate(current: current, controller: controller);
            return access is null ? null : Project(access: access, inventory: access.Root.Inventory,
                    revision: access.Root.Snapshot.Revision);
        });
    }

    internal ExternalAccessSelection? SelectionFor(ItemActionController controller)
    {
        return _session.UnderInventoryAuthority(action: current => Authenticate(current: current,
                controller: controller)?.Progress.Selection);
    }

    internal (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability, long selectedToken)
            ReadNearby(ItemActionController controller)
    {
        return _session.UnderInventoryAuthority(action: current => Authenticate(current: current,
                controller: controller) is { } access ? NearbyWithSelection(access: access)
                : ([], ItemActionStatus.AccessLost, 0));
    }

    internal ItemActionOutcome Submit(ItemActionController controller, long sequence, ItemActionRequest request)
    {
        return _session.UnderInventoryAuthority(action: current =>
        {
            Access? access = Authenticate(current: current, controller: controller);
            return access is null ? new ItemActionOutcome(status: ItemActionStatus.AccessLost, view: null)
                    : Resolve(access: access, sequence: sequence, request: request);
        });
    }

    internal RunSnapshotDocument.ItemReceiptData[] CaptureReceipts()
    {
        return [.. _bindings.OrderBy(keySelector: entry => entry.Key, comparer: StringComparer.Ordinal)
                .Select(selector: entry => CaptureReceipt(binding: entry.Key, progress: entry.Value))];
    }

    internal void RestoreReceipts(RunSnapshotDocument.ItemReceiptData[] receipts)
    {
        _bindings = receipts.ToDictionary(keySelector: row => row.BindingId,
                elementSelector: RestoreReceipt, comparer: StringComparer.Ordinal);
    }

    private readonly FoundationSession _session;
    private Dictionary<string, Progress> _bindings = new(comparer: StringComparer.Ordinal);

    private static RunSnapshotDocument.ItemReceiptData CaptureReceipt(string binding, Progress progress)
    {
        return new RunSnapshotDocument.ItemReceiptData
        {
            BindingId = binding,
            Generation = progress.Generation,
            Sequence = progress.Sequence,
            Status = progress.Status,
            Selection = progress.Selection is { } selection ? new RunSnapshotDocument.SelectionData
            {
                Kind = selection.Target.Kind,
                Id = selection.Target.Id,
                Token = selection.Token,
                PageIndex = selection.PageIndex,
            } : null,
            SelectionLost = progress.SelectionLost,
            StashEffect = progress.StashEffect is { } effect ? new RunSnapshotDocument.PageEffectData
            {
                PageNumber = effect.PageNumber,
                ChangedCells = [.. effect.ChangedCells.Select(selector: cell =>
                        new RunSnapshotDocument.CellData { X = cell.x, Y = cell.y })],
                MorePages = effect.MorePages,
            } : null,
        };
    }

    private static Progress RestoreReceipt(RunSnapshotDocument.ItemReceiptData row)
    {
        return new Progress(generation: row.Generation)
        {
            Sequence = row.Sequence,
            Status = row.Status,
            Selection = row.Selection is { } selection ? new ExternalAccessSelection(
                    target: new ExternalAccessTarget(kind: selection.Kind, id: selection.Id),
                    token: selection.Token, pageIndex: selection.PageIndex) : null,
            SelectionLost = row.SelectionLost,
            StashEffect = row.StashEffect is { } effect ? new StashPageEffect(pageNumber: effect.PageNumber,
                    changedCells: [.. effect.ChangedCells.Select(selector: cell => (cell.X, cell.Y))],
                    morePages: effect.MorePages) : null,
        };
    }

    private Access? Authenticate(FoundationSession.RunPublication? current, ItemActionController controller)
    {
        if (current is null || !StringComparer.Ordinal.Equals(x: current.Snapshot.SessionId, y: controller.SessionId)
                || current.Population.FindLivingControl(bindingId: controller.BindingId) is not { } lease
                || lease.Generation != controller.Generation
                || RunExternalAccess.Controller(current: current, lease: lease) is not { } participant)
        {
            return null;
        }

        if (!_bindings.TryGetValue(key: lease.BindingId, value: out Progress? progress)
                || progress.Generation != lease.Generation)
        {
            progress = new Progress(generation: lease.Generation);
            _bindings[lease.BindingId] = progress;
        }

        if (progress.Selection is { } selected && !RunExternalAccess.Allows(current: current,
                participant: participant, target: selected.Target))
        {
            progress.Selection = null;
            progress.SelectionLost = true;
        }

        return new Access(current: current, participant: participant, lease: lease, progress: progress);
    }

    private ItemActionOutcome Resolve(Access access, long sequence, ItemActionRequest request)
    {
        Progress progress = access.Progress;
        RunInventory inventory = access.Root.Inventory;
        long revision = access.Root.Snapshot.Revision;
        if (sequence <= 0 || sequence < progress.Sequence)
        {
            return new ItemActionOutcome(status: ItemActionStatus.StaleRequest,
                    view: Project(access: access, inventory: inventory, revision: revision));
        }

        if (sequence == progress.Sequence)
        {
            return new ItemActionOutcome(status: progress.Status, replayed: true,
                    view: Project(access: access, inventory: inventory, revision: revision),
                    stashEffect: progress.Selection is { Target.Kind: RunWorld.Access.Stash }
                            ? progress.StashEffect : null);
        }

        StashPageEffect? effect = null;
        ItemActionStatus status;
        if (request is ItemTransferRequest transfer)
        {
            status = Commit(access: access, transfer: transfer, change: out ItemTransferChange? change);
            if (change is not null)
            {
                inventory = change.After;
                revision = _session.Snapshot.Revision;
                effect = FollowDeposit(progress: progress, transfer: transfer, change: change, sequence: sequence);
            }
        }
        else
        {
            status = request switch
            {
                SelectTargetRequest select => Choose(access: access, target: select.Target, sequence: sequence),
                CloseTargetRequest close => CloseSelection(progress: progress, token: close.Token),
                BrowsePageRequest browse => BrowsePage(access: access, browse: browse, sequence: sequence),
                _ => ItemActionStatus.Incompatible,
            };
        }

        progress.Sequence = sequence;
        progress.Status = status;
        progress.StashEffect = effect;
        return new ItemActionOutcome(status: status,
                view: Project(access: access, inventory: inventory, revision: revision), stashEffect: effect);
    }

    private static ItemActionStatus Choose(Access access, ExternalAccessTarget target, long sequence)
    {
        if (!RunExternalAccess.Allows(current: access.Root, participant: access.Participant, target: target))
        {
            return ItemActionStatus.AccessLost;
        }

        access.Progress.Selection = new ExternalAccessSelection(target: target, token: sequence);
        access.Progress.SelectionLost = false;
        return ItemActionStatus.Ready;
    }

    private static ItemActionStatus CloseSelection(Progress progress, long token)
    {
        if (progress.Selection is not { } selected || token != selected.Token)
        {
            return ItemActionStatus.AccessLost;
        }

        progress.Selection = null;
        progress.SelectionLost = false;
        return ItemActionStatus.Ready;
    }

    private static ItemActionStatus BrowsePage(Access access, BrowsePageRequest browse, long sequence)
    {
        if (access.Progress.Selection is not { Target.Kind: RunWorld.Access.Stash } selected
                || selected.Token != browse.Token)
        {
            return ItemActionStatus.AccessLost;
        }

        if (!RunStash.TryPageIndex(pageNumber: browse.PageNumber, pageCount: access.Root.Inventory.StashPageCount,
                index: out int index))
        {
            return ItemActionStatus.InvalidPage;
        }

        access.Progress.Selection = new ExternalAccessSelection(target: selected.Target, token: sequence,
                pageIndex: index);
        return ItemActionStatus.Ready;
    }

    private static StashPageEffect? FollowDeposit(Progress progress, ItemTransferRequest transfer,
            ItemTransferChange change, long sequence)
    {
        if (transfer is not QuickTransferRequest { Direction: QuickTransferDirection.Deposit }
                || progress.Selection is not { } selected
                || RunStash.ChangedPages(change: change) is not { } effect)
        {
            return null;
        }

        if (selected.PageIndex != effect.PageNumber - 1)
        {
            progress.Selection = new ExternalAccessSelection(target: selected.Target, token: sequence,
                    pageIndex: effect.PageNumber - 1);
        }

        return effect;
    }

    private ItemActionStatus Commit(Access access, ItemTransferRequest transfer, out ItemTransferChange? change)
    {
        change = null;
        ItemActionStatus failure = Prepare(access: access, transfer: transfer, candidate: out RunInventory? candidate,
                site: out RunDeathAndLoot.DropSite? site);
        if (candidate is null)
        {
            return failure;
        }

        return _session.TryEditInventory(edit: (current, _, _) => ReferenceEquals(objA: current,
                objB: access.Root.Inventory) ? candidate : null, change: out change, drop: site)
                ? ItemActionStatus.Applied
                : ItemActionStatus.Incompatible;
    }

    private static ItemActionStatus Prepare(Access access, ItemTransferRequest transfer, out RunInventory? candidate,
            out RunDeathAndLoot.DropSite? site)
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

    private static ItemActionStatus AssignFood(Access access, AssignItemRequest assignment, out RunInventory? candidate)
    {
        candidate = RunQuickReferences.Assign(inventory: access.Root.Inventory, definitions: access.Root.Definitions,
                survivorId: access.Lease.SurvivorId, slot: assignment.Slot, itemId: assignment.Expected.Item.Id);
        return ItemActionStatus.Incompatible;
    }

    private static ItemActionStatus PlaceItem(Access access, PlaceItemRequest place, RunInventory.Item source,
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

    private static ItemActionStatus TransferQuick(Access access, QuickTransferRequest quick,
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

    private static ItemActionStatus MergeStacks(Access access, MergeItemRequest merge, RunInventory.Item source,
            out RunInventory? candidate)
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

    private static ItemActionStatus DropOnGround(Access access, DropItemRequest drop, out RunInventory? candidate,
            out RunDeathAndLoot.DropSite? site)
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

    private static bool Permits(Access access, long? token, InventoryLocation root)
    {
        return root is RunInventory.Equipment equipment
                && StringComparer.Ordinal.Equals(x: equipment.SurvivorId, y: access.Lease.SurvivorId)
                || access.Progress.Selection is { } current && token == current.Token
                        && RunExternalAccess.Contains(selection: current, location: root);
    }

    private static ItemActionView Project(Access access, RunInventory inventory, long revision)
    {
        string owner = access.Lease.SurvivorId;
        ExternalAccessSelection? selected = access.Progress.Selection;
        (ImmutableArray<ExternalAccessTarget> nearby, ItemActionStatus availability) = Nearby(access: access);
        return new ItemActionView(revision: revision, survivorId: owner, nearby: nearby, selection: selected,
                personal: inventory.CarriedBy(survivorId: owner), external: selected is null ? []
                        : RunExternalAccess.Contents(inventory: inventory, selection: selected),
                quickReferences: [.. inventory.QuickReferences.Where(predicate: reference =>
                        StringComparer.Ordinal.Equals(x: reference.Key.survivor, y: owner))
                        .OrderBy(keySelector: reference => reference.Key.slot)
                        .Select(selector: reference => (reference.Key.slot, reference.Value))],
                availability: availability, stashPageCount: selected?.Target.Kind == RunWorld.Access.Stash
                        ? inventory.StashPageCount : null, sequence: access.Progress.Sequence,
                stashEffect: selected?.Target.Kind == RunWorld.Access.Stash ? access.Progress.StashEffect : null);
    }

    private static (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability) Nearby(Access access)
    {
        ImmutableArray<ExternalAccessTarget> targets = RunExternalAccess.Nearby(current: access.Root,
                participant: access.Participant);
        ItemActionStatus availability = access.Progress.SelectionLost ? ItemActionStatus.AccessLost
                : targets.IsEmpty ? ItemActionStatus.NoTargets : ItemActionStatus.Ready;
        return (targets, availability);
    }

    private static (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability, long selectedToken)
            NearbyWithSelection(Access access)
    {
        (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability) = Nearby(access: access);
        return (targets, availability, access.Progress.Selection?.Token ?? 0);
    }

    private sealed class Progress
    {
        internal Progress(long generation)
        {
            Generation = generation;
        }

        internal long Generation { get; }
        internal long Sequence { get; set; }
        internal ItemActionStatus Status { get; set; }
        internal ExternalAccessSelection? Selection { get; set; }
        internal bool SelectionLost { get; set; }
        internal StashPageEffect? StashEffect { get; set; }
    }

    private sealed class Access
    {
        internal Access(FoundationSession.RunPublication current, FoundationParticipantState participant,
                RunPopulation.Lease lease, Progress progress)
        {
            Root = current;
            Participant = participant;
            Lease = lease;
            Progress = progress;
        }

        internal FoundationSession.RunPublication Root { get; }
        internal FoundationParticipantState Participant { get; }
        internal RunPopulation.Lease Lease { get; }
        internal Progress Progress { get; }
    }
}
