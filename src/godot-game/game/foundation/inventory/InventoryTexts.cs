using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp;
using Kind = KingdomZombies.Foundation.Inventory.InventoryFactKind;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Gives every text of the inventory from the text catalog: the labels and notices, the names of items and slots, the
/// words of the facts and why an action was refused. It does not touch the engine.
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
        return Known(id: "item." + definition + ".name") ?? definition;
    }

    /// <summary>Gets the name of an item on its tile. Only a long name has a short one of its own.</summary>
    internal string Short(string definition)
    {
        return Known(id: "inventory.short." + definition) ?? Name(definition: definition);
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
            "StaleItem" or "StaleRequest" or "StaleFood" or "InvalidFood" => _copy.Text(id: "inventory.blocked.moved"),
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

    /// <summary>Gets each fact as one line, for example "Durability 80 / 160".</summary>
    internal ImmutableArray<string> Lines(ImmutableArray<InventoryFact> facts)
    {
        return [.. facts.Select(selector: Line)];
    }

    /// <summary>Gets the details of an item as one text: its name, and then one fact in each line.</summary>
    internal string Details(string name, ImmutableArray<InventoryFact> facts)
    {
        return string.Join(separator: "\n", values: Lines(facts: facts).Insert(index: 0, item: name));
    }

    /// <summary>
    /// Gets the line of a fact in two parts for a row with two ends: the words in front of the value, and the value
    /// with everything that touches or follows it. The catalog says where the value begins, so the words can be as
    /// many as a language needs. A line without words in front of the value has only a name.
    /// </summary>
    internal (string Name, string Value) Row(InventoryFact fact)
    {
        string line = Line(fact: fact);
        int lead = fact.Kind is Kind.Broken ? 0 : _copy.Lead(id: Id(kind: fact.Kind));
        int space = lead == 0 ? -1 : line.LastIndexOf(value: ' ', startIndex: lead - 1);
        return space > 0 ? (line[..space], line[(space + 1)..]) : (line, "");
    }

    private readonly FoundationCampCopy _copy;

    private static string Id(Kind kind)
    {
        return kind switch
        {
            Kind.Damage => "inventory.fact.damage",
            Kind.StrikeStamina => "inventory.fact.stamina.strike",
            Kind.ShotStamina => "inventory.fact.stamina.shot",
            Kind.Armor => "inventory.fact.armor",
            Kind.FoodHealth => "inventory.fact.food.health",
            Kind.FoodStamina => "inventory.fact.food.stamina",
            Kind.Weight => "inventory.fact.weight",
            Kind.Quantity => "inventory.fact.quantity",
            Kind.Condition => "inventory.fact.condition",
            Kind.Broken => "inventory.fact.broken",
            Kind.Storage => "inventory.fact.storage",
            Kind.Contents => "inventory.fact.holds",
            _ => throw new InvalidOperationException(message: "INVENTORY_FACT_KIND"),
        };
    }

    private string Line(InventoryFact fact)
    {
        string id = Id(kind: fact.Kind);
        return fact.Kind switch
        {
            Kind.Broken => _copy.Text(id: id),
            Kind.Quantity => _copy.Format(id: id, arguments: [CampCopyArgument.Integer(name: "number",
                    value: (long)(fact.Amount ?? 0)), CampCopyArgument.Integer(name: "total",
                            value: (long)(fact.Maximum ?? 0))]),
            Kind.Contents => Shown(id: id, value: Held(count: (long)(fact.Amount ?? 0))),
            _ => Shown(id: id, value: fact.Value),
        };
    }

    /// <summary>Gets the words for the items that a container holds: "nothing", "1 item" or "3 items".</summary>
    private string Held(long count)
    {
        return count <= 0 ? _copy.Text(id: "inventory.value.nothing")
                : _copy.Format(id: "inventory.value.items", arguments: CampCopyArgument.Integer(name: "count",
                        value: count));
    }

    private string Shown(string id, string value)
    {
        return _copy.Format(id: id, arguments: CampCopyArgument.Label(name: "shown", value: value));
    }

    private string? Known(string id)
    {
        return _copy.Has(id: id) ? _copy.Text(id: id) : null;
    }
}
