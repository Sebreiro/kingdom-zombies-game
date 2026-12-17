namespace KingdomZombies.Core.Camp;

/// <summary>One planned equipment change: the slot and the item that moves into it.</summary>
internal sealed record EquipmentChange
{
    /// <summary>Creates a change.</summary>
    internal EquipmentChange(string slot, long itemId)
    {
        Slot = slot;
        ItemId = itemId;
    }

    /// <summary>Gets the equipment slot.</summary>
    internal string Slot { get; }

    /// <summary>Gets the item that moves into the slot.</summary>
    internal long ItemId { get; }
}
