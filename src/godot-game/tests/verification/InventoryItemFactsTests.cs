using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the text that an item shows under the pointer (specification 17.9): the damage of a weapon and the armor of a
/// protective piece are the numbers that the host fights with, and a broken item keeps them.
/// </summary>
[Trait("Tier", "1")]
public sealed class InventoryItemFactsTests
{
    /// <summary>
    /// Every weapon shows the damage of the host and every armor piece its share of the host. No other of the 29 items
    /// shows one of the two.
    /// </summary>
    [Fact]
    public void Lines_EveryItem_AreTheNumbersOfTheHost()
    {
        RunDefinitions host = SurvivorsMeleeTests.Start().Definitions;
        InventoryItemFacts facts = Packaged();
        foreach (string id in host.Items.Keys)
        {
            string[] expected = [];
            if (host.Combat.Weapons.TryGetValue(key: id, value: out AttackDefinition? weapon))
            {
                expected = [FormattableString.Invariant(formattable: $"Damage {weapon.Damage:0.###}")];
            }
            else if (host.Combat.ArmorByItem.TryGetValue(key: id, value: out ArmorDefinition? armor))
            {
                expected = [FormattableString.Invariant(formattable: $"Armor {armor.Reduction * 100:0.###}%")];
            }

            facts.Lines(definition: id).ToArray().ShouldBe(expected: expected, customMessage: id);
        }

        host.Items.Count.ShouldBe(expected: 29);
        host.Items.Keys.Count(predicate: id => facts.Lines(definition: id).IsEmpty).ShouldBe(expected: 19);
    }

    /// <summary>The numbers of the approved balance: seven weapons and three armor pieces.</summary>
    [Theory]
    [InlineData("IT-03", "Damage 10")]
    [InlineData("IT-04", "Damage 18")]
    [InlineData("IT-05", "Damage 26")]
    [InlineData("IT-06", "Damage 32")]
    [InlineData("IT-07", "Damage 22")]
    [InlineData("IT-25", "Damage 14")]
    [InlineData("IT-26", "Damage 22")]
    [InlineData("IT-18", "Armor 10%")]
    [InlineData("IT-19", "Armor 20%")]
    [InlineData("IT-20", "Armor 40%")]
    public void Lines_WeaponOrArmor_HasItsNumber(string id, string line)
    {
        Packaged().Lines(definition: id).ShouldBe(expected: [line]);
    }

    /// <summary>
    /// The whole text: the name, then the damage or the armor, the weight of the whole stack, the quantity, the
    /// condition and the storage, each only when the item has it.
    /// </summary>
    [Fact]
    public void Details_HaveTheirLinesInOrder()
    {
        Text(name: "Hammer", id: "IT-25", weight: 0.8m, condition: (150, 150)).ShouldBe(
                expected: "Hammer\nDamage 14\nWeight 0.8 kg\nCondition 150 / 150");
        Text(name: "Body armor", id: "IT-19", weight: 3, condition: (99.5m, 100)).ShouldBe(
                expected: "Body armor\nArmor 20%\nWeight 3 kg\nCondition 99.5 / 100");
        Text(name: "Arrows", id: "IT-02", weight: 0.03m, stack: (12, 30)).ShouldBe(
                expected: "Arrows\nWeight 0.36 kg\nQuantity 12 / 30");
        Text(name: "Coat", id: "IT-13", weight: 1, storage: (2, 3)).ShouldBe(
                expected: "Coat\nWeight 1 kg\nStorage 2 × 3");
        Text(name: "Unknown", id: "IT-99", weight: 1).ShouldBe(expected: "Unknown\nWeight 1 kg");
    }

    /// <summary>A broken weapon and a broken armor piece keep their number, and the last line says "Broken".</summary>
    [Fact]
    public void Details_BrokenItem_KeepsItsNumber()
    {
        Text(name: "Wooden club", id: "IT-04", weight: 1.2m, condition: (0, 150)).ShouldBe(
                expected: "Wooden club\nDamage 18\nWeight 1.2 kg\nCondition 0 / 150\nBroken");
        Text(name: "Body armor", id: "IT-19", weight: 3, condition: (0, 100)).ShouldBe(
                expected: "Body armor\nArmor 20%\nWeight 3 kg\nCondition 0 / 100\nBroken");
    }

