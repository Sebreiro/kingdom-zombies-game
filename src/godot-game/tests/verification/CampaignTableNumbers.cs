using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shouldly;
using static KingdomZombies.Verification.Tests.CampaignTableRuleTests;

namespace KingdomZombies.Verification.Tests;

/// <summary>Lists the numbers of the campaign tables, and the other values that must change with each one.</summary>
internal static class CampaignTableNumbers
{
    /// <summary>Lists every number below a node, by the steps to it.</summary>
    internal static IEnumerable<string> Numbers(JsonNode? node, string at = "")
    {
        return node switch
        {
            JsonObject part => part.SelectMany(selector: pair => Numbers(node: pair.Value, at: at + "/" + pair.Key)),
            JsonArray list => list.Index().SelectMany(selector: row => Numbers(node: row.Item, at: at + "/"
                    + row.Index.ToString(provider: CultureInfo.InvariantCulture))),
            JsonValue value when value.GetValueKind() is JsonValueKind.Number => [at],
            _ => [],
        };
    }

    /// <summary>Gets a node by the steps to it, or null when a step is not there.</summary>
    internal static JsonNode? At(JsonNode? node, string field)
    {
        return field.Split(separator: '/').Skip(count: 1).Aggregate(seed: node, func: (part, step) => part switch
        {
            JsonObject row => row[propertyName: step],
            JsonArray list => list[index: int.Parse(s: step, provider: CultureInfo.InvariantCulture)],
            _ => null,
        });
    }

    /// <summary>Sets one number, together with the other values that the tables need to stay in step with it.</summary>
    internal static IEnumerable<(string path, string field, JsonNode? value)> Together(string path, string field,
            decimal value)
    {
        return [(path, field, value), .. path switch
        {
            Portals when _shared.TryGetValue(key: field, value: out string? copy) => [(Jobs, copy, value)],
            Portals when field is "/regular/releaseSeconds" => [(Progression, field, value)],
            Progression when field is "/regular/releaseSeconds" => [(Portals, field, value)],
            Combat when field is Range or Reach => [(path, Range, value), (path, Reach, value)],
            Portals => Squad(field: field, value: value),
            Progression when field is "/intervalDays" or "/originDay" => Days(field: field, value: value),
            _ => [.. Pair(path: path, field: field, value: value), .. Weights(path: path, field: field, value: value)],
        }];
    }

    private const string Range = "/projectiles/1/targetRangeUnits";
    private const string Reach = "/attacks/6/reachUnits";
    private const string Time = "content/config/time.json";

    /// <summary>The numbers of a rally that stand in two tables.</summary>
    private static readonly Dictionary<string, string> _shared = new(comparer: StringComparer.Ordinal)
    {
        ["/rally/price"] = "/army/assaultPrice",
        ["/rally/locationInsideWallUnits"] = "/army/rallyInsideWallUnits",
        ["/rally/threatEngagementUnits"] = "/army/threatEngagementUnits",
        ["/rally/archerFiringUnits"] = "/army/archerFiringUnits",
        ["/rally/rebalanceSeconds"] = "/army/rebalanceIntervalSeconds",
    };

    private static decimal Number(JsonNode? node, string field)
    {
        return At(node: node, field: field).ShouldNotBeNull().GetValue<decimal>();
    }

    /// <summary>The squad is the melee fighters and the archers together, and it stands in two tables.</summary>
    private static IEnumerable<(string, string, JsonNode?)> Squad(string field, decimal value)
    {
        const decimal Most = 100;
        const decimal Half = 4;
        (decimal melee, decimal archers)? squad = field switch
        {
            "/rally/squadSize" => (Math.Max(val1: value - Half, val2: 0), Math.Min(val1: value, val2: Half)),
            "/rally/preferredMelee" => (value, Math.Clamp(value: Most - value, min: 0, max: Half)),
            "/rally/preferredArchers" => (Math.Clamp(value: Most - value, min: 0, max: Half), value),
            _ => null,
        };
        return squad is not { } split ? [] : new (string name, decimal number)[]
        {
            ("preferredMelee", split.melee), ("preferredArchers", split.archers),
            ("squadSize", split.melee + split.archers),
        }.SelectMany(selector: part => new (string, string, JsonNode?)[]
        {
            (Portals, "/rally/" + part.name, part.number), (Jobs, "/army/" + part.name, part.number),
        });
    }

    /// <summary>The first day and the length of a stage stand in the time table too, and they give every day.</summary>
    private static IEnumerable<(string, string, JsonNode?)> Days(string field, decimal value)
    {
        JsonNode table = Table(path: Progression);
        decimal length = field is "/intervalDays" ? value : Number(node: table, field: "/intervalDays");
        decimal origin = field is "/originDay" ? value : Number(node: table, field: "/originDay");
        yield return field is "/intervalDays" ? (Time, "/escalationIntervalDays", value)
                : (Time, "/stageOriginDay", value);
        foreach (string day in Numbers(node: table).Where(predicate: name => name.Contains(value: "/days/",
                comparisonType: StringComparison.Ordinal)))
        {
            int stage = int.Parse(s: day.Split(separator: '/')[2], provider: CultureInfo.InvariantCulture);
            yield return (Progression, day, origin + (length * stage) + (day[^1] is '1' ? length - 1 : 0));
        }
    }

    /// <summary>The lowest amount of a pair cannot be above the highest one, and a text repeats the arrows.</summary>
    private static IEnumerable<(string, string, JsonNode?)> Pair(string path, string field, decimal value)
    {
        string pair = field[..field.LastIndexOf(value: '/')];
        if (path is not Loot || !(pair.EndsWith(value: "/money", comparisonType: StringComparison.Ordinal)
                || pair.EndsWith(value: "/arrows", comparisonType: StringComparison.Ordinal)
                || pair.EndsWith(value: "/quantity", comparisonType: StringComparison.Ordinal)))
        {
            yield break;
        }

        JsonNode table = Table(path: path);
        decimal lowest = field[^1] is '0' ? value : Math.Min(val1: value, val2: Number(node: table,
                field: pair + "/0"));
        decimal highest = field[^1] is '1' ? value : Math.Max(val1: value, val2: Number(node: table,
                field: pair + "/1"));
        yield return (path, pair + "/0", lowest);
        yield return (path, pair + "/1", highest);
        if (pair is "/guarantees/archer/arrows")
        {
            yield return (Zombies, "/archetypes/5/guarantee", FormattableString.Invariant(
                    formattable: $"usable-bow-and-{lowest}-{highest}-arrows"));
        }
    }

    /// <summary>The weights of a stage or of a quality add up to 100, so another one takes the rest.</summary>
    private static IEnumerable<(string, string, JsonNode?)> Weights(string path, string field, decimal value)
    {
        const decimal Sum = 100;
        string list = field[..field.LastIndexOf(value: '/')];
        if (!list.EndsWith(value: "/variantWeights", comparisonType: StringComparison.Ordinal)
                && !list.EndsWith(value: "/weaponWeights", comparisonType: StringComparison.Ordinal))
        {
            return [];
        }

        string other = field[^1] is '1' ? list + "/2" : list + "/1";
        return Numbers(node: At(node: Table(path: path), field: list), at: list).Where(predicate: weight =>
                !StringComparer.Ordinal.Equals(x: weight, y: field)).Select(selector: weight => (path, weight,
                        (JsonNode?)(StringComparer.Ordinal.Equals(x: weight, y: other) ? Sum - value : 0)));
    }
}
