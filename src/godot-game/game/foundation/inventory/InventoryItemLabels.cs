using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// What the inventory tiles show about an item besides its name, without the engine: the group that tints the tile, the
/// condition as a band, a bar and a whole number, the used cells of a storage and the mark of a container that holds
/// items. The player reads the condition as "Durability". The names come from <see cref="InventoryTexts"/>.
/// </summary>
internal static class InventoryItemLabels
{
    /// <summary>Gets the ids of all items in the table.</summary>
    internal static IEnumerable<string> Definitions => _items.Keys;

    /// <summary>Gets the tint group of an item. An unknown item looks like clothing.</summary>
    internal static InventoryItemTint Tint(string definition)
    {
        return _items.GetValueOrDefault(key: definition, defaultValue: InventoryItemTint.Clothing);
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

    /// <summary>Gets the used and all cells of a storage, for example "2 / 4".</summary>
    internal static string Used(InventoryModelGrid grid)
    {
        int used = grid.Items.Sum(selector: item => item.Width * item.Height);
        return used.ToString(provider: CultureInfo.InvariantCulture) + " / "
                + (grid.Width * grid.Height).ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>The most items that the mark of a container tells as a number.</summary>
    private const int MostMarked = 99;

    private static readonly ImmutableDictionary<string, InventoryItemTint> _items =
            new Dictionary<string, InventoryItemTint>(comparer: StringComparer.Ordinal)
            {
                ["IT-01"] = InventoryItemTint.Money,
                ["IT-02"] = InventoryItemTint.Arrows,
                ["IT-03"] = InventoryItemTint.Weapon,
                ["IT-04"] = InventoryItemTint.Weapon,
                ["IT-05"] = InventoryItemTint.Weapon,
                ["IT-06"] = InventoryItemTint.Weapon,
                ["IT-07"] = InventoryItemTint.Weapon,
                ["IT-08"] = InventoryItemTint.Food,
                ["IT-09"] = InventoryItemTint.Food,
                ["IT-10"] = InventoryItemTint.Food,
                ["IT-11"] = InventoryItemTint.Clothing,
                ["IT-12"] = InventoryItemTint.Clothing,
                ["IT-13"] = InventoryItemTint.Clothing,
                ["IT-14"] = InventoryItemTint.Clothing,
                ["IT-15"] = InventoryItemTint.Clothing,
                ["IT-16"] = InventoryItemTint.Clothing,
                ["IT-17"] = InventoryItemTint.Clothing,
                ["IT-18"] = InventoryItemTint.Armor,
                ["IT-19"] = InventoryItemTint.Armor,
                ["IT-20"] = InventoryItemTint.Armor,
                ["IT-21"] = InventoryItemTint.Bags,
                ["IT-22"] = InventoryItemTint.Bags,
                ["IT-23"] = InventoryItemTint.Bags,
                ["IT-24"] = InventoryItemTint.Bags,
                ["IT-25"] = InventoryItemTint.Weapon,
                ["IT-26"] = InventoryItemTint.Weapon,
                ["IT-27"] = InventoryItemTint.Clothing,
                ["IT-28"] = InventoryItemTint.Food,
                ["IT-29"] = InventoryItemTint.Clothing,
                ["IT-30"] = InventoryItemTint.Clothing,
            }.ToImmutableDictionary(keyComparer: StringComparer.Ordinal);
}
