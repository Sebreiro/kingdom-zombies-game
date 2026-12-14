using System;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The rules of the inventory interaction that keep no state: whether an item press is modified, the branch it takes,
/// the typed amount and whether an item fits an equipment slot.
/// </summary>
internal static class InventoryInputRules
{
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

    internal static int? Number(string text, int maximum)
    {
        return text.Length is > 0 and <= 10 && text.All(predicate: value => value is >= '0' and <= '9')
                && int.TryParse(s: text, style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                        result: out int amount) && amount >= 1 && amount <= maximum ? amount : null;
    }

    internal static bool Compatible(InventoryModelItem item, string slot)
    {
        return StringComparer.Ordinal.Equals(x: slot, y: item.EquipmentSlot)
                || item.EquipmentSlot is "either-logical-hand" && slot is "left-hand" or "right-hand";
    }
}
