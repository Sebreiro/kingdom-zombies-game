using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Kind = KingdomZombies.Foundation.Inventory.InventoryFactKind;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the text that an item shows under the pointer (specification 17.9): the damage and the stamina cost of a
/// weapon, the armor of a protective piece and the health and the stamina of a food are the numbers that the host
/// plays with, and a broken item keeps them. The wear of an item is its "Durability", and a container tells how many
/// items it holds.
/// </summary>
[Trait("Tier", "1")]
public sealed class InventoryItemFactsTests
{
    /// <summary>
    /// Every weapon shows the damage and the stamina cost of the host, every armor piece its share of the host and
    /// every food what the host gives for it. The bow, the only weapon without a reach, costs its stamina per shot,
    /// every other weapon per strike. No other of the 30 items shows a number line.
    /// </summary>
    [Fact]
    public void Lines_EveryItem_AreTheNumbersOfTheHost()
    {
        RunDefinitions host = RunDefinitions.Default;
        InventoryItemFacts facts = Packaged();
        foreach (string id in host.Items.Keys)
        {
            string[] expected = [];
            if (host.Combat.Weapons.TryGetValue(key: id, value: out AttackDefinition? weapon))
            {
                expected =
                [
                    FormattableString.Invariant(formattable: $"Damage {weapon.Damage:0.###}"),
                    FormattableString.Invariant(formattable: $"Stamina {weapon.Stamina:0.###} per ")
                            + (weapon.Reach is null ? "shot" : "strike"),
                ];
            }
            else if (host.Combat.ArmorByItem.TryGetValue(key: id, value: out ArmorDefinition? armor))
            {
                expected = [FormattableString.Invariant(formattable: $"Armor {armor.Reduction * 100:0.###}%")];
            }
            else if (host.Food.TryGetValue(key: id, value: out FoodNutrition? food))
            {
                expected =
                [
                    FormattableString.Invariant(formattable: $"Health +{food.Health:0.###}"),
                    FormattableString.Invariant(formattable: $"Stamina +{food.Stamina:0.###}"),
                ];
            }

            Lines(facts: facts, id: id).ToArray().ShouldBe(expected: expected, customMessage: id);
        }

        host.Items.Count.ShouldBe(expected: 30);
        host.Items.Keys.Count(predicate: id => Lines(facts: facts, id: id).IsEmpty).ShouldBe(expected: 16);
    }

    /// <summary>The numbers of the approved balance: seven weapons, three armor pieces and four foods.</summary>
    [Theory]
    [InlineData("IT-03", "Damage 10", "Stamina 4 per strike")]
    [InlineData("IT-04", "Damage 18", "Stamina 7 per strike")]
    [InlineData("IT-05", "Damage 26", "Stamina 8 per strike")]
    [InlineData("IT-06", "Damage 32", "Stamina 10 per strike")]
    [InlineData("IT-07", "Damage 22", "Stamina 6 per shot")]
    [InlineData("IT-25", "Damage 14", "Stamina 5 per strike")]
    [InlineData("IT-26", "Damage 22", "Stamina 8 per strike")]
    [InlineData("IT-18", "Armor 10%")]
    [InlineData("IT-19", "Armor 20%")]
    [InlineData("IT-20", "Armor 40%")]
    [InlineData("IT-08", "Health +8", "Stamina +15")]
    [InlineData("IT-09", "Health +15", "Stamina +25")]
    [InlineData("IT-10", "Health +30", "Stamina +40")]
    [InlineData("IT-28", "Health +8", "Stamina +15")]
    public void Lines_WeaponArmorOrFood_HasItsNumbers(string id, params string[] lines)
    {
        Lines(facts: Packaged(), id: id).ShouldBe(expected: lines);
    }

    /// <summary>
    /// The whole text: the name, then the number lines, the weight of the whole stack, the quantity, the durability
    /// and the storage, each only when the item has it.
    /// </summary>
    [Fact]
    public void Details_HaveTheirLinesInOrder()
    {
        Text(name: "Hammer", id: "IT-25", weight: 0.8m, condition: (150, 150)).ShouldBe(
                expected: "Hammer\nDamage 14\nStamina 5 per strike\nWeight 0.8 kg\nDurability 150 / 150");
        Text(name: "Bow", id: "IT-07", weight: 0.9m, condition: (80, 160)).ShouldBe(
                expected: "Bow\nDamage 22\nStamina 6 per shot\nWeight 0.9 kg\nDurability 80 / 160");
        Text(name: "Body armor", id: "IT-19", weight: 3, condition: (99.5m, 100)).ShouldBe(
                expected: "Body armor\nArmor 20%\nWeight 3 kg\nDurability 99.5 / 100");
        Text(name: "Meat", id: "IT-10", weight: 0.3m, stack: (2, 5)).ShouldBe(
                expected: "Meat\nHealth +30\nStamina +40\nWeight 0.6 kg\nQuantity 2 / 5");
        Text(name: "Arrows", id: "IT-02", weight: 0.03m, stack: (12, 30)).ShouldBe(
                expected: "Arrows\nWeight 0.36 kg\nQuantity 12 / 30");
        Text(name: "Coat", id: "IT-13", weight: 1, storage: (2, 3)).ShouldBe(
                expected: "Coat\nWeight 1 kg\nStorage 2 × 3");
        Text(name: "Unknown", id: "IT-99", weight: 1).ShouldBe(expected: "Unknown\nWeight 1 kg");
    }

