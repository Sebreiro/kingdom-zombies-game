using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Kind = KingdomZombies.Foundation.Inventory.InventoryFactKind;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves what the inventory asks the text catalog for, with the shipped catalog.</summary>
[Trait("Tier", "1")]
public sealed class InventoryTextsTests
{
    /// <summary>
    /// A long name has a short one for the tile. An item that the catalog does not know, for example of a newer host,
    /// shows its id, so the inventory opens with it.
    /// </summary>
    [Theory]
    [InlineData("IT-04", "Wooden club", "Club")]
    [InlineData("IT-19", "Improvised body armor", "Light armor")]
    [InlineData("IT-03", "Knife", "Knife")]
    [InlineData("IT-99", "IT-99", "IT-99")]
    [InlineData("", "", "")]
    public void Name_AnyItem_IsNeverMissing(string id, string name, string tile)
    {
        _texts.Name(definition: id).ShouldBe(expected: name);
        _texts.Short(definition: id).ShouldBe(expected: tile);
    }

    /// <summary>Every slot of a survivor has its name.</summary>
    [Fact]
    public void Slot_EverySlot_HasItsName()
    {
        FoundationInventoryInteraction.Slots.Order(comparer: StringComparer.Ordinal).Select(selector: _texts.Slot)
                .ShouldBe(expected: ["Backpack", "Belt", "Body armor", "Boots", "Cloak", "Face", "Gloves", "Headwear",
                    "Left hand", "Legs", "Right hand", "Torso clothing"]);
    }

    /// <summary>An action that was done says nothing. Each refusal has its text, also an unknown one.</summary>
    [Fact]
    public void Blocked_AnyStatus_HasItsText()
    {
        foreach ((string reason, string? text) in new (string, string?)[]
        {
            ("Ready", null),
            ("Accepted", null),
            ("Applied", null),
            ("Consumed", null),
            ("StaleItem", "That item moved. Choose an item from the updated inventory."),
            ("StaleRequest", "That item moved. Choose an item from the updated inventory."),
            ("StaleFood", "That item moved. Choose an item from the updated inventory."),
            ("InvalidFood", "That item moved. Choose an item from the updated inventory."),
            ("AccessLost", "Move closer to a reachable inventory."),
            ("Occupied", "Unequip the current item before replacing it."),
            ("Capacity", "No room in this storage. Make space or choose another stack."),
            ("InvalidPage", "That stash page is unavailable. Choose a page from the updated inventory."),
            ("Cycle", "A container cannot hold itself. Choose another container."),
            ("Nesting", "Container nesting limit reached. Choose a shallower grid."),
            ("Cooldown", "Food cooling down."),
            ("NoFreeSlot", "No free slot for this item."),
            ("NoDestination", "Nothing to move this item to."),
            ("Rejected", "Knocked down. Wait until you stand."),
            ("Shape", "Item does not fit. Rotate it or choose another grid."),
            ("anything else", "Item does not fit. Rotate it or choose another grid."),
        })
        {
            _texts.Blocked(reason: reason).ShouldBe(expected: text, customMessage: reason);
        }
    }

    /// <summary>
    /// The rows of the details: the words stand left and the value with its unit right. A container without items says
    /// so, and one item is no plural.
    /// </summary>
    [Fact]
    public void Row_EachKind_PartsWordsAndValue()
    {
        Facts().Select(selector: _texts.Row).ShouldBe(expected: [("Damage", "18"), ("Stamina", "7 per strike"),
            ("Stamina", "6 per shot"), ("Armor", "20%"), ("Health", "+30"), ("Stamina", "+40"), ("Weight", "0.8 kg"),
            ("Quantity", "2 / 5"), ("Durability", "50 / 100"), ("Broken", ""), ("Storage", "2 × 3"),
            ("Holds", "nothing"), ("Holds", "1 item"), ("Holds", "3 items")]);
        _texts.Lines(facts: Facts()).ShouldBe(expected: ["Damage 18", "Stamina 7 per strike", "Stamina 6 per shot",
            "Armor 20%", "Health +30", "Stamina +40", "Weight 0.8 kg", "Quantity 2 / 5", "Durability 50 / 100",
            "Broken", "Storage 2 × 3", "Holds nothing", "Holds 1 item", "Holds 3 items"]);
    }

