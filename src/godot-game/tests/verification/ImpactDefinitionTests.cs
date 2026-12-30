using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies the numbers of force and weight and that the core refuses a wrong table of them.</summary>
[Trait("Tier", "1")]
public sealed class ImpactDefinitionTests
{
    /// <summary>Every melee weapon has its force and the bow has none.</summary>
    [Fact]
    public void Force_OfEveryWeapon_IsThatOfTheDesign()
    {
        RunCombatDefinitions combat = RunDefinitions.Default.Combat;
        combat.Fists.Force.ShouldBe(expected: 1);
        combat.Weapons.OrderBy(keySelector: row => row.Key, comparer: StringComparer.Ordinal)
                .Select(selector: row => (row.Key, row.Value.Force)).ShouldBe(expected:
                [
                    ("IT-03", 1m), ("IT-04", 3m), ("IT-05", 2m), ("IT-06", 4m), ("IT-07", 0m), ("IT-25", 2m),
                    ("IT-26", 3m),
                ]);
    }

    /// <summary>
    /// The rules for push, stagger and falling, for the heavy blow and for the shove have their numbers.
    /// </summary>
    [Fact]
    public void Impact_HasTheNumbersOfTheDesign()
    {
        ImpactDefinition rule = RunDefinitions.Default.Combat.Impact;
        (rule.SurvivorWeight, rule.PushPerPoint, rule.PushMaximum, rule.StaggerPerPoint, rule.StaggerMaximum)
                .ShouldBe(expected: (2m, 400m, 2000m, 150m, 750m));
        (rule.KnockdownMargin, rule.SpentStamina, rule.Down, rule.Rise, rule.Steady).ShouldBe(
                expected: (3m, 10m, 800m, 600m, 1500m));
        rule.HurtHealth.ShouldBe(expected: 0.35m);
        (rule.Heavy.ForceFactor, rule.Heavy.DamageFactor, rule.Heavy.StaminaFactor, rule.Heavy.IntervalFactor,
                rule.Heavy.WindUp).ShouldBe(expected: (2m, 1.5m, 2.5m, 1.5m, 400m));
        (rule.Shove.Force, rule.Shove.Reach, rule.Shove.Stamina, rule.Shove.Interval, rule.Shove.Targets).ShouldBe(
                expected: (5m, 1200m, 8m, 900m, 3));
    }

    /// <summary>
    /// Every kind of zombie has its weight, the time before its blow lands and the force of its fists.
    /// </summary>
    [Theory]
    [InlineData("shambler", 2, 450, 1)]
    [InlineData("runner", 1, 250, 1)]
    [InlineData("brute", 6, 700, 5)]
    [InlineData("armored", 3, 500, 2)]
    [InlineData("spitter", 2, 450, 1)]
    [InlineData("archer", 2, 450, 1)]
    [InlineData("bloater", 4, 600, 2)]
    public void Zombie_HasWeightWindUpAndForce(string kind, int weight, int windUp, int force)
    {
        ArchetypeSettings row = RunDefinitions.Default.Campaign.Zombies.Archetypes[kind];
        (row.Weight, row.WindUp, row.UnarmedForce).ShouldBe(expected: (weight, windUp, force));
        RunDefinitions.Default.Campaign.Zombies.Fists[kind].Force.ShouldBe(expected: force);
    }

    /// <summary>
    /// A combat table without a number of the impact rules, with a number outside its range or with a force for the bow
    /// is refused.
    /// </summary>
    [Theory]
    [InlineData("\"impact\"", "\"impacts\"")]
    [InlineData("\"survivorWeight\": 2", "\"survivorWeight\": -1")]
    [InlineData("\"survivorWeight\": 2", "\"survivorWeight\": 101")]
    [InlineData("\"pushUnitsPerPoint\": 0.4", "\"pushUnitsPerPoint\": -0.4")]
    [InlineData("\"pushMaximumUnits\": 2", "\"pushMaximumUnits\": \"2\"")]
    [InlineData("\"staggerSecondsPerPoint\": 0.15", "\"staggerSecondsPerPoint\": -1")]
    [InlineData("\"staggerMaximumSeconds\": 0.75", "\"staggerMaximumSeconds\": 601")]
    [InlineData("\"knockdownMargin\": 3", "\"knockdownMargin\": 0")]
    [InlineData("\"spentStamina\": 10", "\"spentStamina\": -1")]
    [InlineData("\"downSeconds\": 0.8", "\"downSeconds\": 0")]
    [InlineData("\"riseSeconds\": 0.6", "\"riseSeconds\": -0.6")]
    [InlineData("\"steadySeconds\": 1.5", "\"steadySecond\": 1.5")]
    [InlineData("\"hurtHealthFraction\": 0.35", "\"hurtHealth\": 0.35")]
    [InlineData("\"hurtHealthFraction\": 0.35", "\"hurtHealthFraction\": -0.01")]
    [InlineData("\"hurtHealthFraction\": 0.35", "\"hurtHealthFraction\": 1.01")]
    [InlineData("\"forceFactor\": 2", "\"forceFactor\": 0.5")]
    [InlineData("\"damageFactor\": 1.5", "\"damageFactor\": 101")]
    [InlineData("\"windUpSeconds\": 0.4", "\"windUpSeconds\": 0")]
    [InlineData("\"reachUnits\": 1.2", "\"reachUnits\": 0")]
    [InlineData("\"targets\": 3", "\"targets\": 0")]
    [InlineData("\"targets\": 3", "\"targets\": 2.5")]
    [InlineData("\"damage\": 8,\n      \"force\": 1", "\"damage\": 8")]
    [InlineData("\"damage\": 32,\n      \"force\": 4", "\"damage\": 32,\n      \"force\": 101")]
    [InlineData("\"attackId\": \"weapon.bow\"", "\"attackId\": \"weapon.bow\",\n      \"force\": 1")]
    public void Impact_WrongTable_IsRefused(string original, string changed)
    {
        Refused(path: "content/config/combat.json", original: original, changed: changed);
    }

