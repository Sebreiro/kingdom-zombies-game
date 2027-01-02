using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;
using static KingdomZombies.Core.Campaign.Definitions.CampaignRules;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>Reads the DT-12 archetypes, the values all zombies share and the fixed target rules.</summary>
internal static class ZombieReader
{
    internal const int MaximumHealth = 1000000;

    /// <summary>Tells that an archer would stop where no arrow reaches, and then never come closer.</summary>
    internal const string TooFar = "is farther than the arrow of content/config/combat.json flies";

    /// <summary>
    /// Reads the table. A zombie always gets the stamina for its next attack: it can hold enough for the dearest one,
    /// and it recovers. With a recovery of 0 it would strike until it is tired and then stand at its target for ever.
    /// </summary>
    internal static ZombieSettings ReadZombies(JsonElement root, ImmutableDictionary<string, ItemDefinition> items,
            RunCombatDefinitions combat, SpitSettings spit, (int lowest, int highest) arrows, decimal heaviest)
    {
        ImmutableArray<ArchetypeSettings> archetypes = ReadArchetypes(root: root,
                strongest: combat.Weapons.Values.Max(selector: weapon => weapon.Damage),
                bow: FormattableString.Invariant(formattable:
                        $"usable-bow-and-{arrows.lowest}-{arrows.highest}-arrows"));
        _ = Section(parent: root, field: "bloater", read: CheckBloater);
        long threat = Section(parent: root, field: "targeting", read: targeting => ReadTargeting(targeting: targeting,
                arrow: combat.Arrow));
        return Section(parent: root, field: "common", read: common =>
        {
            CheckCommon(common: common, items: items);
            var zombies = new ZombieSettings(order: [.. archetypes.Select(selector: archetype => archetype.Id)],
                    archetypes: archetypes.ToImmutableDictionary(keySelector: archetype => archetype.Id,
                            keyComparer: StringComparer.Ordinal),
                    stamina: Exact(parent: common, field: "stamina", minimum: 1, maximum: MaximumCount),
                    staminaPerSecond: Exact(parent: common, field: "regenerationPerSecond", minimum: 0.001m,
                            maximum: MaximumCount),
                    staminaDelay: Time(parent: common, field: "regenerationDelaySeconds", minimum: 0),
                    unarmedStamina: Exact(parent: common, field: "unarmedStaminaCost", minimum: 0.001m,
                            maximum: MaximumCount),
                    unarmedReach: Distance(parent: common, field: "unarmedReachUnits"), threatRange: threat,
                    spit: spit);
            (decimal cost, string attack) = Dearest(unarmed: zombies.UnarmedStamina, spit: spit.Stamina,
                    weapons: combat.Weapons.Values);
            return zombies.Stamina >= cost * heaviest ? zombies : throw Refuse(parent: common, field: "stamina",
                    reason: FormattableString.Invariant(formattable: $"must be at least {cost * heaviest}, the ")
                            + "price of the dearest attack with the heaviest load: " + attack,
                    cause: attack is Hands ? FaultCause.Relation(other: common.GetProperty(
                            propertyName: "unarmedStaminaCost")) : FaultCause.Relation(other: Attacks));
        });
    }

    private const string Hands = "the hands";
    private const string Attacks = "combat.json: attacks";
    private static readonly ImmutableArray<string> _bodies =
            ["CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08"];

    /// <summary>
    /// Finds the attack for which a zombie pays the most stamina. Any archetype can have any weapon. A bow takes both
    /// hands, and of the other weapons a zombie can hold one in each hand and pays for both at once.
    /// </summary>
    private static (decimal cost, string attack) Dearest(decimal unarmed, decimal spit,
            IEnumerable<AttackDefinition> weapons)
    {
        const string Table = " of content/config/combat.json";
        return weapons.Select(selector: weapon => weapon.Reach is null
                ? (cost: weapon.Stamina, attack: "the bow" + Table)
                : (cost: 2 * weapon.Stamina, attack: "two weapons" + Table))
                .Append(element: (cost: spit, attack: "the spit" + Table))
                .Append(element: (cost: unarmed, attack: Hands)).MaxBy(keySelector: row => row.cost);
    }

    private static ImmutableArray<ArchetypeSettings> ReadArchetypes(JsonElement root, decimal strongest, string bow)
    {
        ImmutableArray<JsonElement> rows = Rows(parent: root, field: "archetypes");
        ImmutableArray<string> ids = ProgressionReader.ArchetypeIds;
        if (rows.Length != ids.Length)
        {
            throw Refuse(field: "archetypes", value: rows.Length.ToString(provider: CultureInfo.InvariantCulture)
                    + " rows", reason: "must be the archetypes " + string.Join(separator: ", ", values: ids),
                    place: root.GetProperty(propertyName: "archetypes"), cause: FaultCause.Entries);
        }

        ImmutableArray<ArchetypeSettings> archetypes = [.. rows.Select(selector: (row, index) => Within(
                prefix: "archetypes." + index.ToString(provider: CultureInfo.InvariantCulture),
                read: () => ReadArchetype(row: row, id: ids[index], strongest: strongest, bow: bow)))];
        return archetypes.Select(selector: archetype => archetype.BodyId).Distinct(comparer: StringComparer.Ordinal)
                .Count() == archetypes.Length ? archetypes : throw Refuse(field: "archetypes.bodyRef",
                        value: string.Join(separator: ", ", values: archetypes.Select(
                                selector: archetype => archetype.BodyId)),
                        reason: "must be a different body in each row", place: FieldRules.Repeated(values:
                                [.. rows.Select(selector: row => row.GetProperty(propertyName: "bodyRef"))]),
                        cause: FaultCause.Twice);
    }

