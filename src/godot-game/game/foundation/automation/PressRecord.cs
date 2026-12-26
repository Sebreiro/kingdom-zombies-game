using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Writes the last press and the last click on an item as the frame record shows them.</summary>
internal static class PressRecord
{
    internal static object? Press(InventoryModelItemPress? press)
    {
        return press is null ? null : new
        {
            press.Sequence,
            press.Item,
            press.External,
            Button = press.Right ? "right" : "left",
            press.CtrlFlag,
            press.CtrlHeld,
            press.ShiftFlag,
            press.ShiftHeld,
            press.DrawnToken,
            press.ExternalToken,
            press.Pending,
            press.ExternalPending,
            press.ExternalKind,
            press.FreeSlot,
            press.Equipped,
            Branch = press.Branch switch
            {
                InventoryModelItemPressBranch.Pending => "pending",
                InventoryModelItemPressBranch.Token => "token",
                InventoryModelItemPressBranch.Menu => "menu",
                InventoryModelItemPressBranch.Quick => "quick",
                InventoryModelItemPressBranch.Pile => "pile",
                InventoryModelItemPressBranch.Equip => "equip",
                InventoryModelItemPressBranch.NoMove => "no-move",
                InventoryModelItemPressBranch.Split => "split",
                InventoryModelItemPressBranch.Drag => "drag",
                _ => throw new InvalidOperationException(message: "ITEM_PRESS_BRANCH"),
            }
        };
    }

    internal static object? Click(InventoryModelItemClick? click)
    {
        return click is null ? null : new
        {
            click.Sequence,
            click.Item,
            Action = click.Action switch
            {
                InventoryModelItemClickAction.None => "none",
                InventoryModelItemClickAction.Open => "open",
                InventoryModelItemClickAction.Consume => "consume",
                InventoryModelItemClickAction.NoMove => "no-move",
                _ => throw new InvalidOperationException(message: "ITEM_CLICK_ACTION"),
            }
        };
    }
}
