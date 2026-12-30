using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Inspection.Fight;

/// <summary>
/// The numbers of a fight out of the content files of the game, and what they do to a body: the force of a blow above
/// the weight of the body pushes it, makes it stagger or throws it down.
/// </summary>
internal sealed class FightRules
{
    internal const string CombatPath = "content/config/combat.json";
    internal const string ZombiesPath = "content/config/zombies.json";

    internal FightRules(Func<string, byte[]?> read)
    {
        JsonElement combat = Document(read: read, path: CombatPath);
        _attacks = Member(row: combat, name: "attacks", kind: JsonValueKind.Array);
        _impact = Member(row: combat, name: "impact", kind: JsonValueKind.Object);
        _archetypes = Member(row: Document(read: read, path: ZombiesPath), name: "archetypes",
                kind: JsonValueKind.Array);
    }

    /// <summary>
    /// Gets what the blow of a situation does and when. A body that dies of it is neither pushed nor thrown down.
    /// </summary>
    internal FightOutcome Outcome(FightSituation situation)
    {
        if (situation.Striker is not { } striker)
        {
            return new FightOutcome();
        }

        (double force, double damage, double interval) = Blow(striker: striker, move: situation.Move);
        double windUp = situation.Move switch
        {
            FightMove.Heavy => Number(row: Part(name: "heavy"), name: "windUpSeconds"),
            FightMove.Blow => Number(row: Kind(archetype: striker.Archetype), name: "windUpSeconds"),
            _ => 0,
        };
        double weight = situation.Target.Archetype is { } kind ? Number(row: Kind(archetype: kind), name: "weight")
                : Number(row: _impact, name: "survivorWeight");
        double margin = situation.Kills ? 0 : Math.Max(val1: 0, val2: force - weight);
        bool down = situation.Move is not FightMove.Shove
                && margin >= Number(row: _impact, name: "knockdownMargin");
        return new FightOutcome
        {
            Kind = situation.Move is FightMove.Shove ? "kick" : striker.Weapon switch
            {
                null => "punch",
                "IT-03" => "thrust",
                _ => "swing",
            },
            Damage = damage,
            Interval = Milliseconds(seconds: interval),
            WindUp = Milliseconds(seconds: windUp),
            Effect = down ? "down" : margin > 0 ? "stagger" : "none",
            Push = (int)Math.Round(a: 10 * Math.Min(val1: margin * Number(row: _impact, name: "pushUnitsPerPoint"),
                    val2: Number(row: _impact, name: "pushMaximumUnits"))),
            Down = down ? Milliseconds(seconds: Number(row: _impact, name: "downSeconds")
                    + Number(row: _impact, name: "riseSeconds")) : 0,
        };
    }

    private readonly JsonElement _attacks;
    private readonly JsonElement _impact;
    private readonly JsonElement _archetypes;

    private (double Force, double Damage, double Interval) Blow(FightFighter striker, FightMove move)
    {
        if (move is FightMove.Shove)
        {
            JsonElement shove = Part(name: "shove");
            return (Number(row: shove, name: "force"), 0, Number(row: shove, name: "intervalSeconds"));
        }

        if (move is FightMove.Blow)
        {
            JsonElement kind = Kind(archetype: striker.Archetype);
            return (Number(row: kind, name: "unarmedForce"), Number(row: kind, name: "unarmedDamage"),
                    Number(row: kind, name: "unarmedIntervalSeconds"));
        }

        JsonElement attack = striker.Weapon is { } weapon ? Row(rows: _attacks, key: "itemRef", id: weapon)
                : Row(rows: _attacks, key: "attackId", id: "survivor.fists");
        (double force, double damage, double interval) = (Number(row: attack, name: "force"),
                Number(row: attack, name: "damage"), Number(row: attack, name: "intervalSeconds"));
        if (move is not FightMove.Heavy)
        {
            return (force, damage, interval);
        }

        JsonElement heavy = Part(name: "heavy");
        return (force * Number(row: heavy, name: "forceFactor"), damage * Number(row: heavy, name: "damageFactor"),
                interval * Number(row: heavy, name: "intervalFactor"));
    }

    private JsonElement Part(string name)
    {
        return Member(row: _impact, name: name, kind: JsonValueKind.Object);
    }

    private JsonElement Kind(string? archetype)
    {
        return Row(rows: _archetypes, key: "archetypeId", id: archetype ?? "");
    }

    private static JsonElement Row(JsonElement rows, string key, string id)
    {
        JsonElement found = rows.EnumerateArray().FirstOrDefault(predicate: row => IsText(
                value: Member(row: row, name: key), text: id));
        return found.ValueKind is JsonValueKind.Object ? found
                : throw new InvalidDataException(message: "FIGHT_RULE " + key + " " + id);
    }

    private static bool IsText(JsonElement value, string text)
    {
        return value.ValueKind is JsonValueKind.String && value.ValueEquals(text: text);
    }

    private static double Number(JsonElement row, string name)
    {
        return Member(row: row, name: name, kind: JsonValueKind.Number).GetDouble();
    }

    /// <summary>
    /// Gets a field of a content file. A field that is missing or of another type is an error that names it, so the
    /// page can show what to repair. Without a kind every type is right: fists have no item.
    /// </summary>
    private static JsonElement Member(JsonElement row, string name, JsonValueKind? kind = null)
    {
        if (row.ValueKind is not JsonValueKind.Object || !row.TryGetProperty(propertyName: name,
                value: out JsonElement value))
        {
            throw new InvalidDataException(message: "FIGHT_FIELD " + name + " is missing");
        }

        return kind is null || value.ValueKind == kind ? value : throw new InvalidDataException(
                message: "FIGHT_FIELD " + name + " is " + value.ValueKind + " and not " + kind);
    }

    private static int Milliseconds(double seconds)
    {
        return (int)Math.Round(a: seconds * 1000);
    }

    private static JsonElement Document(Func<string, byte[]?> read, string path)
    {
        using var document = JsonDocument.Parse(utf8Json: read(arg: path)
                ?? throw new InvalidDataException(message: "FIGHT_CONTENT " + path));
        return document.RootElement.Clone();
    }
}
