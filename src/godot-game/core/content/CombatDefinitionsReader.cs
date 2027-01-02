using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads the DT-05 combat document: the fists, the five weapons, the arrow, armor and durability, checked against the
/// DT-04 item definitions and the fixed combat policies. The campaign reads the spit.
/// </summary>
internal static class CombatDefinitionsReader
{
    internal static RunCombatDefinitions ReadCombat(JsonElement root, ImmutableDictionary<string, ItemDefinition> items)
    {
        JsonElement attacks = JsonFields.Array(parent: root, field: "attacks");
        Dictionary<string, JsonElement> rows = IndexById(rows: attacks, field: "attackId");
        JsonElement fists = FieldFrom(rows: rows, id: "survivor.fists", list: attacks,
                field: "attackId", known: _attackIds);
        Expect(parent: fists, field: "attacks.survivor.fists", ("itemRef", null), ("projectile", null));
        JsonElement projectiles = JsonFields.Array(parent: root, field: "projectiles");
        JsonElement arrow = FieldFrom(rows: IndexById(rows: projectiles, field: "projectileId"), id: "arrow",
                list: projectiles, field: "projectileId", known: ["arrow", "spit"]);
        JsonElement wear = Field(parent: root, field: "durability");
        CheckCombatPolicies(root: root, arrow: arrow, wear: wear);
        (int structure, int survivor) = CampaignFields.Section(parent: root, field: "contactLimits",
                read: contacts => (Contacts(limits: contacts, field: "structure"),
                        Contacts(limits: contacts, field: "survivor")));
        AttackDefinition unarmed = ReadAttack(row: fists, ranged: false);
        ImmutableDictionary<string, AttackDefinition> weapons = ReadWeapons(rows: rows, list: attacks);
        return new RunCombatDefinitions(fists: unarmed, weapons: weapons,
                armorByItem: ReadArmor(root: root, items: items), arrow: ReadArrow(row: arrow),
                draw: ReadDraw(root: root),
                impact: ImpactReader.Read(root: root, melee: weapons.Values.Where(predicate: weapon =>
                        weapon.Reach is not null).Append(element: unarmed)),
                armorCap: Number(parent: root, field: "maximumReductionFraction", minimum: 0, maximum: 1),
                meleeWear: Number(parent: wear, field: "meleeLossPerSuccessfulStrike", minimum: 0, maximum: 10000),
                bowWear: Number(parent: wear, field: "bowLossPerShot", minimum: 0, maximum: 10000),
                structureContacts: structure, survivorContacts: survivor);
    }

    private static readonly ImmutableArray<(string id, string item)> _weapons =
    [
        ("weapon.knife", "IT-03"), ("weapon.club", "IT-04"), ("weapon.machete", "IT-05"), ("weapon.bat", "IT-06"),
        ("weapon.bow", "IT-07"), ("weapon.hammer", "IT-25"), ("weapon.axe", "IT-26"),
    ];

    /// <summary>All attacks of the file, with the one that the campaign reads.</summary>
    private static readonly ImmutableArray<string> _attackIds =
            ["survivor.fists", "spitter.spit", .. _weapons.Select(selector: weapon => weapon.id)];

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
    /// Reads no gravity at all, or one that is large enough to calculate the arc of a shot at a near target with. The
    /// host reads that 0 is allowed, and for a number just above it the smallest one that is.
    /// </summary>
    private static decimal ReadGravity(JsonElement row)
    {
        const string Name = "gravityUnitsPerSecondSquared";
        decimal gravity = -1;
        bool number = CampaignFields.Find(parent: row, field: Name) is { ValueKind: JsonValueKind.Number } value
                && value.TryGetDecimal(value: out gravity);
        return number && gravity is 0 or >= 0.001m and <= 1000 ? gravity
                : throw CampaignFields.Refuse(parent: row, field: Name,
                        reason: "must be 0 or a number from 0.001 to 1000",
                        cause: FaultCause.Between(minimum: number && gravity is > 0 and < 0.001m ? 0.001m : 0,
                                maximum: 1000));
    }

    private static BowDrawDefinition ReadDraw(JsonElement root)
    {
        JsonElement draw = Field(parent: root, field: "bowDraw");
        return new BowDrawDefinition(duration: Milliseconds(root: draw, name: "fullDrawSeconds", minimum: 0.001m),
                minimumSpeed: Number(parent: draw, field: "minimumSpeedFraction", minimum: 0.001m, maximum: 1),
                recovery: Number(parent: draw, field: "startAfterIntervalFraction", minimum: 0, maximum: 1));
    }

    private static ImmutableDictionary<string, AttackDefinition> ReadWeapons(
            Dictionary<string, JsonElement> rows, JsonElement list)
    {
        ImmutableDictionary<string, AttackDefinition>.Builder result =
                ImmutableDictionary.CreateBuilder<string, AttackDefinition>(
                        keyComparer: StringComparer.Ordinal);
        foreach ((string id, string item) in _weapons)
        {
            JsonElement row = FieldFrom(rows: rows, id: id, list: list, field: "attackId",
                    known: _attackIds);
            bool ranged = item is "IT-07";
            CheckOptional(row: row, field: "attacks." + id, member: "itemRef", expected: item);
            CheckOptional(row: row, field: "attacks." + id, member: "projectile", expected: ranged ? "arrow" : null);
            result.Add(key: item, value: ReadAttack(row: row, ranged: ranged));
        }

        return result.ToImmutable();
    }