    /// <summary>A broken weapon and a broken armor piece keep their numbers, and the last line says "Broken".</summary>
    [Fact]
    public void Details_BrokenItem_KeepsItsNumbers()
    {
        Text(name: "Wooden club", id: "IT-04", weight: 1.2m, condition: (0, 150)).ShouldBe(
                expected: "Wooden club\nDamage 18\nStamina 7 per strike\nWeight 1.2 kg\nDurability 0 / 150\nBroken");
        Text(name: "Body armor", id: "IT-19", weight: 3, condition: (0, 100)).ShouldBe(
                expected: "Body armor\nArmor 20%\nWeight 3 kg\nDurability 0 / 100\nBroken");
    }

    /// <summary>
    /// A container tells after its storage how many items lie directly inside it. An item whose count is not known
    /// keeps its storage line alone.
    /// </summary>
    [Theory]
    [InlineData(0, "\nHolds nothing")]
    [InlineData(1, "\nHolds 1 item")]
    [InlineData(3, "\nHolds 3 items")]
    [InlineData(30, "\nHolds 30 items")]
    [InlineData(null, "")]
    public void Details_Container_TellsWhatItHolds(int? contents, string line)
    {
        Text(name: "Small backpack", id: "IT-23", weight: 0.8m, storage: (4, 4), contents: contents).ShouldBe(
                expected: "Small backpack\nWeight 0.8 kg\nStorage 4 × 4" + line);
    }

    /// <summary>
    /// The player reads "Durability", never "Condition": no item of the game has that word in its details, whatever
    /// it has, and an item that wears out names its durability.
    /// </summary>
    [Fact]
    public void Details_EveryItem_SayDurabilityAndNeverCondition()
    {
        foreach (string id in RunDefinitions.Default.Items.Keys)
        {
            string text = Text(name: id, id: id, weight: 1, stack: (2, 5), condition: (40, 120), storage: (2, 2),
                    contents: 1);
            text.ShouldNotContain(expected: "condition", caseSensitivity: Case.Insensitive, customMessage: id);
            text.ShouldContain(expected: "\nDurability 40 / 120\n", customMessage: id);
        }
    }

    /// <summary>
    /// A number has no zeros at its end. An item that several tables name shows its lines in the order of the
    /// details: damage, stamina cost, armor, and then what it gives as a food. An attack with a projectile is a
    /// shot. The rows of the fists and the spit name no item and give no line.
    /// </summary>
    [Fact]
    public void Lines_MadeUpDocument_ShowExactNumbers()
    {
        InventoryItemFacts facts = Read(combat: """
                {"attacks":[{"itemRef":null,"damage":3,"staminaCost":3,"projectile":null},
                {"itemRef":"a","damage":7.50,"staminaCost":2.50,"projectile":null},
                {"itemRef":"e","damage":4,"staminaCost":0,"projectile":"arrow"},
                {"itemRef":null,"damage":4,"staminaCost":6,"projectile":"spit"}],
                "armor":[{"itemRef":"a","reductionFraction":0.125},{"itemRef":"b","reductionFraction":1},
                {"itemRef":"c","reductionFraction":0.20},{"itemRef":"d","reductionFraction":0}]}
                """, food: """
                {"food":[{"itemRef":"a","health":1.50,"stamina":0},{"itemRef":"f","health":0,"stamina":12.250}]}
                """);
        Lines(facts: facts, id: "a").ShouldBe(expected: ["Damage 7.5", "Stamina 2.5 per strike", "Armor 12.5%",
            "Health +1.5", "Stamina +0"]);
        Lines(facts: facts, id: "b").ShouldBe(expected: ["Armor 100%"]);
        Lines(facts: facts, id: "c").ShouldBe(expected: ["Armor 20%"]);
        Lines(facts: facts, id: "d").ShouldBe(expected: ["Armor 0%"]);
        Lines(facts: facts, id: "e").ShouldBe(expected: ["Damage 4", "Stamina 0 per shot"]);
        Lines(facts: facts, id: "f").ShouldBe(expected: ["Health +0", "Stamina +12.25"]);
        Lines(facts: facts, id: "").ShouldBeEmpty();
    }

