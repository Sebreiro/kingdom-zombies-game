using System.Globalization;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// One fact about an item as values and without a word: what it is about and its number. The words come from
/// <see cref="InventoryTexts"/>, so no reader of a fact has to look into a text.
/// </summary>
internal sealed record InventoryFact
{
    internal InventoryFact(InventoryFactKind kind, string value = "", decimal? amount = null, decimal? maximum = null)
    {
        Kind = kind;
        Value = value;
        Amount = amount;
        Maximum = maximum;
    }

    internal InventoryFactKind Kind { get; }

    /// <summary>Gets the number as the player reads it. It is empty for a broken item.</summary>
    internal string Value { get; }

    /// <summary>Gets the condition, the size of a stack or the count of the items inside; else null.</summary>
    internal decimal? Amount { get; }

    /// <summary>Gets the highest condition or the size of a full stack; else null.</summary>
    internal decimal? Maximum { get; }

    /// <summary>Gets the group of a condition, which decides its colour, or null for every other fact.</summary>
    internal InventoryItemBand? Band => Kind is InventoryFactKind.Condition && Amount is { } condition
            && Maximum is { } maximum and > 0 ? InventoryItemLabels.Band(condition: condition, maximum: maximum) : null;

    /// <summary>Writes a number with all its digits and without zeros at its end.</summary>
    internal static string Exact(decimal value)
    {
        return value.ToString(format: "0.############################", provider: CultureInfo.InvariantCulture);
    }
}