    /// <summary>
    /// A heavy blow of the strongest and of the slowest melee attack stays inside what a saved run can hold: 10000
    /// damage and an interval of 600 seconds. The bow has no heavy blow, so its numbers do not count.
    /// </summary>
    [Theory]
    [InlineData("/attacks/4/damage", 100, "damageFactor", 100)]
    [InlineData("/attacks/0/damage", 6250, "damageFactor", 1.6)]
    [InlineData("/attacks/4/intervalSeconds", 6, "intervalFactor", 100)]
    [InlineData("/attacks/0/intervalSeconds", 400, "intervalFactor", 1.5)]
    public void Heavy_BeyondWhatASaveHolds_IsRefused(string attack, double value, string factor, double times)
    {
        const string Combat = CampaignTableRuleTests.Combat;
        (string, string, JsonNode?)[] Edits(decimal highest)
        {
            return [.. CampaignTableRuleTests.Set(path: Combat, field: attack, value: highest),
                .. CampaignTableRuleTests.Set(path: Combat, field: "/impact/heavy/" + factor, value: (decimal)times)];
        }

        CampaignTableRuleTests.Message(edits: Edits(highest: (decimal)value)).ShouldBeNull();
        string refused = CampaignTableRuleTests.Message(edits: Edits(highest: (decimal)value + 0.001m))
                .ShouldNotBeNull();
        refused.ShouldContain(expected: Combat);
        refused.ShouldContain(expected: "impact.heavy." + factor + ", value ");
        refused.ShouldContain(expected: attack.EndsWith(value: "/damage", comparisonType: StringComparison.Ordinal)
                ? "attacks/*/damage above 10000" : "attacks/*/intervalSeconds above 600");
        CampaignTableRuleTests.Message(edits: [.. CampaignTableRuleTests.Set(path: Combat,
                field: attack.Replace(oldChar: attack[9], newChar: '5'), value: (decimal)value + 0.001m),
            .. CampaignTableRuleTests.Set(path: Combat, field: "/impact/heavy/" + factor, value: (decimal)times)])
                .ShouldBeNull(customMessage: "the bow has no heavy blow");
    }

    /// <summary>A zombie table without one of the three numbers or with one outside its range is refused.</summary>
    [Theory]
    [InlineData("\"weight\": 6", "\"mass\": 6")]
    [InlineData("\"weight\": 6", "\"weight\": -1")]
    [InlineData("\"windUpSeconds\": 0.7", "\"windUpSeconds\": 0")]
    [InlineData("\"windUpSeconds\": 0.7", "\"windUpSeconds\": 601")]
    [InlineData("\"unarmedForce\": 5", "\"unarmedForce\": 101")]
    public void Zombie_WrongTable_IsRefused(string original, string changed)
    {
        Refused(path: "content/config/zombies.json", original: original, changed: changed);
    }

    private static void Refused(string path, string original, string changed)
    {
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (name, limit) =>
                {
                    byte[] bytes = SurvivorsLoadTests.Resource(path: name, limit: limit).ShouldNotBeNull();
                    if (!StringComparer.Ordinal.Equals(x: name, y: path))
                    {
                        return bytes;
                    }

                    string text = Encoding.UTF8.GetString(bytes: bytes);
                    text.Split(separator: original).Length.ShouldBe(expected: 2);
                    return Encoding.UTF8.GetBytes(s: text.Replace(oldValue: original, newValue: changed,
                            comparisonType: StringComparison.Ordinal));
                }));
        error.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + path);
    }
}
