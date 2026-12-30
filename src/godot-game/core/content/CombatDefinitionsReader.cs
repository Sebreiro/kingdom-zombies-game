using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads the DT-05 combat document: the fists, the five weapons, the arrow, armor, shields and durability, checked
/// against the DT-04 item definitions and the fixed combat policies. The campaign reads the spit.
/// </summary>
internal static class CombatDefinitionsReader
{
    internal static RunCombatDefinitions ReadCombat(JsonElement root, ImmutableDictionary<string, ItemDefinition> items)
    {
        Dictionary<string, JsonElement> rows = IndexById(rows: JsonFields.Array(parent: root, field: "attacks"),
                field: "attackId");
        JsonElement fists = FieldFrom(rows: rows, id: "survivor.fists");
        Require(condition: NullableText(parent: fists, field: "itemRef") is null
                && NullableText(parent: fists, field: "projectile") is null, field: "attacks.survivor.fists");
        Dictionary<string, JsonElement> projectiles = IndexById(rows: JsonFields.Array(parent: root,
                field: "projectiles"), field: "projectileId");
        JsonElement arrow = FieldFrom(rows: projectiles, id: "arrow");
        JsonElement wear = Field(parent: root, field: "durability");
        CheckCombatPolicies(root: root, arrow: arrow, wear: wear);
        (int structure, int survivor) = CampaignFields.Section(parent: root, field: "contactLimits",
                read: contacts => (Contacts(limits: contacts, field: "structure"),
                        Contacts(limits: contacts, field: "survivor")));
        return new RunCombatDefinitions(fists: ReadAttack(row: fists, ranged: false),
                weapons: ReadWeapons(rows: rows), armorByItem: ReadArmor(root: root, items: items),
                shieldByItem: ReadShields(root: root), arrow: ReadArrow(row: arrow), draw: ReadDraw(root: root),
                impact: ImpactReader.Read(root: root),
                armorCap: Number(parent: root, field: "maximumReductionFraction", minimum: 0, maximum: 1),
                meleeWear: Number(parent: wear, field: "meleeLossPerSuccessfulStrike", minimum: 0, maximum: 10000),
                bowWear: Number(parent: wear, field: "bowLossPerShot", minimum: 0, maximum: 10000),
                structureContacts: structure, survivorContacts: survivor);
    }

    /// <summary>Reads how many zombies can strike one target at the same time.</summary>
    private static int Contacts(JsonElement limits, string field)
    {
        return CampaignFields.Whole(parent: limits, field: field, minimum: 1, maximum: 1000);
    }

    /// <summary>
    /// Reads the arrow flight. The authored gravity in units per square second is a thousand times the subunits per
    /// square millisecond that the flight uses.
    /// </summary>
    private static ProjectileDefinition ReadArrow(JsonElement row)
    {
        return new ProjectileDefinition(
                speed: Number(parent: row, field: "speedUnitsPerSecond", minimum: 0.001m, maximum: 1000),
                lifetime: Milliseconds(root: row, name: "lifetimeSeconds", minimum: 0.001m),
                gravity: CampaignFields.Within(prefix: "projectiles.arrow", read: () => ReadGravity(row: row))
                        / RunWorld.SubunitsPerUnit);
    }

    /// <summary>
    /// Reads no gravity at all, or one that is large enough to calculate the arc of a shot at a near target with.
    /// </summary>
    private static decimal ReadGravity(JsonElement row)
    {
        const string Name = "gravityUnitsPerSecondSquared";
        return CampaignFields.Find(parent: row, field: Name) is { ValueKind: JsonValueKind.Number } value
                && value.TryGetDecimal(value: out decimal gravity) && gravity is 0 or >= 0.001m and <= 1000 ? gravity
                : throw CampaignFields.Refuse(parent: row, field: Name,
                        reason: "must be 0 or a number from 0.001 to 1000");
    }

    private static BowDrawDefinition ReadDraw(JsonElement root)
    {
        JsonElement draw = Field(parent: root, field: "bowDraw");
        return new BowDrawDefinition(duration: Milliseconds(root: draw, name: "fullDrawSeconds", minimum: 0.001m),
                minimumSpeed: Number(parent: draw, field: "minimumSpeedFraction", minimum: 0.001m, maximum: 1),
                recovery: Number(parent: draw, field: "startAfterIntervalFraction", minimum: 0, maximum: 1));
    }

    private static ImmutableDictionary<string, AttackDefinition> ReadWeapons(
            Dictionary<string, JsonElement> rows)
    {
        (string id, string item)[] expected =
        [
            ("weapon.knife", "IT-03"), ("weapon.club", "IT-04"), ("weapon.machete", "IT-05"),
            ("weapon.bat", "IT-06"), ("weapon.bow", "IT-07"),
            ("weapon.hammer", "IT-25"), ("weapon.axe", "IT-26"),
        ];
        ImmutableDictionary<string, AttackDefinition>.Builder result =
                ImmutableDictionary.CreateBuilder<string, AttackDefinition>(
                        keyComparer: StringComparer.Ordinal);
        foreach ((string id, string item) in expected)
        {
            JsonElement row = FieldFrom(rows: rows, id: id);
            bool ranged = item is "IT-07";
            Require(condition: StringComparer.Ordinal.Equals(x: NullableText(parent: row, field: "itemRef"),
                    y: item) && StringComparer.Ordinal.Equals(x: NullableText(parent: row, field: "projectile"),
                            y: ranged ? "arrow" : null), field: "attacks." + id);
            result.Add(key: item, value: ReadAttack(row: row, ranged: ranged));
        }

        return result.ToImmutable();
    }

