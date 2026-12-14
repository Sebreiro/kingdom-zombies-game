using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Owns inventory presentation state and builds requests from committed item references.</summary>
internal sealed partial class FoundationInventoryInteraction
{
    internal bool Open { get; private set; }
    internal bool External { get; private set; }
    internal InventoryModelPreview? Drag { get; private set; }
    internal IReadOnlyList<InventoryModelWindow> Windows => _windows;

    /// <summary>
    /// Gets or sets the frame that bag windows clamp to instead of the caller's bounds. The camp Stash tab sets it
    /// below its header row; closing or resetting the workspace clears it, while remembered positions keep their
    /// delivered lifetime.
    /// </summary>
    internal InventoryModelRect? Limit { get; set; }

    internal static ImmutableArray<string> Slots { get; } =
    [
        "headwear", "face", "torso-clothing", "legs", "body-armor", "gloves", "boots", "backpack", "belt",
        "left-hand", "right-hand",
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

    /// <summary>
    /// Gets whether an item press is modified. A held key counts even when the platform click carries no modifier
    /// flag, so a physical Ctrl or Shift held across the click still selects quick transfer or a split.
    /// </summary>
    internal static bool Modifier(bool flagged, bool held)
    {
        return flagged || held;
    }

    /// <summary>
    /// Chooses what a left or right item press does: a pending request or a stale drawn external token drops it
    /// silently, right opens the menu, a modified left click quick-transfers when an authorized external view exists
    /// and the item is external or that view is a stash, and every other left click starts a split or plain drag
    /// press. A modified click that falls back names why: no external view, or a deposit into a view that is not a
    /// stash.
    /// </summary>
    internal static InventoryModelItemPressBranch PressBranch(InventoryModelItemPress press)
    {
        if (press.Pending.HasValue)
        {
            return InventoryModelItemPressBranch.Pending;
        }

        if (press.External && press.DrawnToken != press.ExternalToken)
        {
            return InventoryModelItemPressBranch.Token;
        }

        if (press.Right)
        {
            return InventoryModelItemPressBranch.Menu;
        }

        if (!Modifier(flagged: press.CtrlFlag, held: press.CtrlHeld))
        {
            return press.Split ? InventoryModelItemPressBranch.Split : InventoryModelItemPressBranch.Drag;
        }

        return press.ExternalKind is null ? InventoryModelItemPressBranch.NoExternal
                : press.External || press.ExternalKind is "Stash" ? InventoryModelItemPressBranch.Quick
                        : InventoryModelItemPressBranch.NotStash;
    }

    /// <summary>
    /// Identifies every readback view except status by its scope, token and header text, then its rows: the committed
    /// row stamps, or the full row text for nearby. A change to the status view alone never makes a projection stale,
    /// and neither does a camp scope change alone: camp rows carry no stamp and draw nothing in the workspace.
    /// </summary>
    internal static string Version(FoundationRunReadback? readback)
    {
        return string.Join(separator: "|", values: readback?.Views.OrderBy(keySelector: pair => pair.Key,
                comparer: StringComparer.Ordinal).Where(predicate: pair => pair.Key is not ("status" or "camp")).Select(
                        selector: pair => pair.Key + pair.Value.Token.ToString(provider: CultureInfo.InvariantCulture)
                                + pair.Value.Header.GetRawText() + string.Join(separator: ",", values:
                                        pair.Value.Rows.Select(selector: row => pair.Key is "nearby"
                                                ? row.GetRawText() : row.GetProperty(
                                                        propertyName: "Stamp").GetString()))) ?? []);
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
        if (Drag is not { ChoosingAmount: true } drag || Number(text: text, maximum: drag.Item.Quantity - 1)
                is not { } amount)
        {
            return false;
        }

        Drag = drag with { Amount = amount, ChoosingAmount = false };
        return true;
    }

    internal static int? Number(string text, int maximum)
    {
        return text.Length is > 0 and <= 10 && text.All(predicate: value => value is >= '0' and <= '9')
                && int.TryParse(s: text, style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                        result: out int amount) && amount >= 1 && amount <= maximum ? amount : null;
    }

    internal static InventoryModelCommand? PageRequest(string text, int current, int total, long token)
    {
        return token > 0 && Number(text: text, maximum: total) is { } page && page != current
                ? new InventoryModelCommand(kind: "browse", request: JsonSerializer.SerializeToElement(
                        value: new { Token = token, Page = page })) : null;
    }

    internal static ImmutableArray<(string kind, string id)> Nearby(ImmutableArray<JsonElement> rows)
    {
        return [.. rows.Select(selector: row => (Text(row: row, field: "Kind"), Text(row: row, field: "Id")))];
    }

    internal static (string kind, string id) ExternalTarget(JsonElement header)
    {
        return (Text(row: header, field: "Kind"), Text(row: header, field: "TargetId"));
    }

    internal static InventoryModelCommand SelectTarget((string kind, string id) target)
    {
        return new InventoryModelCommand(kind: "select", request: JsonSerializer.SerializeToElement(
                value: new { TargetKind = target.kind, TargetId = target.id }));
    }

    internal static (ImmutableArray<(int x, int y)> cells, int more)? DepositHighlight(
            JsonElement header, (string kind, string id) target, long sequence)
    {
        JsonElement effect = header.GetProperty(propertyName: "Effect");
        if (sequence <= 0 || target.kind is not "Stash" || ExternalTarget(header: header) != target
                || effect.ValueKind != JsonValueKind.Object
                || effect.GetProperty(propertyName: "Sequence").GetInt64() != sequence
                || effect.GetProperty(propertyName: "PageNumber").GetInt32()
                        != header.GetProperty(propertyName: "Page").GetInt32())
        {
            return null;
        }

        int width = header.GetProperty(propertyName: "Width").GetInt32();
        int height = header.GetProperty(propertyName: "Height").GetInt32();
        byte[]? mask = FoundationProtocol.ReadStashEffectMask(body: header, effect: effect);
        if (mask is null)
        {
            return null;
        }

        ImmutableArray<(int x, int y)> cells = [.. Enumerable.Range(start: 0, count: width * height)
                .Where(predicate: index => (mask[index / 8] & (1 << (index % 8))) != 0)
                .Select(selector: index => (x: index % width, y: index / width))];
        return (cells, effect.GetProperty(propertyName: "MorePages").GetInt32());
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
            return new InventoryModelPlacement(reason: "Ready", area: area, action: Place(drag: drag, destination: at,
                    container: grid.Container, token: grid.Token));
        }

        return Merge(drag: drag, occupied: occupied, area: area, token: grid.Token);
    }