    /// <summary>Checks a member that null can stand in. The log then gets the name of the row for it.</summary>
    private static void CheckOptional(JsonElement row, string field, string member, string? expected)
    {
        JsonElement value = Field(parent: row, field: member);
        Require(condition: expected is null || value.ValueKind is not JsonValueKind.Null, field: field, place: value,
                cause: FaultCause.Fixed(expected: expected ?? "null"));
        Expect(parent: row, field: field, (member, expected));
    }

    private static AttackDefinition ReadAttack(JsonElement row, bool ranged)
    {
        JsonElement reach = Field(parent: row, field: "reachUnits");
        Require(condition: !ranged || reach.ValueKind is JsonValueKind.Null, field: "reachUnits", place: reach,
                cause: FaultCause.Fixed(expected: "null"));
        JsonElement? force = CampaignFields.Find(parent: row, field: "force");
        Require(condition: !ranged || force is null, field: "force", place: force ?? row, cause: FaultCause.Unknown);
        return new AttackDefinition(
                damage: Number(parent: row, field: "damage", minimum: 0,
                        maximum: RunCombatDefinitions.MaximumDamage),
                interval: Milliseconds(root: row, name: "intervalSeconds",
                        minimum: RunDefinitions.MinimumAttackIntervalSeconds),
                reach: ranged ? null : Number(parent: row, field: "reachUnits", minimum: 0.001m, maximum: 1000)
                        * RunWorld.SubunitsPerUnit,
                stamina: Number(parent: row, field: "staminaCost", minimum: 0.001m, maximum: 10000),
                force: ranged ? 0 : CampaignFields.Exact(parent: row, field: "force", minimum: 0,
                        maximum: ImpactReader.MaximumForce));
    }

    private static ImmutableDictionary<string, ArmorDefinition> ReadArmor(JsonElement root,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableDictionary<string, ArmorDefinition>.Builder rules =
                ImmutableDictionary.CreateBuilder<string, ArmorDefinition>(
                        keyComparer: StringComparer.Ordinal);
        JsonElement list = JsonFields.Array(parent: root, field: "armor");
        foreach (JsonElement armor in list.EnumerateArray())
        {
            string id = Text(parent: armor, field: "itemRef");
            JsonElement item = Field(parent: armor, field: "itemRef");
            Require(condition: id is "IT-18" or "IT-19" or "IT-20", field: "armor." + id, place: item,
                    cause: FaultCause.Unknown);
            Require(condition: !rules.ContainsKey(key: id), field: "armor." + id, place: item,
                    cause: FaultCause.Twice);
            Require(condition: Number(parent: armor, field: "maximumDurability", minimum: 1, maximum: 10000)
                    == items[id].MaximumCondition, field: "armor." + id,
                    place: Field(parent: armor, field: "maximumDurability"),
                    cause: FaultCause.Relation(other: "items.json: " + id + ".conditionMaximum"));
            rules.Add(key: id, value: new ArmorDefinition(
                    reduction: Number(parent: armor, field: "reductionFraction", minimum: 0, maximum: 1),
                    wear: Number(parent: armor, field: "rawDamageWearFraction", minimum: 0, maximum: 1)));
        }

        Require(condition: rules.Count == 3, field: "armor.itemRef", place: list, cause: FaultCause.Entries);
        return rules.ToImmutable();
    }

    private static void CheckCombatPolicies(JsonElement root, JsonElement arrow, JsonElement wear)
    {
        _ = Number(parent: root, field: "friendlyDamageMultiplier", minimum: 0, maximum: 0);
        Expect(parent: root, field: "armorCombination", ("armorCombination", "multiplicative"),
                ("armorWearSource", "same-raw-hit-no-extra-damage"), ("armorAppliesPerHit", true));
        Expect(parent: arrow, field: "projectiles.arrow", ("stopAtTerrain", true), ("stopAtFirstEligibleHit", true),
                ("alliedPassThrough", true), ("recoverable", false), ("areaDamage", false), ("lingeringEffect", false));
        Expect(parent: wear, field: "durability", ("zeroWeaponUsable", false), ("zeroArmorProtects", false),
                ("retainBrokenItems", true), ("ordinaryClothingWears", false), ("repairAllowed", false));
        Expect(parent: Field(parent: root, field: "handRules"), field: "handRules", ("bowOtherHand", "IT-02"),
                ("playerAutoRefill", false), ("actualArrowsConsumed", true), ("emptyHandsAttack", "survivor.fists"),
                ("dualOneHanded", true), ("dualInterval", "maximum-of-both"), ("dualStamina", "sum-of-both"),
                ("dualTargets", "independent-per-weapon-may-share-target"), ("targetsPerWeaponSwing", 1));
    }
}
