using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// What the inventory tiles show about an item, without the engine: a short name that fits one cell, the group that
/// tints the tile, the condition as a band, a bar and a whole number, the used cells of a storage and the mark of a
/// container that holds items. The player reads the condition as "Durability". The full names come from the item
/// definitions.
/// </summary>
internal static class InventoryItemLabels
{
    /// <summary>Gets the ids of all items in the table.</summary>
    internal static IEnumerable<string> Definitions => _items.Keys;

    /// <summary>Gets the short name of an item. An unknown item shows its id.</summary>
    internal static string Short(string definition)
    {
        return _items.TryGetValue(key: definition, value: out (string name, InventoryItemTint tint) item) ? item.name
                : definition;
    }

    /// <summary>Gets the tint group of an item. An unknown item looks like clothing.</summary>
    internal static InventoryItemTint Tint(string definition)
    {
        return _items.TryGetValue(key: definition, value: out (string name, InventoryItemTint tint) item) ? item.tint
                : InventoryItemTint.Clothing;
    }

    internal static InventoryItemBand Band(decimal condition, decimal maximum)
    {
        return condition <= 0 ? InventoryItemBand.Broken
                : Fraction(condition: condition, maximum: maximum) switch
                {
                    > 0.6m => InventoryItemBand.Good,
                    > 0.3m => InventoryItemBand.Worn,
                    _ => InventoryItemBand.Bad,
                };
    }

    /// <summary>Gets the filled part of the condition bar, from 0 to 1 also for values outside the range.</summary>
    internal static decimal Fraction(decimal condition, decimal maximum)
    {
        return condition <= 0 ? 0 : condition >= maximum ? 1 : condition / maximum;
    }

    /// <summary>Gets the condition as a whole number, rounded down. An item that still works never shows 0.</summary>
    internal static string Condition(decimal condition)
    {
        decimal shown = condition > 0 ? Math.Max(val1: 1, val2: Math.Floor(d: condition)) : 0;
        return shown.ToString(format: "0", provider: CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Gets the text of the mark on the icon of a container that holds items: how many lie directly inside it, and
    /// "99+" for more than 99. An empty container and an item without storage have no mark.
    /// </summary>
    internal static string? Mark(InventoryModelItem item)
    {
        return item.Contents switch
        {
            null or <= 0 => null,
            > MostMarked => MostMarked.ToString(provider: CultureInfo.InvariantCulture) + "+",
            { } count => count.ToString(provider: CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Gets the words for the items that a container holds: "nothing", "1 item" or "3 items".</summary>
    internal static string Held(int count)
    {
        return count switch
        {
            <= 0 => "nothing",
            1 => "1 item",
            _ => count.ToString(provider: CultureInfo.InvariantCulture) + " items",
        };
    }

    /// <summary>Gets the used and all cells of a storage, for example "2 / 4".</summary>
    internal static string Used(InventoryModelGrid grid)
    {
        int used = grid.Items.Sum(selector: item => item.Width * item.Height);
        return used.ToString(provider: CultureInfo.InvariantCulture) + " / "
                + (grid.Width * grid.Height).ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>The most items that the mark of a container tells as a number.</summary>
    private const int MostMarked = 99;

    private static readonly ImmutableDictionary<string, (string name, InventoryItemTint tint)> _items =
            new Dictionary<string, (string name, InventoryItemTint tint)>(comparer: StringComparer.Ordinal)
            {
                ["IT-01"] = ("Money", InventoryItemTint.Money),
                ["IT-02"] = ("Arrows", InventoryItemTint.Arrows),
                ["IT-03"] = ("Knife", InventoryItemTint.Weapon),
                ["IT-04"] = ("Club", InventoryItemTint.Weapon),
                ["IT-05"] = ("Machete", InventoryItemTint.Weapon),
                ["IT-06"] = ("Bat", InventoryItemTint.Weapon),
                ["IT-07"] = ("Bow", InventoryItemTint.Weapon),
                ["IT-08"] = ("Berries", InventoryItemTint.Food),
                ["IT-09"] = ("Fruit", InventoryItemTint.Food),
                ["IT-10"] = ("Meat", InventoryItemTint.Food),
                ["IT-11"] = ("Shirt", InventoryItemTint.Clothing),
                ["IT-12"] = ("Trousers", InventoryItemTint.Clothing),
                ["IT-13"] = ("Coat", InventoryItemTint.Clothing),
                ["IT-14"] = ("Cap", InventoryItemTint.Clothing),
                ["IT-15"] = ("Mask", InventoryItemTint.Clothing),
                ["IT-16"] = ("Gloves", InventoryItemTint.Clothing),
                ["IT-17"] = ("Boots", InventoryItemTint.Clothing),
                ["IT-18"] = ("Helmet", InventoryItemTint.Armor),
                ["IT-19"] = ("Light armor", InventoryItemTint.Armor),
                ["IT-20"] = ("Plated armor", InventoryItemTint.Armor),
                ["IT-21"] = ("Belt", InventoryItemTint.Bags),
                ["IT-22"] = ("Pouch", InventoryItemTint.Bags),
                ["IT-23"] = ("Small pack", InventoryItemTint.Bags),
                ["IT-24"] = ("Field pack", InventoryItemTint.Bags),
                ["IT-25"] = ("Hammer", InventoryItemTint.Weapon),
                ["IT-26"] = ("Axe", InventoryItemTint.Weapon),
                ["IT-27"] = ("Wood", InventoryItemTint.Clothing),
                ["IT-28"] = ("Potato", InventoryItemTint.Food),
                ["IT-29"] = ("Scraps", InventoryItemTint.Clothing),
                ["IT-30"] = ("Cloak", InventoryItemTint.Clothing),
                ["IT-31"] = ("Shield", InventoryItemTint.Armor),
            }.ToImmutableDictionary(keyComparer: StringComparer.Ordinal);
}
