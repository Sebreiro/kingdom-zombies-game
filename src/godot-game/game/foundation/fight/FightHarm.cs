using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Works out how much health a hit took, for the amount of blood. The host does not publish it, so it follows from the
/// tables of the run, the weapon, the kind of the attacker and the usable armour of the body, as the rules count it.
/// </summary>
internal sealed class FightHarm
{
    internal const string CombatPath = "content/config/combat.json";
    internal const string ZombiesPath = "content/config/zombies.json";
    internal const int MaximumBytes = 1_048_576;

    /// <summary>
    /// Reads both tables of the rules that count now. In a run they are those of the run, on a guest those of its host.
    /// </summary>
    internal static FightHarm Read(RuleSource rules)
    {
        return Parse(combat: Table(rules: rules, path: CombatPath), zombies: Table(rules: rules, path: ZombiesPath));
    }

    /// <summary>
    /// Reads both tables. A wrong one throws an InvalidDataException that starts with FIGHT_HARM.
    /// </summary>
    internal static FightHarm Parse(ReadOnlyMemory<byte> combat, ReadOnlyMemory<byte> zombies)
    {
        try
        {
            using var rules = JsonDocument.Parse(utf8Json: combat);
            using var kinds = JsonDocument.Parse(utf8Json: zombies);
            return new FightHarm(combat: rules.RootElement, zombies: kinds.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                or FormatException or ArgumentException)
        {
            throw new InvalidDataException(message: "FIGHT_HARM " + error.Message, innerException: error);
        }
    }

    /// <summary>Gets the health that a hit took from a body. A kick takes none.</summary>
    internal double Of(FightHit hit, EquipmentProjectionSubject victim)
    {
        double left = 1;
        foreach (EquipmentProjectionLayer layer in victim.Layers)
        {
            left *= layer.Broken ? 1 : 1 - _armor.GetValueOrDefault(key: layer.Item);
        }

        return Raw(hit: hit) * (hit.Heavy ? _heavy : 1) * Math.Max(val1: 1 - _most, val2: left) * hit.Count;
    }

    private const string Fists = "survivor.fists";

    /// <summary>The attacks that somebody can do. The rules ignore every other row, and so does this.</summary>
    private static readonly string[] _known = [Fists, "spitter.spit", "weapon.knife", "weapon.club", "weapon.machete",
        "weapon.bat", "weapon.bow", "weapon.hammer", "weapon.axe"];
    private readonly Dictionary<string, double> _attacks;
    private readonly Dictionary<string, double> _items;
    private readonly Dictionary<string, double> _armor;
    private readonly Dictionary<string, (double Fist, double Weapon)> _kinds;
    private readonly double _heavy;
    private readonly double _most;

    private FightHarm(JsonElement combat, JsonElement zombies)
    {
        JsonElement[] attacks = [.. combat.GetProperty(propertyName: "attacks").EnumerateArray().Where(
                predicate: row => _known.Contains(value: Text(row: row, name: "attackId"),
                        comparer: StringComparer.Ordinal))];
        _attacks = attacks.ToDictionary(keySelector: row => Text(row: row, name: "attackId"),
                elementSelector: row => Number(row: row, name: "damage"), comparer: StringComparer.Ordinal);
        IEnumerable<JsonElement> armed = attacks.Where(predicate: row => row.GetProperty(propertyName: "itemRef")
                .ValueKind is JsonValueKind.String);
        _items = armed.ToDictionary(keySelector: row => Text(row: row, name: "itemRef"),
                elementSelector: row => Number(row: row, name: "damage"), comparer: StringComparer.Ordinal);
        _armor = combat.GetProperty(propertyName: "armor").EnumerateArray().ToDictionary(
                keySelector: row => Text(row: row, name: "itemRef"),
                elementSelector: row => Number(row: row, name: "reductionFraction"), comparer: StringComparer.Ordinal);
        _kinds = zombies.GetProperty(propertyName: "archetypes").EnumerateArray().ToDictionary(
                keySelector: row => Text(row: row, name: "archetypeId"), elementSelector: Strength,
                comparer: StringComparer.Ordinal);
        _heavy = Number(row: combat.GetProperty(propertyName: "impact").GetProperty(propertyName: "heavy"),
                name: "damageFactor");
        _most = Number(row: combat, name: "maximumReductionFraction");
        _ = _attacks[Fists] + _attacks["spitter.spit"] + _items["IT-07"] + _items["IT-03"] + _items["IT-04"];
    }

    private static byte[] Table(RuleSource rules, string path)
    {
        return rules.Read(path: path) is { Length: > 0 and <= MaximumBytes } bytes ? bytes
                : throw new InvalidDataException(message: "FIGHT_HARM " + path);
    }

    private double Raw(FightHit hit)
    {
        if (hit.Kind is RigNames.Kick)
        {
            return 0;
        }

        if (hit.Blow is not { } blow)
        {
            return hit.Kind switch
            {
                "arrow" => _items["IT-07"],
                "spit" => _attacks["spitter.spit"],
                RigNames.Punch => _attacks[Fists],
                RigNames.Thrust => _items["IT-03"],
                _ => _items["IT-04"],
            };
        }

        (double fist, double weapon) = blow.Actor.Archetype is { } kind && _kinds.TryGetValue(key: kind,
                value: out (double Fist, double Weapon) zombie) ? zombie : (_attacks[Fists], 1);
        return blow.Item is { } item ? _items.GetValueOrDefault(key: item, defaultValue: _attacks[Fists]) * weapon
                : fist;
    }

    private static (double, double) Strength(JsonElement row)
    {
        return (Number(row: row, name: "unarmedDamage"), Number(row: row, name: "weaponDamageMultiplier"));
    }

    private static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString() ?? throw new FormatException(message: name);
    }

    private static double Number(JsonElement row, string name)
    {
        double value = row.GetProperty(propertyName: name).GetDouble();
        return value >= 0 && double.IsFinite(d: value) ? value : throw new FormatException(message: name);
    }
}
