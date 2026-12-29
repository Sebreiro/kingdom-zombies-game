using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Band = KingdomZombies.Foundation.Inventory.InventoryItemBand;
using Labels = KingdomZombies.Foundation.Inventory.InventoryItemLabels;
using Tint = KingdomZombies.Foundation.Inventory.InventoryItemTint;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the short names, tint groups, condition numbers, cell counts and container marks the inventory tiles show.
/// </summary>
[Trait("Tier", "1")]
public sealed class InventoryItemLabelsTests
{
    /// <summary>The table and the packaged item definitions hold the same items, each with a name of its own.</summary>
    [Fact]
    public void Table_PackagedItems_HasExactlyTheirIds()
    {
        string[] packaged = [.. Footprints().Keys.Order(comparer: StringComparer.Ordinal)];
        packaged.Length.ShouldBe(expected: 30);
        Labels.Definitions.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: packaged);
        packaged.Select(selector: Labels.Short).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: 30);
        packaged.Select(selector: Labels.Short).Intersect(second: packaged, comparer: StringComparer.Ordinal)
                .ShouldBeEmpty();
    }

    /// <summary>A tile that is one cell wide, upright or turned, has room for seven letters.</summary>
    [Fact]
    public void Short_OneCellWideItem_HasAtMostSevenLetters()
    {
        foreach (string id in Footprints().Where(predicate: entry => entry.Value == 1).Select(selector: entry =>
                entry.Key))
        {
            Labels.Short(definition: id).Length.ShouldBeInRange(from: 1, to: 7, customMessage: id);
        }
    }

    /// <summary>Every tint group is used, and an item of each group has the approved name.</summary>
    [Fact]
    public void Tint_KnownItems_FollowsTheApprovedGroups()
    {
        (string id, string name, Tint tint)[] expected = [("IT-01", "Money", Tint.Money), ("IT-02", "Arrows",
                Tint.Arrows), ("IT-05", "Machete", Tint.Weapon), ("IT-10", "Meat", Tint.Food),
            ("IT-15", "Mask", Tint.Clothing), ("IT-18", "Helmet", Tint.Armor), ("IT-24", "Field pack", Tint.Bags),
            ("IT-25", "Hammer", Tint.Weapon), ("IT-26", "Axe", Tint.Weapon), ("IT-28", "Potato", Tint.Food)];
        expected.Select(selector: row => (row.id, Labels.Short(definition: row.id), Labels.Tint(definition: row.id)))
                .ShouldBe(expected: expected);
        Labels.Definitions.Select(selector: Labels.Tint).Distinct().Count().ShouldBe(expected: Enum
                .GetValues<Tint>().Length);
    }

    /// <summary>
    /// A container that holds items has a mark with their count, and "99+" for more than 99. An empty container and
    /// an item without storage, or with a count that is not known, have none.
    /// </summary>
    [Theory]
    [InlineData(1, "1")]
    [InlineData(3, "3")]
    [InlineData(30, "30")]
    [InlineData(99, "99")]
    [InlineData(100, "99+")]
    [InlineData(4096, "99+")]
    [InlineData(0, null)]
    [InlineData(-1, null)]
    [InlineData(null, null)]
    public void Mark_Container_TellsItsItemsOnlyWhenItHoldsSome(int? contents, string? mark)
    {
        Labels.Mark(item: Item(id: "IT-23", width: 2, height: 3) with { Contents = contents }).ShouldBe(
                expected: mark);
    }

    /// <summary>The words of the details for what a container holds.</summary>
    [Theory]
    [InlineData(0, "nothing")]
    [InlineData(1, "1 item")]
    [InlineData(2, "2 items")]
    [InlineData(30, "30 items")]
    public void Held_Count_HasItsWords(int count, string words)
    {
        Labels.Held(count: count).ShouldBe(expected: words);
    }

    /// <summary>An item the table does not know shows its id, so the inventory opens with it.</summary>
    [Fact]
    public void Short_UnknownItem_ShowsItsId()
    {
        Labels.Short(definition: "IT-99").ShouldBe(expected: "IT-99");
        Labels.Tint(definition: "IT-99").ShouldBe(expected: Tint.Clothing);
    }

    /// <summary>The bands end exactly at 60 and 30 percent, and odd values never leave them.</summary>
    [Fact]
    public void Band_Limits_BelongToTheLowerBand()
    {
        (decimal condition, decimal maximum, Band band)[] expected = [(61, 100, Band.Good), (60, 100, Band.Worn),
            (31, 100, Band.Worn), (30, 100, Band.Bad), (0.4m, 100, Band.Bad), (0, 100, Band.Broken),
            (-1, 100, Band.Broken), (250, 200, Band.Good), (120, 200, Band.Worn), (decimal.MaxValue, 1, Band.Good)];
        expected.Select(selector: row => (row.condition, row.maximum,
                Labels.Band(condition: row.condition, maximum: row.maximum))).ShouldBe(expected: expected);
    }

    /// <summary>The bar never leaves its track.</summary>
    [Fact]
    public void Fraction_OddValues_StaysBetweenZeroAndOne()
    {
        Labels.Fraction(condition: 50, maximum: 200).ShouldBe(expected: 0.25m);
        Labels.Fraction(condition: decimal.MaxValue, maximum: 0.1m).ShouldBe(expected: 1);
        Labels.Fraction(condition: -5, maximum: 100).ShouldBe(expected: 0);
        Labels.Fraction(condition: 5, maximum: 0).ShouldBe(expected: 1);
    }

    /// <summary>The number is rounded down, but an item that still works never shows zero.</summary>
    [Fact]
    public void Condition_Fractions_RoundDownButNeverToZero()
    {
        decimal[] conditions = [66.9m, 66, 1.9m, 0.4m, 0];
        conditions.Select(selector: Labels.Condition).ShouldBe(expected: ["66", "66", "1", "1", "0"]);
    }

    /// <summary>The cell count of a storage adds the footprints of its items.</summary>
    [Fact]
    public void Used_CoatStorage_CountsCells()
    {
        InventoryModelItem knife = Item(id: "IT-03", width: 1, height: 2);
        var grid = new InventoryModelGrid(kind: "container", id: 7, width: 2, height: 2, container: null, token: 0,
                items: [knife], ancestors: []);
        Labels.Used(grid: grid).ShouldBe(expected: "2 / 4");
        Labels.Used(grid: grid with { Items = [] }).ShouldBe(expected: "0 / 4");
        Labels.Used(grid: grid with { Items = [knife, Item(id: "IT-08", width: 1, height: 1)] })
                .ShouldBe(expected: "3 / 4");
    }

    /// <summary>Every packaged item id with the shorter side of its footprint.</summary>
    private static Dictionary<string, int> Footprints()
    {
        using var items = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/items.json")));
        return items.RootElement.GetProperty(propertyName: "definitions").EnumerateArray().ToDictionary(
                keySelector: item => item.GetProperty(propertyName: "id").GetString() ?? "",
                elementSelector: item => item.GetProperty(propertyName: "footprint").EnumerateArray()
                        .Min(selector: side => side.GetInt32()), comparer: StringComparer.Ordinal);
    }

    private static InventoryModelItem Item(string id, int width, int height)
    {
        return new InventoryModelItem(id: 1, stamp: "", definition: id, name: id, icon: "", quantity: 1, maxStack: 1,
                weight: 1, condition: null, maximumCondition: null, width: width, height: height, storageWidth: null,
                storageHeight: null, equipmentSlot: "", food: false, rotatable: true,
                location: new InventoryModelLocation(kind: "container"));
    }
}
