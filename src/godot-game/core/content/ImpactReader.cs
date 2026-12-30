using System.Text.Json;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Content;

/// <summary>Reads the force and the weight rules of the DT-05 combat document: its section "impact".</summary>
internal static class ImpactReader
{
    /// <summary>The highest force of a blow and the highest weight of a body in a table.</summary>
    internal const int MaximumForce = 100;

    internal static ImpactDefinition Read(JsonElement root)
    {
        return CampaignFields.Section(parent: root, field: "impact", read: impact => new ImpactDefinition
        {
            SurvivorWeight = Number(parent: impact, field: "survivorWeight", minimum: 0, maximum: MaximumForce),
            PushPerPoint = Distance(parent: impact, field: "pushUnitsPerPoint", minimum: 0),
            PushMaximum = Distance(parent: impact, field: "pushMaximumUnits", minimum: 0),
            StaggerPerPoint = Milliseconds(root: impact, name: "staggerSecondsPerPoint"),
            StaggerMaximum = Milliseconds(root: impact, name: "staggerMaximumSeconds"),
            KnockdownMargin = Number(parent: impact, field: "knockdownMargin", minimum: 0.001m,
                    maximum: 10000),
            SpentStamina = Number(parent: impact, field: "spentStamina", minimum: 0, maximum: 10000),
            Down = Milliseconds(root: impact, name: "downSeconds", minimum: 0.001m),
            Rise = Milliseconds(root: impact, name: "riseSeconds"),
            Steady = Milliseconds(root: impact, name: "steadySeconds"),
            HurtHealth = Number(parent: impact, field: "hurtHealthFraction", minimum: 0, maximum: 1),
            Heavy = CampaignFields.Section(parent: impact, field: "heavy", read: ReadHeavy),
            Shove = CampaignFields.Section(parent: impact, field: "shove", read: ReadShove),
        });
    }

    private static HeavyBlowDefinition ReadHeavy(JsonElement heavy)
    {
        return new HeavyBlowDefinition
        {
            ForceFactor = Factor(heavy: heavy, field: "forceFactor"),
            DamageFactor = Factor(heavy: heavy, field: "damageFactor"),
            StaminaFactor = Factor(heavy: heavy, field: "staminaFactor"),
            IntervalFactor = Factor(heavy: heavy, field: "intervalFactor"),
            WindUp = Milliseconds(root: heavy, name: "windUpSeconds", minimum: 0.001m),
        };
    }

    private static ShoveDefinition ReadShove(JsonElement shove)
    {
        return new ShoveDefinition
        {
            Force = Number(parent: shove, field: "force", minimum: 0, maximum: MaximumForce),
            Reach = Distance(parent: shove, field: "reachUnits", minimum: 0.001m),
            Stamina = Number(parent: shove, field: "staminaCost", minimum: 0.001m, maximum: 10000),
            Interval = Milliseconds(root: shove, name: "intervalSeconds",
                    minimum: RunDefinitions.MinimumAttackIntervalSeconds),
            Targets = Integer(parent: shove, field: "targets", minimum: 1, maximum: 1000),
        };
    }

    /// <summary>Reads what a heavy blow has of the normal one. No heavy blow is weaker or cheaper than that.</summary>
    private static decimal Factor(JsonElement heavy, string field)
    {
        return Number(parent: heavy, field: field, minimum: 1, maximum: 100);
    }

    private static decimal Distance(JsonElement parent, string field, decimal minimum)
    {
        return Number(parent: parent, field: field, minimum: minimum, maximum: 1000) * RunWorld.SubunitsPerUnit;
    }
}
