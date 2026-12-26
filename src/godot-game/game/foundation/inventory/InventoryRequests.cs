using System;
using System.Collections.Immutable;
using System.Text.Json;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the requests of the inventory interaction from committed item references: place, merge, assign, consume,
/// drop, equip, quick transfer, target selection and page browsing. It keeps no state and sends nothing.
/// </summary>
internal static class InventoryRequests
{
    internal static InventoryModelCommand? PageRequest(string text, int current, int total, long token)
    {
        return token > 0 && InventoryInputRules.Number(text: text, maximum: total) is { } page && page != current
                ? new InventoryModelCommand(kind: "browse", request: JsonSerializer.SerializeToElement(
                        value: new { Token = token, Page = page })) : null;
    }

    internal static InventoryModelCommand SelectTarget((string kind, string id) target)
    {
        return new InventoryModelCommand(kind: "select", request: JsonSerializer.SerializeToElement(
                value: new { TargetKind = target.kind, TargetId = target.id }));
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

    /// <summary>
    /// Drops an item into the pile with the id <paramref name="pile"/>, or on the ground without one.
    /// </summary>
    internal static InventoryModelCommand Drop(InventoryModelItem item, string? pile = null)
    {
        return new InventoryModelCommand(kind: "drop", request: JsonSerializer.SerializeToElement(value: new
        {
            Item = Reference(item: item),
            TargetId = pile,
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

    /// <summary>Places a whole own item in an own equipment slot, as a drag onto that slot does.</summary>
    internal static InventoryModelCommand Equip(InventoryModelItem item, string slot, string owner)
    {
        var drag = new InventoryModelPreview(item: item, external: false, token: 0, rotated: item.Location.Rotated,
                amount: null, choosingAmount: false);
        return Place(drag: drag, destination: new InventoryModelLocation(kind: "equipment", targetId: owner,
                slot: slot), container: null, token: 0);
    }

    internal static InventoryModelCommand Place(InventoryModelPreview drag, InventoryModelLocation destination,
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

    internal static InventoryModelPlacement Merge(InventoryModelPreview drag,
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
}
