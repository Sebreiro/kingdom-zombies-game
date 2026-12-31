using System;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Gives every text of the inventory from the text catalog: the labels and notices, the names of items and slots, and
/// why an action was refused. It does not touch the engine.
/// </summary>
internal sealed class InventoryTexts
{
    internal InventoryTexts(FoundationCampCopy copy)
    {
        _copy = copy;
    }

    internal string Text(string id)
    {
        return _copy.Text(id: id);
    }

    internal string Format(string id, params ReadOnlySpan<CampCopyArgument> arguments)
    {
        return _copy.Format(id: id, arguments: arguments);
    }

    /// <summary>Gets the full name of an item. An item that the catalog does not know shows its id.</summary>
    internal string Name(string definition)
    {
        return Row(id: "item." + definition + ".name") ?? definition;
    }

    /// <summary>Gets the name of an item on its tile. Only a long name has a short one of its own.</summary>
    internal string Short(string definition)
    {
        return Row(id: "inventory.short." + definition) ?? Name(definition: definition);
    }

    internal string Slot(string slot)
    {
        return _copy.Text(id: "inventory.slot.name." + slot);
    }

    /// <summary>Gets why the host or the grid refused an action, or null for an action that was done.</summary>
    internal string? Blocked(string reason)
    {
        return reason switch
        {
            "Ready" or "Accepted" or "Applied" or "Consumed" => null,
            "StaleItem" or "StaleRequest" or "StaleFood" => _copy.Text(id: "inventory.blocked.moved"),
            "AccessLost" => _copy.Text(id: "inventory.blocked.access"),
            "Occupied" => _copy.Text(id: "inventory.blocked.occupied"),
            "Capacity" => _copy.Text(id: "inventory.blocked.capacity"),
            "InvalidPage" => _copy.Text(id: "inventory.blocked.page"),
            "Cycle" => _copy.Text(id: "inventory.blocked.cycle"),
            "Nesting" => _copy.Text(id: "inventory.blocked.nesting"),
            "Cooldown" => _copy.Text(id: "inventory.blocked.cooldown"),
            "NoFreeSlot" => _copy.Text(id: "inventory.blocked.no-slot"),
            "NoDestination" => _copy.Text(id: "inventory.blocked.no-destination"),
            "Rejected" => _copy.Text(id: "hud.blocked.down"),
            _ => _copy.Text(id: "inventory.blocked.fit"),
        };
    }

    private readonly FoundationCampCopy _copy;

    private string? Row(string id)
    {
        return _copy.Has(id: id) ? _copy.Text(id: id) : null;
    }
}