    private static ArchetypeSettings ReadArchetype(JsonElement row, string id, decimal strongest, string bow)
    {
        Words(parent: row, rules: [("archetypeId", id), ("spawnAvailability", "stage-weight"),
            ("guarantee", id switch
            {
                "armored" => "usable-body-armor",
                "archer" => bow,
                _ => "common-money-and-trousers",
            }), ("naturalRangedAttack", id is "spitter" ? "spitter.spit" : "none"),
            ("deathEffect", id is "bloater" ? "FX-07" : "FX-08")]);
        string body = Word(parent: row, field: "bodyRef");
        if (!_bodies.Contains(value: body, comparer: StringComparer.Ordinal))
        {
            throw Refuse(parent: row, field: "bodyRef", reason: "must be a zombie body from CH-02 to CH-08",
                    cause: FaultCause.Unknown);
        }

        return new ArchetypeSettings(id: id, bodyId: body,
                health: Exact(parent: row, field: "health", minimum: 0.001m, maximum: MaximumHealth),
                walkSpeed: Exact(parent: row, field: "walkSpeedUnitsPerSecond", minimum: 0.001m, maximum: 1000),
                unarmedDamage: Exact(parent: row, field: "unarmedDamage", minimum: 0, maximum: MaximumCount),
                unarmedInterval: Time(parent: row, field: "unarmedIntervalSeconds",
                        minimum: RunDefinitions.MinimumAttackIntervalSeconds),
                unarmedForce: Exact(parent: row, field: "unarmedForce", minimum: 0, maximum: ImpactReader.MaximumForce),
                weaponFactor: ReadFactor(row: row, strongest: strongest),
                weight: Exact(parent: row, field: "weight", minimum: 0, maximum: ImpactReader.MaximumForce),
                windUp: Time(parent: row, field: "windUpSeconds"));
    }

    /// <summary>
    /// A restored run refuses a hit above the highest damage, so no weapon may pass it with the factor.
    /// </summary>
    private static decimal ReadFactor(JsonElement row, decimal strongest)
    {
        decimal factor = Exact(parent: row, field: "weaponDamageMultiplier", minimum: 0, maximum: 100);
        return strongest * factor <= RunCombatDefinitions.MaximumDamage ? factor
                : throw Refuse(parent: row, field: "weaponDamageMultiplier", reason: "gives the strongest "
                        + "weapon of content/config/combat.json more than " + FormattableString.Invariant(
                                formattable: $"{RunCombatDefinitions.MaximumDamage} damage, which a saved run ")
                        + "cannot hold", cause: FaultCause.Relation(other: Attacks));
    }

    private static void CheckCommon(JsonElement common, ImmutableDictionary<string, ItemDefinition> items)
    {
        _ = Whole(parent: common, field: "naturalHealthRecovery", minimum: 0, maximum: 0);
        Flags(parent: common, expected: false, fields: ["foodConsumption"]);
        Flags(parent: common, expected: true, fields: ["actualDurability", "actualInventory"]);
        Words(parent: common, rules: [("death", "remaining-actual-possessions-no-reroll"),
            ("ammunition", "physical-arrow-hand-and-carried-reserves"),
            ("armor", "actual-equipped-condition-and-common-combat-rules"),
            ("combatRef", "content/config/combat.json"), ("weightPenaltyRef", "content/config/survivors.json"),
            ("compatibleWeapons",
                "all-archetypes-including-bows-actual-item-damage-times-archetype-multiplier")]);
        _ = List(parent: common, field: "equipmentItemRefs");
        foreach (JsonElement item in Rows(parent: common, field: "equipmentItemRefs"))
        {
            if (!items.ContainsKey(key: Text(value: item) ?? ""))
            {
                throw Refuse(parent: common, field: "equipmentItemRefs",
                        reason: "must name items of content/config/items.json", place: item,
                        cause: FaultCause.Unknown);
            }
        }
    }

    private static long ReadTargeting(JsonElement targeting, ProjectileDefinition arrow)
    {
        FixedList(parent: targeting, field: "priority", expected: ["usable-melee-at-contact",
            "equipped-bow-with-arrows", "natural-spit-if-available", "close-for-melee"]);
        FixedList(parent: targeting, field: "nearbyTargets",
                expected: ["threatening-survivors", "exposed-standalone-towers"]);
        Words(parent: targeting, rules: [("goal", "main-building"), ("obstruction", "attack-blocking-defenses"),
            ("portalDefenders", "nearby-attackers-while-source-threatened")]);
        Flags(parent: targeting, expected: false, fields: ["towerDefinesBorder"]);
        long range = Distance(parent: targeting, field: "threatDistanceUnits");
        return ArrowLaunch.Carries(arrow: arrow, distance: range) ? range
                : throw Refuse(parent: targeting, field: "threatDistanceUnits", reason: TooFar,
                        cause: FaultCause.Relation(other: "combat.json: projectiles.arrow"));
    }

    /// <summary>
    /// The acid of a bloater is only a picture: it hurts, slows and blocks nobody. The client reads its radius and its
    /// lifetime itself, so a wrong one is refused here, before a run starts.
    /// </summary>
    private static bool CheckBloater(JsonElement bloater)
    {
        Words(parent: bloater, rules: [("effectPackRef", "content/packs/effects-portals.json")]);
        foreach (string field in new[] { "damage", "slowdown", "durabilityLoss" })
        {
            _ = Whole(parent: bloater, field: field, minimum: 0, maximum: 0);
        }

        Flags(parent: bloater, expected: true, fields: ["cosmetic", "lootLifetimeIndependent"]);
        Flags(parent: bloater, expected: false, fields: ["statusEffect", "blocksMovement"]);
        _ = Distance(parent: bloater, field: "radiusUnits");
        _ = Time(parent: bloater, field: "lifetimeSeconds");
        return true;
    }
}