    /// <summary>
    /// A fact is a kind with its value and no text. An item that has everything has the facts in the order of the
    /// details. A condition and a stack carry both of their numbers, and only a condition has a colour group.
    /// </summary>
    [Fact]
    public void Of_ItemWithEverything_HasKindsAndValues()
    {
        InventoryModelItem item = Item(id: "IT-07", weight: 0.45m, stack: (2, 5), condition: (0, 160),
                storage: (2, 3), contents: 4);
        Packaged().Of(item: item).ShouldBe(expected:
        [
            new InventoryFact(kind: Kind.Damage, value: "22"), new InventoryFact(kind: Kind.ShotStamina, value: "6"),
            new InventoryFact(kind: Kind.Weight, value: "0.9"),
            new InventoryFact(kind: Kind.Quantity, value: "2 / 5", amount: 2, maximum: 5),
            new InventoryFact(kind: Kind.Condition, value: "0 / 160", amount: 0, maximum: 160),
            new InventoryFact(kind: Kind.Broken), new InventoryFact(kind: Kind.Storage, value: "2 × 3"),
            new InventoryFact(kind: Kind.Contents, value: "4", amount: 4),
        ]);
        Packaged().Of(definition: "IT-04").ShouldBe(expected: [new InventoryFact(kind: Kind.Damage, value: "18"),
            new InventoryFact(kind: Kind.StrikeStamina, value: "7")]);
        Packaged().Of(definition: "IT-19").ShouldBe(expected: [new InventoryFact(kind: Kind.Armor, value: "20")]);
        Packaged().Of(definition: "IT-10").ShouldBe(expected: [new InventoryFact(kind: Kind.FoodHealth, value: "30"),
            new InventoryFact(kind: Kind.FoodStamina, value: "40")]);
        Packaged().Of(definition: "IT-01").ShouldBeEmpty();
    }

    /// <summary>A document without one of its tables is refused by the name of the table.</summary>
    [Theory]
    [InlineData("[]", NoFood, "attacks")]
    [InlineData("7", NoFood, "attacks")]
    [InlineData("null", NoFood, "attacks")]
    [InlineData("{}", NoFood, "attacks")]
    [InlineData("{\"attacks\":{},\"armor\":[]}", NoFood, "attacks")]
    [InlineData("{\"attacks\":[]}", NoFood, "armor")]
    [InlineData("{\"attacks\":[],\"armor\":7}", NoFood, "armor")]
    [InlineData(NoCombat, "[]", "food")]
    [InlineData(NoCombat, "null", "food")]
    [InlineData(NoCombat, "{}", "food")]
    [InlineData(NoCombat, "{\"food\":{}}", "food")]
    public void Read_MissingTable_IsRefused(string combat, string food, string table)
    {
        Refused(combat: combat, food: food).ShouldBe(expected: "INVENTORY_FACTS " + table);
    }

    /// <summary>
    /// A wrong row is refused by the name of its table and its number, counted from 0, for each number that the
    /// details read: the damage and the stamina cost of an attack, the share of an armor piece, the health and the
    /// stamina of a food.
    /// </summary>
    [Theory]
    [InlineData("7")]
    [InlineData("{\"NUMBER\":7}")]
    [InlineData("{\"itemRef\":\"\",\"NUMBER\":7}")]
    [InlineData("{\"itemRef\":7,\"NUMBER\":7}")]
    [InlineData("{\"itemRef\":\"b\"}")]
    [InlineData("{\"itemRef\":null}")]
    [InlineData("{\"itemRef\":\"b\",\"NUMBER\":\"7\"}")]
    [InlineData("{\"itemRef\":\"b\",\"NUMBER\":1e400}")]
    [InlineData("{\"itemRef\":\"a\",\"NUMBER\":7}")]
    public void Read_WrongRow_IsRefused(string row)
    {
        (string Table, string Number, string Others)[] numbers =
        [
            ("attacks", "damage", "\"staminaCost\":1,\"projectile\":null"),
            ("attacks", "staminaCost", "\"damage\":1,\"projectile\":null"),
            ("armor", "reductionFraction", ""),
            ("food", "health", "\"stamina\":1"),
            ("food", "stamina", "\"health\":1"),
        ];
        foreach ((string table, string number, string others) in numbers)
        {
            string rows = "[" + string.Join(separator: ",", values: new[] { "{\"itemRef\":\"a\",\"NUMBER\":1}", row }
                    .Select(selector: text => With(row: text.Replace(oldValue: "NUMBER", newValue: number,
                            comparisonType: StringComparison.Ordinal), others: others))) + "]";
            string combat = table is "attacks" ? "{\"attacks\":" + rows + ",\"armor\":[]}"
                    : table is "armor" ? "{\"attacks\":[],\"armor\":" + rows + "}" : NoCombat;
            string food = table is "food" ? "{\"food\":" + rows + "}" : NoFood;
            Refused(combat: combat, food: food).ShouldBe(expected: "INVENTORY_FACTS " + table + " 1",
                    customMessage: table + " " + number);
        }
    }

