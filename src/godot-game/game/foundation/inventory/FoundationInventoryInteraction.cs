using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Owns inventory presentation state: the open workspace, the drag, the bag windows and where the player left them.
/// The rules of an item press are <see cref="InventoryInputRules"/>, the reads of committed readback are
/// <see cref="InventoryReadback"/> and the requests built from committed item references are
/// <see cref="InventoryRequests"/>.
/// </summary>
internal sealed class FoundationInventoryInteraction
{
    internal bool Open { get; private set; }
    internal bool External { get; private set; }
    internal InventoryModelPreview? Drag { get; private set; }
    internal IReadOnlyList<InventoryModelWindow> Windows => _windows;

    /// <summary>
    /// Gets or sets the frame that bag windows clamp to instead of the caller's bounds. The workspace sets it to
    /// the panel area; closing or resetting the workspace clears it, while remembered positions keep their delivered
    /// lifetime.
    /// </summary>
    internal InventoryModelRect? Limit { get; set; }

    internal static ImmutableArray<string> Slots { get; } =
    [
        "headwear", "face", "torso-clothing", "legs", "body-armor", "gloves", "boots", "backpack", "belt",
        "cloak", "left-hand", "right-hand",
    ];

    internal void Show(bool external)
    {
        Open = true;
        External |= external;
    }

    internal void Close()
    {
        Open = false;
        External = false;
        Drag = null;
        _windows.Clear();
        _projected = null;
        Limit = null;
    }

    /// <summary>
    /// Records the readback version the open workspace drew, whichever input or readback drew it. Only a draw of the
    /// open workspace records one; closing or resetting forgets it.
    /// </summary>
    internal void Projected(string version)
    {
        _projected = version;
    }

    /// <summary>
    /// Gets whether current readback differs from the drawn version. A closed workspace has drawn nothing, so a
    /// reopened one never treats returning windows as already drawn by an earlier opening.
    /// </summary>
    internal bool Stale(string version)
    {
        return !StringComparer.Ordinal.Equals(x: _projected, y: version);
    }

    internal void Reset()
    {
        Close();
        _positions.Clear();
    }

    internal bool Begin(InventoryModelItem item, bool external, long token, bool split)
    {
        if (!Open || Drag is not null || external && token <= 0)
        {
            return false;
        }

        Drag = new InventoryModelPreview(item: item, external: external, token: token, rotated: item.Location.Rotated,
                amount: null, choosingAmount: split && item.MaxStack > 1 && item.Quantity > 1);
        return true;
    }

    internal void Cancel()
    {
        Drag = null;
    }

    internal bool Rotate()
    {
        if (Drag is not { ChoosingAmount: false, Item.Rotatable: true } drag)
        {
            return false;
        }

        Drag = drag with { Rotated = !drag.Rotated };
        return true;
    }

    internal bool Amount(string text)
    {
        if (Drag is not { ChoosingAmount: true } drag
                || InventoryInputRules.Number(text: text, maximum: drag.Item.Quantity - 1) is not { } amount)
        {
            return false;
        }

        Drag = drag with { Amount = amount, ChoosingAmount = false };
        return true;
    }

    internal InventoryModelPlacement CheckGrid(InventoryModelGrid grid, int x, int y)
    {
        if (Drag is not { ChoosingAmount: false } drag)
        {
            return new InventoryModelPlacement(reason: "Inactive");
        }

        var area = new InventoryModelRect(x: x, y: y, width: drag.Width, height: drag.Height);
        string? reason = x < 0 || y < 0 || x + drag.Width > grid.Width || y + drag.Height > grid.Height
                ? "DoesNotFit" : grid.Ancestors.Contains(item: drag.Item.Id) ? "Cycle"
                        : drag.Item.StorageWidth.HasValue && grid.Ancestors.Length >= 3 ? "Nesting" : null;
        if (reason is not null)
        {
            return new InventoryModelPlacement(reason: reason, area: area);
        }

        ImmutableArray<InventoryModelItem> occupied = [.. grid.Items.Where(predicate: item =>
                (item.Id != drag.Item.Id || drag.Amount.HasValue) && area.Intersects(other: item.Location.Area))];
        if (occupied.IsEmpty)
        {
            var at = new InventoryModelLocation(kind: grid.Kind, gridId: grid.Id, x: x, y: y, rotated: drag.Rotated,
                    width: drag.Width, height: drag.Height);
            return new InventoryModelPlacement(reason: "Ready", area: area, action: InventoryRequests.Place(
                    drag: drag, destination: at, container: grid.Container, token: grid.Token));
        }

        return InventoryRequests.Merge(drag: drag, occupied: occupied, area: area, token: grid.Token);
    }

