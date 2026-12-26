namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// One left or right item press as item input read it and the branch it takes: whether the click's own flags or a held
/// button ask for a quick move (CtrlFlag, CtrlHeld) or a split (ShiftFlag, ShiftHeld), the token the cell was drawn
/// with beside the current authorized external token, the pending request and the external view's kind (null
/// without one), the free own slot an own item fits (null without one), whether an own item is worn already and
/// whether the press is the second one of a double click on the item. The split choice and the branch are derived from
/// these fields on every read, so they cannot disagree with them. The last press is exposed for read-only observation.
/// The names Ctrl and Shift come from the shipped buttons of the two actions; the player can give them others.
/// </summary>
internal sealed record InventoryModelItemPress
{
    internal InventoryModelItemPress(long sequence, long item, bool external, bool right, bool ctrlFlag, bool ctrlHeld,
            bool shiftFlag, bool shiftHeld, long drawnToken, long? externalToken, long? pending,
            bool externalPending, string? externalKind, string? freeSlot, bool equipped, bool doubled)
    {
        Sequence = sequence;
        Item = item;
        External = external;
        Right = right;
        CtrlFlag = ctrlFlag;
        CtrlHeld = ctrlHeld;
        ShiftFlag = shiftFlag;
        ShiftHeld = shiftHeld;
        DrawnToken = drawnToken;
        ExternalToken = externalToken;
        Pending = pending;
        ExternalPending = externalPending;
        ExternalKind = externalKind;
        FreeSlot = freeSlot;
        Equipped = equipped;
        Doubled = doubled;
    }

    internal long Sequence { get; init; }
    internal long Item { get; init; }
    internal bool External { get; init; }
    internal bool Right { get; init; }
    internal bool CtrlFlag { get; init; }
    internal bool CtrlHeld { get; init; }
    internal bool ShiftFlag { get; init; }
    internal bool ShiftHeld { get; init; }
    internal long DrawnToken { get; init; }
    internal long? ExternalToken { get; init; }
    internal long? Pending { get; init; }
    internal bool ExternalPending { get; init; }
    internal string? ExternalKind { get; init; }
    internal string? FreeSlot { get; init; }
    internal bool Equipped { get; init; }
    internal bool Doubled { get; init; }
    internal bool Split => InventoryInputRules.Modifier(flagged: ShiftFlag, held: ShiftHeld);
    internal InventoryModelItemPressBranch Branch => InventoryInputRules.PressBranch(press: this);
}
