using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Inventory.ItemTransferPreparation;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Resolves one inventory request and its scoped correction on the host's authority lock. Item transfer requests are
/// checked and turned into candidate inventories by <see cref="ItemTransferPreparation"/>.
/// </summary>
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
            ItemActionAccess? access = Authenticate(current: current, controller: controller);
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
            ItemActionAccess? access = Authenticate(current: current, controller: controller);
            return access is null ? new ItemActionOutcome(status: ItemActionStatus.AccessLost, view: null)
                    : Resolve(access: access, sequence: sequence, request: request);
        });
    }

    internal SnapshotItemReceiptData[] CaptureReceipts()
    {
        return [.. _bindings.OrderBy(keySelector: entry => entry.Key, comparer: StringComparer.Ordinal)
                .Select(selector: entry => CaptureReceipt(binding: entry.Key, progress: entry.Value))];
    }

    internal void RestoreReceipts(SnapshotItemReceiptData[] receipts)
    {
        _bindings = receipts.ToDictionary(keySelector: row => row.BindingId,
                elementSelector: RestoreReceipt, comparer: StringComparer.Ordinal);
    }

    private readonly FoundationSession _session;
    private Dictionary<string, ItemActionProgress> _bindings = new(comparer: StringComparer.Ordinal);

    private static SnapshotItemReceiptData CaptureReceipt(string binding, ItemActionProgress progress)
    {
        return new SnapshotItemReceiptData
        {
            BindingId = binding,
            Generation = progress.Generation,
            Sequence = progress.Sequence,
            Status = progress.Status is ItemActionStatus.Rejected ? ItemActionStatus.Incompatible : progress.Status,
            Selection = progress.Selection is { } selection ? new SnapshotSelectionData
            {
                Kind = selection.Target.Kind,
                Id = selection.Target.Id,
                Token = selection.Token,
                PageIndex = selection.PageIndex,
            } : null,
            SelectionLost = progress.SelectionLost,
            StashEffect = progress.StashEffect is { } effect ? new SnapshotPageEffectData
            {
                PageNumber = effect.PageNumber,
                ChangedCells = [.. effect.ChangedCells.Select(selector: cell =>
                        new SnapshotCellData { X = cell.x, Y = cell.y })],
                MorePages = effect.MorePages,
            } : null,
        };
    }

    private static ItemActionProgress RestoreReceipt(SnapshotItemReceiptData row)
    {
        return new ItemActionProgress(generation: row.Generation)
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

    private ItemActionAccess? Authenticate(RunPublication? current, ItemActionController controller)
    {
        if (current is null || !StringComparer.Ordinal.Equals(x: current.Snapshot.SessionId, y: controller.SessionId)
                || current.Population.FindLivingControl(bindingId: controller.BindingId) is not { } lease
                || lease.Generation != controller.Generation
                || RunExternalAccess.Controller(current: current, lease: lease) is not { } participant)
        {
            return null;
        }

        if (!_bindings.TryGetValue(key: lease.BindingId, value: out ItemActionProgress? progress)
                || progress.Generation != lease.Generation)
        {
            progress = new ItemActionProgress(generation: lease.Generation);
            _bindings[lease.BindingId] = progress;
        }

        if (progress.Selection is { } selected && !RunExternalAccess.Allows(current: current,
                participant: participant, target: selected.Target))
        {
            progress.Selection = null;
            progress.SelectionLost = true;
        }

        return new ItemActionAccess(current: current, participant: participant, lease: lease, progress: progress);
    }

    private ItemActionOutcome Resolve(ItemActionAccess access, long sequence, ItemActionRequest request)
    {
        ItemActionProgress progress = access.Progress;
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
                    stashEffect: progress.Selection is { Target.Kind: WorldAccess.Stash }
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
            revision = _session.Snapshot.Revision;
        }

        progress.Sequence = sequence;
        progress.Status = status;
        progress.StashEffect = effect;
        return new ItemActionOutcome(status: status,
                view: Project(access: access, inventory: inventory, revision: revision), stashEffect: effect);
    }

    private ItemActionStatus Choose(ItemActionAccess access, ExternalAccessTarget target, long sequence)
    {
        if (!RunExternalAccess.Allows(current: access.Root, participant: access.Participant, target: target))
        {
            return ItemActionStatus.AccessLost;
        }

        access.Progress.Selection = new ExternalAccessSelection(target: target, token: sequence);
        access.Progress.SelectionLost = false;
        _session.Postures.Reach(survivorId: access.Lease.SurvivorId);
        return ItemActionStatus.Ready;
    }

    private static ItemActionStatus CloseSelection(ItemActionProgress progress, long token)
    {
        if (progress.Selection is not { } selected || token != selected.Token)
        {
            return ItemActionStatus.AccessLost;
        }

        progress.Selection = null;
        progress.SelectionLost = false;
        return ItemActionStatus.Ready;
    }

    private static ItemActionStatus BrowsePage(ItemActionAccess access, BrowsePageRequest browse, long sequence)
    {
        if (access.Progress.Selection is not { Target.Kind: WorldAccess.Stash } selected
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

    private static StashPageEffect? FollowDeposit(ItemActionProgress progress, ItemTransferRequest transfer,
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

    /// <summary>
    /// Publishes the edit of a transfer. A survivor that is down moves only what it carries: an edit that takes
    /// something from another place or puts something there is refused like its other actions.
    /// </summary>
    private ItemActionStatus Commit(ItemActionAccess access, ItemTransferRequest transfer,
            out ItemTransferChange? change)
    {
        change = null;
        ItemActionStatus failure = Prepare(access: access, transfer: transfer, candidate: out RunInventory? candidate,
                site: out LootDropSite? site);
        if (candidate is null)
        {
            return failure;
        }

        if (access.Root.Population.ForLease(lease: access.Lease).IsDown(now: access.Root.ElapsedMilliseconds)
                && !new ItemTransferChange(before: access.Root.Inventory, after: candidate).StaysOn(
                        survivorId: access.Lease.SurvivorId))
        {
            return ItemActionStatus.Rejected;
        }

        return _session.TryEditInventory(edit: (current, _, _) => ReferenceEquals(objA: current,
                objB: access.Root.Inventory) ? candidate : null, change: out change, drop: site,
                survivorId: access.Lease.SurvivorId)
                ? ItemActionStatus.Applied
                : ItemActionStatus.Incompatible;
    }

    private static ItemActionView Project(ItemActionAccess access, RunInventory inventory, long revision)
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
                availability: availability, stashPageCount: selected?.Target.Kind == WorldAccess.Stash
                        ? inventory.StashPageCount : null, sequence: access.Progress.Sequence,
                stashEffect: selected?.Target.Kind == WorldAccess.Stash ? access.Progress.StashEffect : null);
    }

    private static (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability)
            Nearby(ItemActionAccess access)
    {
        ImmutableArray<ExternalAccessTarget> targets = RunExternalAccess.Nearby(current: access.Root,
                participant: access.Participant);
        ItemActionStatus availability = access.Progress.SelectionLost ? ItemActionStatus.AccessLost
                : targets.IsEmpty ? ItemActionStatus.NoTargets : ItemActionStatus.Ready;
        return (targets, availability);
    }

    private static (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability, long selectedToken)
            NearbyWithSelection(ItemActionAccess access)
    {
        (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability) = Nearby(access: access);
        return (targets, availability, access.Progress.Selection?.Token ?? 0);
    }
}