    internal InventoryModelPlacement CheckSlot(string slot, string owner, string kind, InventoryModelItem? occupied,
            long token)
    {
        if (Drag is not { ChoosingAmount: false } drag)
        {
            return new InventoryModelPlacement(reason: "Inactive");
        }

        bool fits = InventoryInputRules.Compatible(item: drag.Item, slot: slot) && drag.Amount is null;
        if (!fits || occupied is not null && occupied.Id != drag.Item.Id)
        {
            return new InventoryModelPlacement(reason: fits ? "Occupied" : "Incompatible");
        }

        var location = new InventoryModelLocation(kind: kind, targetId: owner, slot: slot);
        return new InventoryModelPlacement(reason: "Ready", action: InventoryRequests.Place(drag: drag,
                destination: location, container: null, token: token));
    }

    /// <summary>
    /// Gets what a release over the ground does. Only a whole item that the survivor carries can be dropped there; for
    /// anything else there is no ground to release it on.
    /// </summary>
    internal InventoryModelPlacement? CheckGround()
    {
        return Drag is { ChoosingAmount: false, External: false, Amount: null } drag
                ? new InventoryModelPlacement(reason: "Ready", action: InventoryRequests.Drop(item: drag.Item)) : null;
    }

    internal InventoryModelCommand? Release(InventoryModelPlacement placement)
    {
        if (Drag?.ChoosingAmount == true)
        {
            return null;
        }

        Drag = null;
        return placement.Action;
    }

    internal ImmutableArray<long> RequestedWindows(bool external, IEnumerable<long> equipped)
    {
        return [.. _windows.Where(predicate: window => window.External == external)
                .Select(selector: window => window.Item.Id).Concat(second: equipped).Distinct()
                .Take(count: FoundationProtocol.MaximumWindowSelectors)];
    }

    internal InventoryModelWindow? OpenBag(InventoryModelItem item, long? parent, bool external,
            InventoryModelRect source, InventoryModelRect bounds)
    {
        if (!Open || item.StorageWidth is null || item.StorageHeight is null
                || !RequestedWindows(external: external, equipped: [item.Id]).Contains(item: item.Id))
        {
            return null;
        }

        int width = Math.Clamp(value: item.StorageWidth.Value * InventoryScreenFrames.Pitch + 28,
                min: MinimumBagWidth, max: 390);
        int height = Math.Clamp(value: item.StorageHeight.Value * InventoryScreenFrames.Pitch + 92, min: 184,
                max: 392);
        InventoryModelRect limit = Limit ?? bounds;
        int right = source.X + source.Width + 8;
        int x = right + width <= limit.X + limit.Width ? right : source.X - width - 8;
        InventoryModelRect start = _positions.GetValueOrDefault(key: item.Id,
                defaultValue: new InventoryModelRect(x: x, y: source.Y, width: width, height: height));
        var window = new InventoryModelWindow(item: item, parent: parent, external: external, frame: Clamp(frame: start,
                bounds: limit));
        _windows.RemoveAll(match: candidate => candidate.Item.Id == item.Id);
        _windows.Add(item: window);
        return window;
    }

    internal InventoryModelWindow? MoveBag(long id, int x, int y, InventoryModelRect bounds)
    {
        InventoryModelWindow? current = _windows.Find(match: window => window.Item.Id == id);
        if (current is null)
        {
            return null;
        }

        InventoryModelRect frame = Clamp(frame: current.Frame with { X = x, Y = y }, bounds: Limit ?? bounds);
        _positions[id] = frame;
        InventoryModelWindow moved = current with { Frame = frame };
        _windows.Remove(item: current);
        _windows.Add(item: moved);
        return moved;
    }

    internal void CloseBag(long id)
    {
        foreach (InventoryModelWindow child in _windows.Where(predicate: window => window.Parent == id).ToArray())
        {
            CloseBag(id: child.Item.Id);
        }

        _windows.RemoveAll(match: window => window.Item.Id == id);
        if (Drag?.Item.Location.GridId == id)
        {
            Cancel();
        }
    }

    internal void AccessLost(bool keepExternal, bool aimedExternal = false)
    {
        _windows.RemoveAll(match: window => window.External);
        if (Drag is { External: true } || aimedExternal)
        {
            Cancel();
        }

        External = keepExternal && Open;
    }

    /// <summary>
    /// A bag window is at least this wide so its header row fits the move grip with the longest container title
    /// (Belt with pouches) and Close bag, each at its themed minimum size, inside the 8 px panel border.
    /// </summary>
    private const int MinimumBagWidth = 352;
    private readonly List<InventoryModelWindow> _windows = [];
    private readonly Dictionary<long, InventoryModelRect> _positions = [];
    private string? _projected;

    private static InventoryModelRect Clamp(InventoryModelRect frame, InventoryModelRect bounds)
    {
        return frame with
        {
            X = Math.Clamp(value: frame.X, min: bounds.X, max: Math.Max(val1: bounds.X,
                    val2: bounds.X + bounds.Width - frame.Width)),
            Y = Math.Clamp(value: frame.Y, min: bounds.Y, max: Math.Max(val1: bounds.Y,
                    val2: bounds.Y + bounds.Height - frame.Height)),
        };
    }
}
