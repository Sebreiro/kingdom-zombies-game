using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;

namespace KingdomZombies.Core.Content;

/// <summary>Reads the force and the weight rules of the DT-05 combat document: its section "impact".</summary>
internal static class ImpactReader
{
    /// <summary>The highest force of a blow and the highest weight of a body in a table.</summary>
    internal const int MaximumForce = 100;

    /// <summary>
    /// Reads the rules. The melee attacks of the same table say how strong and how slow a heavy blow can become.
    /// </summary>
    internal static ImpactDefinition Read(JsonElement root, IEnumerable<AttackDefinition> melee)
    {
        AttackDefinition[] attacks = [.. melee];
        return Section(parent: root, field: "impact", read: impact => new ImpactDefinition
        {
            SurvivorWeight = Exact(parent: impact, field: "survivorWeight", minimum: 0, maximum: MaximumForce),
            PushPerPoint = Subunits(parent: impact, field: "pushUnitsPerPoint", minimum: 0),
            PushMaximum = Subunits(parent: impact, field: "pushMaximumUnits", minimum: 0),
            StaggerPerPoint = Time(parent: impact, field: "staggerSecondsPerPoint", minimum: 0),
            StaggerMaximum = Time(parent: impact, field: "staggerMaximumSeconds", minimum: 0),
            KnockdownMargin = Exact(parent: impact, field: "knockdownMargin", minimum: 0.001m,
                    maximum: 10000),
            SpentStamina = Exact(parent: impact, field: "spentStamina", minimum: 0, maximum: 10000),
            Down = Time(parent: impact, field: "downSeconds"),
            Rise = Time(parent: impact, field: "riseSeconds", minimum: 0),
            Steady = Time(parent: impact, field: "steadySeconds", minimum: 0),
            HurtHealth = Exact(parent: impact, field: "hurtHealthFraction", minimum: 0, maximum: 1),
            Heavy = Section(parent: impact, field: "heavy", read: heavy => ReadHeavy(heavy: heavy,
                    melee: attacks)),
            Shove = Section(parent: impact, field: "shove", read: ReadShove),
        });
    }

    /// <summary>
    /// Reads the heavy blow. A restored run refuses a hit above the highest damage and a wait above the longest time,
    /// so no melee attack may pass them with its factor.
    /// </summary>
    private static HeavyBlowDefinition ReadHeavy(JsonElement heavy, AttackDefinition[] melee)
    {
        Bound(heavy: heavy, field: "damageFactor", highest: melee.Max(selector: attack => attack.Damage),
                limit: RunCombatDefinitions.MaximumDamage, source: "damage");
        Bound(heavy: heavy, field: "intervalFactor", highest: melee.Max(selector: attack => attack.Interval) / 1000,
                limit: RunDefinitions.MaximumDurationSeconds, source: "intervalSeconds");
        return new HeavyBlowDefinition
        {
            ForceFactor = Factor(heavy: heavy, field: "forceFactor"),
            DamageFactor = Factor(heavy: heavy, field: "damageFactor"),
            StaminaFactor = Factor(heavy: heavy, field: "staminaFactor"),
            IntervalFactor = Factor(heavy: heavy, field: "intervalFactor"),
            WindUp = Time(parent: heavy, field: "windUpSeconds"),
        };
    }

    private static ShoveDefinition ReadShove(JsonElement shove)
    {
        return new ShoveDefinition
        {
            Force = Exact(parent: shove, field: "force", minimum: 0, maximum: MaximumForce),
            Reach = Subunits(parent: shove, field: "reachUnits", minimum: 0.001m),
            Stamina = Exact(parent: shove, field: "staminaCost", minimum: 0.001m, maximum: 10000),
            Interval = Time(parent: shove, field: "intervalSeconds",
                    minimum: RunDefinitions.MinimumAttackIntervalSeconds),
            Targets = Whole(parent: shove, field: "targets", minimum: 1, maximum: 1000),
        };
    }

    /// <summary>Reads what a heavy blow has of the normal one. No heavy blow is weaker or cheaper than that.</summary>
    private static decimal Factor(JsonElement heavy, string field)
    {
        return Exact(parent: heavy, field: field, minimum: 1, maximum: 100);
    }

    /// <summary>Refuses a factor that lifts the highest value of the melee attacks above the limit.</summary>
    private static void Bound(JsonElement heavy, string field, decimal highest, decimal limit, string source)
    {
        if (highest * Factor(heavy: heavy, field: field) > limit)
        {
            throw Refuse(parent: heavy, field: field, reason: FormattableString.Invariant(
                    formattable: $"lifts the highest melee attacks/*/{source} above {limit}, which a saved run cannot ")
                    + "hold", cause: FaultCause.Relation(other: "combat.json: attacks.*." + source));
        }
    }

    private static decimal Subunits(JsonElement parent, string field, decimal minimum)
    {
        return Exact(parent: parent, field: field, minimum: minimum, maximum: 1000) * RunWorld.SubunitsPerUnit;
    }
}