    /// <summary>
    /// A number has no zeros at its end. An item that both tables name shows its damage first. The rows of the fists
    /// and the spit name no item and give no line.
    /// </summary>
    [Fact]
    public void Lines_MadeUpDocument_ShowExactNumbers()
    {
        InventoryItemFacts facts = Read(combat: """
                {"attacks":[{"itemRef":null,"damage":3},{"itemRef":"a","damage":7.50},{"itemRef":null,"damage":4}],
                "armor":[{"itemRef":"a","reductionFraction":0.125},{"itemRef":"b","reductionFraction":1},
                {"itemRef":"c","reductionFraction":0.20},{"itemRef":"d","reductionFraction":0}]}
                """);
        facts.Lines(definition: "a").ShouldBe(expected: ["Damage 7.5", "Armor 12.5%"]);
        facts.Lines(definition: "b").ShouldBe(expected: ["Armor 100%"]);
        facts.Lines(definition: "c").ShouldBe(expected: ["Armor 20%"]);
        facts.Lines(definition: "d").ShouldBe(expected: ["Armor 0%"]);
        facts.Lines(definition: "").ShouldBeEmpty();
    }

    /// <summary>A document without one of the two tables is refused by the name of the table.</summary>
    [Theory]
    [InlineData("[]", "attacks")]
    [InlineData("7", "attacks")]
    [InlineData("null", "attacks")]
    [InlineData("{}", "attacks")]
    [InlineData("{\"attacks\":{},\"armor\":[]}", "attacks")]
    [InlineData("{\"attacks\":[]}", "armor")]
    [InlineData("{\"attacks\":[],\"armor\":7}", "armor")]
    public void Read_MissingTable_IsRefused(string combat, string table)
    {
        Refused(combat: combat).ShouldBe(expected: "INVENTORY_FACTS " + table);
    }

    /// <summary>A wrong row is refused by the name of its table and its number, counted from 0.</summary>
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
        foreach ((string table, string number) in new[] { ("attacks", "damage"), ("armor", "reductionFraction") })
        {
            string rows = ("[{\"itemRef\":\"a\",\"NUMBER\":1}," + row + "]").Replace(oldValue: "NUMBER",
                    newValue: number, comparisonType: StringComparison.Ordinal);
            string combat = table is "attacks" ? "{\"attacks\":" + rows + ",\"armor\":[]}"
                    : "{\"attacks\":[],\"armor\":" + rows + "}";
            Refused(combat: combat).ShouldBe(expected: "INVENTORY_FACTS " + table + " 1", customMessage: table);
        }
    }

    /// <summary>A share that is too large to be shown in percent is refused, and the same damage is not.</summary>
    [Fact]
    public void Read_ShareTooLarge_IsRefused()
    {
        Refused(combat: """{"attacks":[],"armor":[{"itemRef":"a","reductionFraction":7.9e28}]}""").ShouldBe(
                expected: "INVENTORY_FACTS armor 0");
        Read(combat: """{"attacks":[{"itemRef":"a","damage":7.9e28}],"armor":[]}""").Lines(definition: "a")
                .ShouldBe(expected: ["Damage 79000000000000000000000000000"]);
    }

    private static InventoryItemFacts Packaged()
    {
        return Read(combat: File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/combat.json")));
    }

    private static InventoryItemFacts Read(string combat)
    {
        using var document = JsonDocument.Parse(json: combat);
        return InventoryItemFacts.Read(combat: document.RootElement);
    }

    private static string Refused(string combat)
    {
        return Should.Throw<InvalidDataException>(actual: () => Read(combat: combat)).Message;
    }

    /// <summary>Gets the details of one made-up item with the packaged numbers.</summary>
    private static string Text(string name, string id, decimal weight, (int quantity, int most)? stack = null,
            (decimal now, decimal most)? condition = null, (int width, int height)? storage = null)
    {
        return Packaged().Details(name: name, item: new InventoryModelItem(id: 1, stamp: "", definition: id, name: id,
                icon: "", quantity: stack?.quantity ?? 1, maxStack: stack?.most ?? 1, weight: weight,
                condition: condition?.now, maximumCondition: condition?.most, width: 1, height: 1,
                storageWidth: storage?.width, storageHeight: storage?.height, equipmentSlot: "", food: false,
                rotatable: true, location: new InventoryModelLocation(kind: "container")));
    }
}
