using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>What the screens read from the rule files: in an own run, in the run of a host and without a run.</summary>
public sealed class RuleSourceTests
{
    /// <summary>The club does 40 at the host and 18 on the own computer.</summary>
    [Fact]
    public void Guest_OtherCombatFile_ShowsTheHostDamage()
    {
        var rules = new RuleSource(packaged: Packaged);
        RuleCache<InventoryItemFacts> facts = Facts(rules: rules);
        Damage(facts: facts).ShouldBe(expected: "Damage 18");
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: Club(damage: 40)));

        room.Give(messages: [room.Baseline, .. room.Parts()]);
        rules.Use(documents: room.Guest.Rules.ShouldNotBeNull());
        Damage(facts: facts).ShouldBe(expected: "Damage 40");
        rules.Drop();
        Damage(facts: facts).ShouldBe(expected: "Damage 18");
    }

    /// <summary>The own file counts only without a run, so a broken one does not stop a player who joins.</summary>
    [Fact]
    public void Guest_BrokenOwnFile_CanJoin()
    {
        var rules = new RuleSource(packaged: path => path is Combat ? [] : Packaged(path: path));
        RuleCache<InventoryItemFacts> facts = Facts(rules: rules);
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: Club(damage: 40)));

        room.Give(messages: [room.Baseline, .. room.Parts()]);
        room.Acks().ShouldBe(expected: 1);
        rules.Use(documents: room.Guest.Rules.ShouldNotBeNull());
        Damage(facts: facts).ShouldBe(expected: "Damage 40");
    }

    /// <summary>Gets the combat file of the game with another damage of the club.</summary>
    internal static byte[] Club(int damage)
    {
        JsonNode document = JsonNode.Parse(utf8Json: Packaged(path: Combat)).ShouldNotBeNull();
        JsonNode row = document[propertyName: "attacks"].ShouldNotBeNull().AsArray().Single(predicate: attack =>
                attack.ShouldNotBeNull()[propertyName: "itemRef"]?.GetValue<string>() is "IT-04").ShouldNotBeNull();
        row[propertyName: "damage"] = damage;
        return Encoding.UTF8.GetBytes(s: document.ToJsonString());
    }

    private const string Combat = "content/config/combat.json";

    private static byte[]? Packaged(string path)
    {
        return RunDocuments.Embedded.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes);
    }

    private static RuleCache<InventoryItemFacts> Facts(RuleSource rules)
    {
        return new RuleCache<InventoryItemFacts>(source: rules, build: () => InventoryRules.Facts(rules: rules));
    }

    private static string Damage(RuleCache<InventoryItemFacts> facts)
    {
        return facts.Value.Lines(definition: "IT-04")[index: 0];
    }
}
