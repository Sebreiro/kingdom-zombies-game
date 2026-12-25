namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// One left or right item press as item input read it and the branch it takes: the click's Ctrl and Shift flags
/// beside the held keys, the token the cell was drawn with beside the current authorized external token, the
/// pending request and the external view's kind (null without one), the free own slot an own item fits (null
/// without one) and whether an own item is worn already. The split choice and the branch are derived from these fields
/// on every read, so they cannot disagree with them. The last press is exposed for read-only observation.
/// </summary>
internal sealed record InventoryModelItemPress
{
    internal InventoryModelItemPress(long sequence, long item, bool external, bool right, bool ctrlFlag, bool ctrlHeld,
            bool shiftFlag, bool shiftHeld, long drawnToken, long? externalToken, long? pending,
            bool externalPending, string? externalKind, string? freeSlot, bool equipped)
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
    internal bool Split => InventoryInputRules.Modifier(flagged: ShiftFlag, held: ShiftHeld);
    internal InventoryModelItemPressBranch Branch => InventoryInputRules.PressBranch(press: this);
}
