using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampaignTableNumbers;
using static KingdomZombies.Verification.Tests.CampaignTableRuleTests;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the field reference names the limits that the loader has: for every number of the campaign tables, and
/// of the parts of the combat table that belong to the campaign and to the force of a blow, the lowest and the highest
/// documented value load, and a value a little beyond each of them is refused.
/// </summary>
[Trait("Tier", "1")]
public sealed partial class CampaignTableLimitsTests
{
    /// <summary>
    /// A limit that names no other value holds alone. Every other limit loads together with the values that must change
    /// with it, and its text names them.
    /// </summary>
    [Theory]
    [InlineData(Zombies)]
    [InlineData(Loot)]
    [InlineData(Progression)]
    [InlineData(Portals)]
    [InlineData(Combat)]
    public void DocumentedLimit_IsTheLimitOfTheLoader(string path)
    {
        Dictionary<string, FieldLimit> limits = Documented(path: path);
        limits.Keys.ShouldBe(expected: Numbers(node: Table(path: path)).Where(predicate: field => Campaign(path: path,
                field: field)));
        _ = limits.Remove(key: "/version");
        limits.SelectMany(selector: pair => Faults(path: path, field: pair.Key, limit: pair.Value)).ShouldBeEmpty();
    }

    /// <summary>Every value that a text about a limit names stands in the table that it names.</summary>
    [Theory]
    [InlineData(Zombies)]
    [InlineData(Loot)]
    [InlineData(Progression)]
    [InlineData(Portals)]
    [InlineData(Combat)]
    public void DocumentedLimit_NamesValuesThatExist(string path)
    {
        (string table, string field)[] named = [.. Documented(path: path).Values.SelectMany(selector: limit =>
                Pointer().Matches(input: limit.Follows ?? "")).Select(selector: match => (
                        match.Groups["table"] is { Success: true } table ? table.Value : path,
                        match.Groups["field"].Value.Replace(oldChar: '*', newChar: '0'))).Distinct()];
        named.ShouldNotBeEmpty();
        named.Where(predicate: name => At(node: Table(path: name.table), field: name.field) is null).ShouldBeEmpty();
    }

    /// <summary>
    /// Reads the limits of every number of a table from the field reference that the game packages. Of the combat table
    /// it gives only the numbers that belong to the campaign.
    /// </summary>
    internal static Dictionary<string, FieldLimit> Documented(string path)
    {
        using var schema = JsonDocument.Parse(json: File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/schema", path3: path is Combat ? "fields-items-combat.json"
                        : "fields-zombies.json")));
        JsonElement table = schema.RootElement.GetProperty(propertyName: "files").EnumerateArray().Single(
                predicate: file => Text(row: file, name: "path").EndsWith(value: path,
                        comparisonType: StringComparison.Ordinal));
        return table.GetProperty(propertyName: "fields").EnumerateArray().Where(predicate: row =>
                Text(row: row, name: "type") is "number" && Campaign(path: path, field: Text(row: row, name: "path")))
                .ToDictionary(keySelector: row => Text(row: row, name: "path"), elementSelector: row => Limit(
                        allowed: row.GetProperty(propertyName: "allowed")), comparer: StringComparer.Ordinal);
    }

    private const string Force = "/force";

    /// <summary>
    /// Is true for every number of a campaign table, and in the combat table for the spit, the number of zombies that
    /// can strike one target, the gravity of the arrow, and the force of a blow with what it does.
    /// </summary>
    private static bool Campaign(string path, string field)
    {
        string[] parts = ["/attacks/6/", "/projectiles/1/", "/contactLimits/", "/impact/",
            "/projectiles/0/gravityUnitsPerSecondSquared"];
        return path is not Combat || field.EndsWith(value: Force, comparisonType: StringComparison.Ordinal)
                || parts.Any(predicate: part => field.StartsWith(value: part,
                        comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// Is true when the reason names only the number of a blow itself. The reader of these numbers gives the field, but
    /// no limits.
    /// </summary>
    private static bool Blow(string field, string? reason)
    {
        string? name = field.StartsWith(value: "/impact/", comparisonType: StringComparison.Ordinal)
                ? field[1..].Replace(oldChar: '/', newChar: '.')
                : field.EndsWith(value: Force, comparisonType: StringComparison.Ordinal) ? Force[1..] : null;
        return name is not null && reason?.EndsWith(value: ": " + name, comparisonType: StringComparison.Ordinal)
                == true;
    }

    private static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString().ShouldNotBeNull();
    }

    private static FieldLimit Limit(JsonElement allowed)
    {
        return new FieldLimit
        {
            Lowest = allowed.GetProperty(propertyName: "minimum").GetDecimal(),
            Highest = allowed.GetProperty(propertyName: "maximum").GetDecimal(),
            Whole = allowed.GetProperty(propertyName: "integer").GetBoolean(),
            Follows = allowed.TryGetProperty(propertyName: "follows", value: out JsonElement text) ? text.GetString()
                    : null,
        };
    }

    private static IEnumerable<string> Faults(string path, string field, FieldLimit limit)
    {
        const decimal Fraction = 0.001m;
        decimal step = limit.Whole ? 1 : Fraction;
        foreach ((decimal value, decimal beyond) in new[]
        {
            (limit.Lowest, limit.Lowest - step), (limit.Highest, limit.Highest + step),
        })
        {
            string? refused = Message(edits: [.. Together(path: path, field: field, value: value)]);
            if (refused is not null)
            {
                yield return FormattableString.Invariant(formattable: $"{field} {value} does not load: {refused}");
            }

            string? reason = Message(edits: [.. Together(path: path, field: field, value: beyond)]);
            if (reason is null)
            {
                yield return FormattableString.Invariant(formattable: $"{field} {beyond} loads");
            }

            if (limit.Follows is null && (Message(edits: (path, field, value)) is not null
                    || !(Own().IsMatch(input: reason ?? "") || Blow(field: field, reason: reason))))
            {
                yield return FormattableString.Invariant(
                        formattable: $"{field} {value} depends on another value, and no text says so: {reason}");
            }
        }

        decimal broken = limit.Lowest + (limit.Whole ? 0.5m : Fraction);
        if (limit.Whole == Message(edits: [.. Together(path: path, field: field, value: broken)]) is null)
        {
            yield return FormattableString.Invariant(
                    formattable: $"{field} {broken} contradicts integer {limit.Whole}");
        }
    }

    /// <summary>Matches the reason of a limit that the field has on its own.</summary>
    [GeneratedRegex(pattern: "must be a (whole )?number from|whole weights", options: RegexOptions.CultureInvariant
            | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Own();

    /// <summary>Matches the steps to a value, and the table when it is another one.</summary>
    [GeneratedRegex(pattern: @"(?<![\w-])(?<field>(/[\w*]+)+)( of (?<table>content/config/[\w-]+\.json))?",
            options: RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
            matchTimeoutMilliseconds: 1000)]
    private static partial Regex Pointer();

    /// <summary>The documented limits of a number, and the text about the values that they depend on.</summary>
    internal sealed record FieldLimit
    {
        internal required decimal Lowest { get; init; }

        internal required decimal Highest { get; init; }

        internal required bool Whole { get; init; }

        internal required string? Follows { get; init; }
    }
}