    internal InventoryModelPlacement CheckSlot(string slot, string owner, string kind, InventoryModelItem? occupied,
            long token)
    {
        if (Drag is not { ChoosingAmount: false } drag)
        {
            return new InventoryModelPlacement(reason: "Inactive");
        }

        bool fits = Compatible(item: drag.Item, slot: slot) && drag.Amount is null;
        if (!fits || occupied is not null && occupied.Id != drag.Item.Id)
        {
            return new InventoryModelPlacement(reason: fits ? "Occupied" : "Incompatible");
        }

        var location = new InventoryModelLocation(kind: kind, targetId: owner, slot: slot);
        return new InventoryModelPlacement(reason: "Ready", action: Place(drag: drag, destination: location,
                container: null, token: token));
    }

    internal static bool Compatible(InventoryModelItem item, string slot)
    {
        return StringComparer.Ordinal.Equals(x: slot, y: item.EquipmentSlot)
                || item.EquipmentSlot is "either-logical-hand" && slot is "left-hand" or "right-hand";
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

    internal static InventoryModelCommand Assign(InventoryModelItem item, int slot)
    {
        return new InventoryModelCommand(kind: "assign", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: item),
            Slot = slot,
        }));
    }

    internal static InventoryModelCommand Consume(InventoryModelItem item)
    {
        return new InventoryModelCommand(kind: "food", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: item),
            QuickSlot = (int?)null,
        }));
    }

    internal static InventoryModelCommand Drop(InventoryModelItem item)
    {
        return new InventoryModelCommand(kind: "drop", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: item),
            TargetId = (string?)null,
        }));
    }

    internal static InventoryModelCommand Quick(InventoryModelItem item, long token, bool deposit)
    {
        return new InventoryModelCommand(kind: "quick", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: item),
            Token = token,
            Deposit = deposit,
        }));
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

        int width = Math.Clamp(value: item.StorageWidth.Value * 32 + 28, min: MinimumBagWidth, max: 390);
        int height = Math.Clamp(value: item.StorageHeight.Value * 32 + 92, min: 184, max: 392);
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

    internal static InventoryModelItem ReadItem(JsonElement row)
    {
        JsonElement position = row.GetProperty(propertyName: "Location");
        var location = new InventoryModelLocation(kind: Text(row: position, field: "Kind"), targetId: Text(
                row: position, field: "TargetId"), slot: Text(row: position, field: "Slot"),
                gridId: Integer(row: position, field: "GridId"), x: (int?)Integer(row: position, field: "X"),
                y: (int?)Integer(row: position, field: "Y"), rotated: Flag(row: position, field: "Rotated"),
                width: (int?)Integer(row: position, field: "Width"), height: (int?)Integer(
                        row: position, field: "Height"));
        int quantity = row.GetProperty(propertyName: "Quantity").GetInt32();
        int maximum = row.GetProperty(propertyName: "MaxStack").GetInt32();
        decimal weight = row.GetProperty(propertyName: "WeightKilograms").GetDecimal();
        int width = row.GetProperty(propertyName: "FootprintWidth").GetInt32();
        int height = row.GetProperty(propertyName: "FootprintHeight").GetInt32();
        int? storageWidth = (int?)Integer(row: row, field: "StorageWidth");
        int? storageHeight = (int?)Integer(row: row, field: "StorageHeight");
        return new InventoryModelItem(id: row.GetProperty(propertyName: "Id").GetInt64(),
                stamp: Text(row: row, field: "Stamp"),
                definition: Text(row: row, field: "DefinitionId"), name: Text(row: row, field: "Name"),
                icon: Text(row: row, field: "CanonicalIcon"), quantity: quantity, maxStack: maximum, weight: weight,
                condition: Decimal(row: row, field: "Condition"), maximumCondition: Decimal(row: row,
                        field: "MaximumCondition"), width: width, height: height, storageWidth: storageWidth,
                storageHeight: storageHeight,
                equipmentSlot: Text(row: row, field: "EquipmentSlot"), food: Flag(row: row, field: "Food"),
                rotatable: Flag(row: row, field: "Rotatable"), location: location);
    }

    /// <summary>
    /// A bag window is at least this wide so its header row fits the move grip with the longest container title
    /// (Belt with pouches) and Close bag, each at its themed minimum size, inside the 8 px panel border.
    /// </summary>
    private const int MinimumBagWidth = 352;
    private readonly List<InventoryModelWindow> _windows = [];
    private readonly Dictionary<long, InventoryModelRect> _positions = [];
    private string? _projected;

    private static InventoryModelCommand Place(InventoryModelPreview drag, InventoryModelLocation destination,
            InventoryModelItem? container, long token)
    {
        return new InventoryModelCommand(kind: "place", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: drag.Item),
            Token = Token(drag: drag, token: token),
            Destination = new
            {
                destination.Kind,
                destination.TargetId,
                destination.Slot,
                destination.GridId,
                destination.X,
                destination.Y,
                Rotated = destination.GridId.HasValue ? destination.Rotated : (bool?)null,
            },
            Container = container is null ? null : Reference(item: container),
            Amount = drag.Amount,
        }));
    }

    private static InventoryModelPlacement Merge(InventoryModelPreview drag,
            ImmutableArray<InventoryModelItem> occupied, InventoryModelRect area, long token)
    {
        if (occupied.Length != 1 || occupied[0] is not { } target || target.Id == drag.Item.Id
                || !StringComparer.Ordinal.Equals(x: target.Definition, y: drag.Item.Definition)
                || target.Condition != drag.Item.Condition
                || target.StorageWidth.HasValue || target.MaxStack < 2)
        {
            return new InventoryModelPlacement(reason: "DoesNotFit", area: area);
        }

        if (target.Quantity >= target.MaxStack)
        {
            return new InventoryModelPlacement(reason: "Capacity", area: area);
        }

        var command = new InventoryModelCommand(kind: "merge", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: drag.Item),
            Token = Token(drag: drag, token: token),
            Target = Reference(item: target),
            Amount = drag.Amount,
        }));
        return new InventoryModelPlacement(reason: "Ready", area: area, action: command);
    }

    private static long? Token(InventoryModelPreview drag, long token)
    {
        return token > 0 ? token : drag.External ? drag.Token : null;
    }

    private static object Reference(InventoryModelItem item)
    {
        return new { item.Id, item.Stamp };
    }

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

    private static string Text(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value) ? value.GetString() ?? "" : "";
    }

    private static long? Integer(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number ? value.GetInt64() : null;
    }

    private static decimal? Decimal(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number ? value.GetDecimal() : null;
    }

    private static bool Flag(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.True;
    }
}
