using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Kind = KingdomZombies.Foundation.Inventory.InventoryFactKind;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Gets the facts of an item for its details: the numbers of the item, and then the weight, the quantity, the
/// durability, the storage and how many items a container holds. The numbers are the damage of a weapon and the
/// stamina that one use of it costs, the armor of a protective piece, and the health and the stamina that a food
/// gives. They come from the rule documents, because the item rows of the host carry none of them. The words come
/// from <see cref="InventoryTexts"/>. It does not touch the engine.
/// </summary>
internal sealed class InventoryItemFacts
{
    /// <summary>
    /// Reads the numbers of all items. <see cref="InventoryFactTables"/> says which rows it refuses.
    /// </summary>
    internal static InventoryItemFacts Read(JsonElement combat, JsonElement food)
    {
        return new InventoryItemFacts(tables: InventoryFactTables.Read(combat: combat, food: food));
    }

    /// <summary>
    /// Gets the numbers of an item id, each only when the item has it: the damage and the stamina of a strike or a
    /// shot of a weapon, the armor of a protective piece, the health and the stamina of a food.
    /// </summary>
    internal ImmutableArray<InventoryFact> Of(string definition)
    {
        return [.. _tables.Select(selector: table => table.GetValueOrDefault(key: definition)).OfType<InventoryFact>()];
    }

    /// <summary>
    /// Gets all facts of an item in the order of its details: the numbers, the weight of the whole stack, the
    /// quantity, the condition, whether it is broken, the storage and the count of its items, each only when the item
    /// has it. A broken item keeps its numbers: they are the numbers of the item, and Broken says that it does not
    /// work now. Contents counts the items that lie directly inside a container.
    /// </summary>
    internal ImmutableArray<InventoryFact> Of(InventoryModelItem item)
    {
        ImmutableArray<InventoryFact>.Builder facts = ImmutableArray.CreateBuilder<InventoryFact>();
        facts.AddRange(items: Of(definition: item.Definition));
        facts.Add(item: new InventoryFact(kind: Kind.Weight,
                value: InventoryFact.Exact(value: item.Weight * item.Quantity)));
        if (item.MaxStack > 1)
        {
            facts.Add(item: Share(kind: Kind.Quantity, amount: item.Quantity, maximum: item.MaxStack));
        }

        if (item.Condition is { } condition && item.MaximumCondition is { } maximum)
        {
            facts.Add(item: Share(kind: Kind.Condition, amount: condition, maximum: maximum));
            if (condition == 0)
            {
                facts.Add(item: new InventoryFact(kind: Kind.Broken));
            }
        }

        if (item.StorageWidth is { } width && item.StorageHeight is { } height)
        {
            facts.Add(item: new InventoryFact(kind: Kind.Storage, value: width.ToString(
                    provider: CultureInfo.InvariantCulture) + " × " + height.ToString(
                            provider: CultureInfo.InvariantCulture)));
        }

        if (item.Contents is { } count)
        {
            facts.Add(item: new InventoryFact(kind: Kind.Contents, value: InventoryFact.Exact(value: count),
                    amount: count));
        }

        return facts.ToImmutable();
    }

    private readonly ImmutableArray<FrozenDictionary<string, InventoryFact>> _tables;

    private InventoryItemFacts(ImmutableArray<FrozenDictionary<string, InventoryFact>> tables)
    {
        _tables = tables;
    }

    private static InventoryFact Share(Kind kind, decimal amount, decimal maximum)
    {
        return new InventoryFact(kind: kind, value: InventoryFact.Exact(value: amount) + " / "
                + InventoryFact.Exact(value: maximum), amount: amount, maximum: maximum);
    }
}