    /// <summary>
    /// A language may need two words for the name of a fact and for "Broken". The rows, the kinds and the colour group
    /// stay right, because nothing reads the words.
    /// </summary>
    [Fact]
    public void Row_NamesOfTwoWords_KeepRowsAndColours()
    {
        string[] keys = Kinds();
        var texts = new InventoryTexts(copy: Changed(change: (id, text) => keys.Contains(value: id) ? "Two " + text
                : id is "inventory.fact.broken" ? "Fully broken" : text));
        Facts().Select(selector: texts.Row).ShouldBe(expected: [("Two Damage", "18"), ("Two Stamina", "7 per strike"),
            ("Two Stamina", "6 per shot"), ("Two Armor", "20%"), ("Two Health", "+30"), ("Two Stamina", "+40"),
            ("Two Weight", "0.8 kg"), ("Two Quantity", "2 / 5"), ("Two Durability", "50 / 100"), ("Fully broken", ""),
            ("Two Storage", "2 × 3"), ("Two Holds", "nothing"), ("Two Holds", "1 item"), ("Two Holds", "3 items")]);
        Facts().Where(predicate: fact => fact.Band.HasValue).Select(selector: fact => (fact.Kind, fact.Band))
                .ShouldBe(expected: [(Kind.Condition, InventoryItemBand.Worn)]);
    }

    /// <summary>A language may put the value first. Such a line stays whole.</summary>
    [Fact]
    public void Row_ValueFirst_StaysWhole()
    {
        var texts = new InventoryTexts(copy: Changed(change: (id, text) => id is "inventory.fact.armor"
                ? "{shown}% less harm" : text));
        texts.Row(fact: new InventoryFact(kind: Kind.Armor, value: "20")).ShouldBe(expected: ("20% less harm", ""));
    }

    /// <summary>The numbers of a condition give its colour group. A wrong highest value gives none.</summary>
    [Theory]
    [InlineData(100, 100, InventoryItemBand.Good)]
    [InlineData(60, 100, InventoryItemBand.Worn)]
    [InlineData(30, 100, InventoryItemBand.Bad)]
    [InlineData(0, 100, InventoryItemBand.Broken)]
    [InlineData(5, 0, null)]
    public void Band_Condition_FollowsItsNumbers(int condition, int maximum, object? band)
    {
        new InventoryFact(kind: Kind.Condition, amount: condition, maximum: maximum).Band.ShouldBe(
                expected: (InventoryItemBand?)band);
        new InventoryFact(kind: Kind.Quantity, amount: condition, maximum: maximum).Band.ShouldBeNull();
    }

    private static readonly InventoryTexts _texts = new(copy: Fixture.English);

    /// <summary>Gets the shipped catalog with other texts.</summary>
    private static FoundationCampCopy Changed(Func<string, string, string> change)
    {
        JsonNode root = JsonNode.Parse(json: File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json"))).ShouldNotBeNull();
        foreach (JsonNode row in root[propertyName: "rows"].ShouldNotBeNull().AsArray().OfType<JsonNode>())
        {
            string text = change(arg1: (string?)row[propertyName: "id"] ?? "", arg2: (string?)row[
                    propertyName: "text"] ?? "");
            row[propertyName: "text"] = text;
        }

        return FoundationCampCopy.Parse(catalog: JsonSerializer.SerializeToUtf8Bytes(value: root),
                catalogId: "TXT-01");
    }

    private static string[] Kinds()
    {
        return ["inventory.fact.damage", "inventory.fact.stamina.strike", "inventory.fact.stamina.shot",
            "inventory.fact.armor", "inventory.fact.food.health", "inventory.fact.food.stamina",
            "inventory.fact.weight", "inventory.fact.quantity", "inventory.fact.condition", "inventory.fact.storage",
            "inventory.fact.holds"];
    }

    /// <summary>Gets one fact of each kind, and a container with none, one and three items.</summary>
    private static ImmutableArray<InventoryFact> Facts()
    {
        return
        [
            new(kind: Kind.Damage, value: "18"), new(kind: Kind.StrikeStamina, value: "7"),
            new(kind: Kind.ShotStamina, value: "6"), new(kind: Kind.Armor, value: "20"),
            new(kind: Kind.FoodHealth, value: "30"), new(kind: Kind.FoodStamina, value: "40"),
            new(kind: Kind.Weight, value: "0.8"),
            new(kind: Kind.Quantity, value: "2 / 5", amount: 2, maximum: 5),
            new(kind: Kind.Condition, value: "50 / 100", amount: 50, maximum: 100), new(kind: Kind.Broken),
            new(kind: Kind.Storage, value: "2 × 3"), new(kind: Kind.Contents, value: "0", amount: 0),
            new(kind: Kind.Contents, value: "1", amount: 1), new(kind: Kind.Contents, value: "3", amount: 3),
        ];
    }
}
