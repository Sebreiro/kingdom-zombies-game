using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;
using static KingdomZombies.Core.Campaign.Definitions.CampaignRules;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads what the campaign adds to the DT-05 combat document: the natural attack of the spitter and the spit it throws.
/// The spit flies in a straight line and must come as far as the spitter attacks from.
/// </summary>
internal static class SpitReader
{
    internal static SpitSettings ReadSpit(JsonElement root)
    {
        JsonElement attack = Find(root: root, field: "attacks", key: "attackId", id: "spitter.spit");
        JsonElement spit = Find(root: root, field: "projectiles", key: "projectileId", id: "spit");
        (decimal speed, decimal lifetime, decimal range) = Within(prefix: "projectiles.spit",
                read: () => ReadFlight(spit: spit));
        return Within(prefix: "attacks.spitter.spit", read: () => ReadAttack(attack: attack, speed: speed,
                lifetime: lifetime, range: range));
    }

    private static JsonElement Find(JsonElement root, string field, string key, string id)
    {
        foreach (JsonElement row in Rows(parent: root, field: field).Where(predicate: row =>
                row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: key,
                        value: out JsonElement name) && StringComparer.Ordinal.Equals(x: Text(value: name), y: id)))
        {
            return row;
        }

        throw Refuse(field: field + "." + id, value: "missing", reason: "must be a row of " + field,
                place: root.GetProperty(propertyName: field), cause: FaultCause.Entries);
    }

    private static (decimal speed, decimal lifetime, decimal range) ReadFlight(JsonElement spit)
    {
        Flags(parent: spit, expected: true, fields: ["stopAtTerrain", "stopAtFirstEligibleHit", "alliedPassThrough"]);
        Flags(parent: spit, expected: false, fields: ["recoverable", "areaDamage", "lingeringEffect"]);
        _ = Whole(parent: spit, field: "gravityUnitsPerSecondSquared", minimum: 0, maximum: 0);
        return (Exact(parent: spit, field: "speedUnitsPerSecond", minimum: 0.001m, maximum: 1000),
                Time(parent: spit, field: "lifetimeSeconds"),
                Exact(parent: spit, field: "targetRangeUnits", minimum: 1, maximum: 1000));
    }

    private static SpitSettings ReadAttack(JsonElement attack, decimal speed, decimal lifetime, decimal range)
    {
        Empty(parent: attack, field: "itemRef");
        Words(parent: attack, rules: [("projectile", "spit")]);
        long reach = Whole(parent: attack, field: "reachUnits", minimum: 1, maximum: 1000) * RunWorld.SubunitsPerUnit;
        Same(parent: attack, field: "reachUnits", other: range, authority: "projectiles.spit.targetRangeUnits");
        decimal farthest = speed * lifetime;
        return reach <= farthest ? new SpitSettings(damage: Exact(parent: attack, field: "damage", minimum: 0,
                maximum: RunCombatDefinitions.MaximumDamage), interval: Time(parent: attack, field: "intervalSeconds",
                        minimum: RunDefinitions.MinimumAttackIntervalSeconds), reach: reach,
                stamina: Exact(parent: attack, field: "staminaCost", minimum: 0.001m, maximum: MaximumCount),
                speed: speed, lifetime: lifetime) : throw Refuse(parent: attack, field: "reachUnits",
                        reason: FormattableString.Invariant(formattable:
                                $"is farther than the spit flies, which is {farthest / RunWorld.SubunitsPerUnit}"),
                        cause: FaultCause.Relation(other: "projectiles.spit.lifetimeSeconds"));
    }
}
