using System;
using System.IO;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies the numbers of the wooden shield and that the core refuses a wrong shield table.</summary>
[Trait("Tier", "1")]
public sealed class ShieldDefinitionTests
{
    /// <summary>
    /// The wooden shield costs 5 stamina and 1 durability for each block, and it comes up at an enemy within 16 u. It
    /// is an item for either hand and neither a weapon nor armor.
    /// </summary>
    [Fact]
    public void Shield_HasTheNumbersOfTheSpecification()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        definitions.Combat.ShieldByItem.Keys.ShouldBe(expected: [Shield]);
        ShieldDefinition rule = definitions.Combat.ShieldByItem[Shield];
        (rule.Stamina, rule.Wear, rule.RaiseRange).ShouldBe(expected: (5m, 1m, 16_000m));
        ItemDefinition item = definitions.Items[Shield];
        item.MaximumCondition.ShouldBe(expected: 100);
        definitions.Combat.Weapons.ContainsKey(key: Shield).ShouldBeFalse();
        definitions.Combat.ArmorByItem.ContainsKey(key: Shield).ShouldBeFalse();
    }

    /// <summary>A hauler carries a shield home with the weapons and the armor, before food and clothes.</summary>
    [Fact]
    public void Shield_IsHauledAsCombatGear()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host",
                actorId: "host-wire", secret: "run", read: (path, _) => Content(path: path));
        InventoryItem shield = session.Inventory.Items.First(predicate: item => item.DefinitionId is Shield);
        RunCampLoot.Category(definitions: session.Definitions, item: shield).ShouldBe(
                expected: "usable-combat-gear");
    }

    /// <summary>A table without the shield, with another item or with a number outside its range is refused.</summary>
    [Theory]
    [InlineData("\"shields\"", "\"shield\"")]
    [InlineData("\"itemRef\": \"IT-31\"", "\"itemRef\": \"IT-30\"")]
    [InlineData("\"itemRef\": \"IT-31\",\n      \"staminaCost\": 5",
            "\"itemRef\": \"IT-31\",\n      \"staminaCost\": 0")]
    [InlineData("\"wear\": 1", "\"wear\": -1")]
    [InlineData("\"wear\": 1", "\"wear\": \"1\"")]
    [InlineData("\"raiseRangeUnits\": 16", "\"raiseRangeUnits\": 0")]
    [InlineData("\"raiseRangeUnits\": 16", "\"raiseRangeUnits\": 1001")]
    public void Shield_WrongTable_IsRefused(string original, string changed)
    {
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (path, limit) => path is Combat ? Encoding.UTF8.GetBytes(s: Changed(text: Encoding.UTF8.GetString(
                        bytes: Content(path: path)), original: original, changed: changed)) : Content(path: path)));
        error.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + Combat);
    }

    private const string Shield = "IT-31";
    private const string Combat = "content/config/combat.json";

    private static byte[] Content(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }

    private static string Changed(string text, string original, string changed)
    {
        text.Split(separator: original).Length.ShouldBe(expected: 2);
        return text.Replace(oldValue: original, newValue: changed, comparisonType: StringComparison.Ordinal);
    }
}
