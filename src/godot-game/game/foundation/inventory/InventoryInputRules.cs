using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The rules of the inventory interaction that keep no state: whether an item press is modified, the branch it takes,
/// what a click does, the typed amount and the equipment slots an item fits.
/// </summary>
internal static class InventoryInputRules
{
    /// <summary>
    /// Gets whether the window opens together with a nearby inventory. Interact always asks for one. The own inventory
    /// has it while loot is in reach, so what lies on the ground can be taken up there.
    /// </summary>
    internal static bool ShowsNearby(InputWorkspaceCommand command, IEnumerable<(string kind, string id)> nearby)
    {
        return command is InputWorkspaceCommand.Interact || command is InputWorkspaceCommand.Inventory
                && !Offered(loot: true, nearby: nearby).IsEmpty;
    }

    /// <summary>
    /// Gets the nearby inventories to choose from: all in reach, or only the loot when the window was opened as the own
    /// inventory. A window for people and items alone leaves out the stash, which belongs to the main building.
    /// </summary>
    internal static ImmutableArray<(string kind, string id)> Offered(bool loot,
            IEnumerable<(string kind, string id)> nearby, bool people = false)
    {
        return [.. nearby.Where(predicate: target => (!loot || target.kind is "Pile" or "Corpse")
                && (!people || target.kind is not "Stash"))];
    }

    /// <summary>Gets how many nearby inventories there are to choose from on all pages.</summary>
    /// <param name="loot">Whether the window offers only the loot. Its list has one page.</param>
    /// <param name="people">Whether the window offers only people and items.</param>
    /// <param name="nearby">The targets of the present page.</param>
    /// <param name="total">The number that the host gives for all pages, with the stash.</param>
    internal static int Count(bool loot, bool people, IEnumerable<(string kind, string id)> nearby, int total)
    {
        ImmutableArray<(string kind, string id)> page = [.. nearby];
        return loot ? Offered(loot: true, nearby: page, people: people).Length
                : total - (page.Length - Offered(loot: false, nearby: page, people: people).Length);
    }

    /// <summary>
    /// Gets the inventory that a window opens at once: the only one that it offers. One that the host still holds from
    /// the last window stays only when this window offers it too.
    /// </summary>
    internal static (string kind, string id)? Opening(ImmutableArray<(string kind, string id)> offered, int count,
            (string kind, string id)? held)
    {
        return offered.Length == 1 && count == 1 && !(held is { } present && offered.Contains(item: present))
                ? offered[0] : null;
    }

    /// <summary>
    /// Gets whether an item press is modified. A held button counts even when the platform click carries no modifier
    /// flag, so a physical Ctrl or Shift held across the click still selects a quick move or a split.
    /// </summary>
    internal static bool Modifier(bool flagged, bool held)
    {
        return flagged || held;
    }

    /// <summary>
    /// Chooses what a left or right item press does: a pending request or a stale drawn external token drops it
    /// silently, right opens the menu, and a left press without the quick-move button starts a split or plain
    /// drag press. A quick-move press moves the item to the other inventory: an external item to the survivor, an own
    /// item into an open stash or loot pile. Without such an inventory it equips an own item that is not worn yet in a
    /// free slot. When nothing can move, the press still starts a drag press.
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

        if (press.External || press.ExternalKind is "Stash")
        {
            return InventoryModelItemPressBranch.Quick;
        }

        return press.ExternalKind is "Pile" ? InventoryModelItemPressBranch.Pile
                : press.FreeSlot is not null && !press.Equipped ? InventoryModelItemPressBranch.Equip
                        : InventoryModelItemPressBranch.NoMove;
    }

    /// <summary>
    /// Gets whether a press is the second one of a double click on an item. The system reports the double click from
    /// the time and the place alone, so its first press must also have been a plain click on the same item: a drag or a
    /// quick move can put another item under the pointer.
    /// </summary>
    internal static bool Doubled(bool flagged, long item, InventoryModelItemPress? previous,
            InventoryModelItemClick? click)
    {
        return flagged && previous?.Branch is InventoryModelItemPressBranch.Drag && previous.Item == item
                && click?.Sequence == previous.Sequence;
    }

    /// <summary>
    /// Chooses what a left click does from the item, the branch its press took and whether it completes a double click.
    /// Only a double click without the quick-move and split buttons opens a container or consumes one piece of own
    /// food. A quick-move press that could move nothing reports why at its first click.
    /// </summary>
    internal static InventoryModelItemClickAction Click(InventoryModelItem item, bool external,
            InventoryModelItemPressBranch branch, bool doubled)
    {
        return branch switch
        {
            InventoryModelItemPressBranch.NoMove => InventoryModelItemClickAction.NoMove,
            InventoryModelItemPressBranch.Drag when !doubled => InventoryModelItemClickAction.None,
            InventoryModelItemPressBranch.Drag when item.StorageWidth.HasValue => InventoryModelItemClickAction.Open,
            InventoryModelItemPressBranch.Drag when item.Food && !external => InventoryModelItemClickAction.Consume,
            _ => InventoryModelItemClickAction.None,
        };
    }

    /// <summary>
    /// Gets the reason to report for an own item that could move nowhere: its slots are taken, or no place takes it.
    /// </summary>
    internal static string NoMoveReason(InventoryModelItem item)
    {
        return !Equipped(item: item) && FoundationInventoryInteraction.Slots.Any(predicate: slot =>
                Compatible(item: item, slot: slot)) ? "NoFreeSlot" : "NoDestination";
    }

    /// <summary>Gets the free slot an item goes to, the right hand before the left, or null when none fits.</summary>
    internal static string? FreeSlot(InventoryModelItem item, IEnumerable<string> free)
    {
        return free.Where(predicate: slot => Compatible(item: item, slot: slot))
                .OrderByDescending(keySelector: slot => slot is "right-hand").FirstOrDefault();
    }

    /// <summary>Gets whether an item is worn in an equipment slot.</summary>
    internal static bool Equipped(InventoryModelItem item)
    {
        return item.Location.Kind is "equipment";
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