    private static AttackDefinition ReadAttack(JsonElement row, bool ranged)
    {
        Require(condition: !ranged || Field(parent: row, field: "reachUnits").ValueKind is JsonValueKind.Null,
                field: "reachUnits");
        Require(condition: !ranged || CampaignFields.Find(parent: row, field: "force") is null, field: "force");
        return new AttackDefinition(
                damage: Number(parent: row, field: "damage", minimum: 0,
                        maximum: RunCombatDefinitions.MaximumDamage),
                interval: Milliseconds(root: row, name: "intervalSeconds",
                        minimum: RunDefinitions.MinimumAttackIntervalSeconds),
                reach: ranged ? null : Number(parent: row, field: "reachUnits", minimum: 0.001m, maximum: 1000)
                        * RunWorld.SubunitsPerUnit,
                stamina: Number(parent: row, field: "staminaCost", minimum: 0.001m, maximum: 10000),
                force: ranged ? 0 : Number(parent: row, field: "force", minimum: 0,
                        maximum: ImpactReader.MaximumForce));
    }

    private static ImmutableDictionary<string, ArmorDefinition> ReadArmor(JsonElement root,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableDictionary<string, ArmorDefinition>.Builder rules =
                ImmutableDictionary.CreateBuilder<string, ArmorDefinition>(
                        keyComparer: StringComparer.Ordinal);
        foreach (JsonElement armor in JsonFields.Array(parent: root, field: "armor").EnumerateArray())
        {
            string id = Text(parent: armor, field: "itemRef");
            Require(condition: (id is "IT-18" or "IT-19" or "IT-20") && !rules.ContainsKey(key: id)
                    && Number(parent: armor, field: "maximumDurability", minimum: 1, maximum: 10000)
                            == items[id].MaximumCondition, field: "armor." + id);
            rules.Add(key: id, value: new ArmorDefinition(
                    reduction: Number(parent: armor, field: "reductionFraction", minimum: 0, maximum: 1),
                    wear: Number(parent: armor, field: "rawDamageWearFraction", minimum: 0, maximum: 1)));
        }

        Require(condition: rules.Count == 3, field: "armor.itemRef");
        return rules.ToImmutable();
    }

    private static ImmutableDictionary<string, ShieldDefinition> ReadShields(JsonElement root)
    {
        ImmutableDictionary<string, ShieldDefinition>.Builder rules =
                ImmutableDictionary.CreateBuilder<string, ShieldDefinition>(keyComparer: StringComparer.Ordinal);
        foreach (JsonElement shield in JsonFields.Array(parent: root, field: "shields").EnumerateArray())
        {
            string id = Text(parent: shield, field: "itemRef");
            Require(condition: id is "IT-31" && !rules.ContainsKey(key: id), field: "shields." + id);
            rules.Add(key: id, value: new ShieldDefinition(
                    stamina: Number(parent: shield, field: "staminaCost", minimum: 0.001m, maximum: 10000),
                    wear: Number(parent: shield, field: "wear", minimum: 0, maximum: 10000),
                    raiseRange: Number(parent: shield, field: "raiseRangeUnits", minimum: 0.001m, maximum: 1000)
                            * RunWorld.SubunitsPerUnit));
        }

        Require(condition: rules.Count == 1, field: "shields.itemRef");
        return rules.ToImmutable();
    }

    private static void CheckCombatPolicies(JsonElement root, JsonElement arrow, JsonElement wear)
    {
        _ = Number(parent: root, field: "friendlyDamageMultiplier", minimum: 0, maximum: 0);
        Require(condition: Text(parent: root, field: "armorCombination") is "multiplicative"
                && Text(parent: root, field: "armorWearSource") is "same-raw-hit-no-extra-damage"
                && Flag(parent: root, field: "armorAppliesPerHit"), field: "armorCombination");
        Require(condition: Flag(parent: arrow, field: "stopAtTerrain")
                && Flag(parent: arrow, field: "stopAtFirstEligibleHit")
                && Flag(parent: arrow, field: "alliedPassThrough") && !Flag(parent: arrow, field: "recoverable")
                && !Flag(parent: arrow, field: "areaDamage") && !Flag(parent: arrow, field: "lingeringEffect"),
                field: "projectiles.arrow");
        Require(condition: !Flag(parent: wear, field: "zeroWeaponUsable")
                && !Flag(parent: wear, field: "zeroArmorProtects") && Flag(parent: wear, field: "retainBrokenItems")
                && !Flag(parent: wear, field: "ordinaryClothingWears") && !Flag(parent: wear, field: "repairAllowed"),
                field: "durability");
        JsonElement hands = Field(parent: root, field: "handRules");
        Require(condition: Text(parent: hands, field: "bowOtherHand") is "IT-02"
                && !Flag(parent: hands, field: "playerAutoRefill") && Flag(parent: hands, field: "actualArrowsConsumed")
                && Text(parent: hands, field: "emptyHandsAttack") is "survivor.fists"
                && Flag(parent: hands, field: "dualOneHanded")
                && Text(parent: hands, field: "dualInterval") is "maximum-of-both"
                && Text(parent: hands, field: "dualStamina") is "sum-of-both"
                && Text(parent: hands, field: "dualTargets") is "independent-per-weapon-may-share-target"
                && Integer(parent: hands, field: "targetsPerWeaponSwing", minimum: 1, maximum: 1) == 1,
                field: "handRules");
    }
}