    /// <summary>
    /// An attack row tells whether it is a shot: its projectile is null or a name. A row without that member, or with
    /// another value, is refused.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData(",\"projectile\":\"\"")]
    [InlineData(",\"projectile\":7")]
    [InlineData(",\"projectile\":false")]
    [InlineData(",\"projectile\":{}")]
    public void Read_AttackWithoutProjectileRule_IsRefused(string projectile)
    {
        Refused(combat: "{\"attacks\":[{\"itemRef\":\"a\",\"damage\":1,\"staminaCost\":1" + projectile
                + "}],\"armor\":[]}", food: NoFood).ShouldBe(expected: "INVENTORY_FACTS attacks 0");
    }

    /// <summary>A share that is too large to be shown in percent is refused, and the same damage is not.</summary>
    [Fact]
    public void Read_ShareTooLarge_IsRefused()
    {
        Refused(combat: """{"attacks":[],"armor":[{"itemRef":"a","reductionFraction":7.9e28}]}""", food: NoFood)
                .ShouldBe(expected: "INVENTORY_FACTS armor 0");
        Read(combat: """
                {"attacks":[{"itemRef":"a","damage":7.9e28,"staminaCost":1,"projectile":null}],"armor":[]}
                """, food: NoFood).Of(definition: "a").Select(selector: fact => fact.Value).ShouldBe(expected:
                        ["79000000000000000000000000000", "1"]);
    }

    private const string NoCombat = "{\"attacks\":[],\"armor\":[]}";
    private const string NoFood = "{\"food\":[]}";

    private static readonly InventoryTexts _texts = new(copy: Fixture.English);

    private static InventoryItemFacts Packaged()
    {
        return Read(combat: Document(file: "combat.json"), food: Document(file: "food-wildlife.json"));
    }

    private static string Document(string file)
    {
        return File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config", path3: file));
    }

    private static InventoryItemFacts Read(string combat, string food)
    {
        using var fights = JsonDocument.Parse(json: combat);
        using var meals = JsonDocument.Parse(json: food);
        return InventoryItemFacts.Read(combat: fights.RootElement, food: meals.RootElement);
    }

    private static string Refused(string combat, string food)
    {
        return Should.Throw<InvalidDataException>(actual: () => Read(combat: combat, food: food)).Message;
    }

    /// <summary>Adds the other members that a row of its table needs to a row that is an object.</summary>
    private static string With(string row, string others)
    {
        return others.Length == 0 || !row.EndsWith(value: '}') ? row
                : row[..^1] + (row.Length > 2 ? "," : "") + others + "}";
    }

    /// <summary>Gets the details of one made-up item with the packaged numbers.</summary>
    private static string Text(string name, string id, decimal weight, (int quantity, int most)? stack = null,
            (decimal now, decimal most)? condition = null, (int width, int height)? storage = null,
            int? contents = null)
    {
        return _texts.Details(name: name, facts: Packaged().Of(item: Item(id: id, weight: weight, stack: stack,
                condition: condition, storage: storage, contents: contents)));
    }

    private static InventoryModelItem Item(string id, decimal weight, (int quantity, int most)? stack = null,
            (decimal now, decimal most)? condition = null, (int width, int height)? storage = null,
            int? contents = null)
    {
        return new InventoryModelItem(id: 1, stamp: "", definition: id, name: id, icon: "",
                quantity: stack?.quantity ?? 1, maxStack: stack?.most ?? 1, weight: weight, condition: condition?.now,
                maximumCondition: condition?.most, width: 1, height: 1, storageWidth: storage?.width,
                storageHeight: storage?.height, equipmentSlot: "", food: false, rotatable: true,
                location: new InventoryModelLocation(kind: "container"))
        {
            Contents = contents,
        };
    }

    /// <summary>Gets the number lines of an item as the player reads them.</summary>
    private static ImmutableArray<string> Lines(InventoryItemFacts facts, string id)
    {
        return _texts.Lines(facts: facts.Of(definition: id));
    }
}
