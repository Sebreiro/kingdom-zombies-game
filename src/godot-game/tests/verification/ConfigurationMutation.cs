using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Fight;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Finds the fields of a configuration file, and gives the file with one other value. A path has the names from the
/// root with dots between them, and a row of a list has its index, like <c>stages.2.days</c>.
/// </summary>
internal static class ConfigurationMutation
{
    /// <summary>
    /// Gets the path of each member and each row once, in the order of the file. Rows of one list count as the same,
    /// so a field of a row stands here with the first row that has it.
    /// </summary>
    internal static ImmutableArray<string> Fields(string json)
    {
        var known = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<string>.Builder paths = ImmutableArray.CreateBuilder<string>();
        Walk(node: Root(json: json), path: "", kind: "", known: known, paths: paths);
        return paths.ToImmutable();
    }

    /// <summary>Gets the value at a path, or null when the file has nothing there or a null.</summary>
    internal static JsonNode? At(string json, string path)
    {
        return Has(json: json, path: path, value: out JsonNode? value) ? value : null;
    }

    /// <summary>Says whether the file has something at a path, also when it is a null.</summary>
    internal static bool Has(string json, string path, out JsonNode? value)
    {
        value = Root(json: json);
        foreach (string step in path.Split(separator: '.', options: StringSplitOptions.RemoveEmptyEntries))
        {
            if (value is JsonObject members && members.TryGetPropertyValue(propertyName: step, jsonNode: out value))
            {
                continue;
            }

            if (value is JsonArray rows && int.TryParse(s: step, provider: CultureInfo.InvariantCulture,
                    result: out int row) && row < rows.Count)
            {
                value = rows[row];
                continue;
            }

            value = null;
            return false;
        }

        return true;
    }

    /// <summary>Gives the file with another value, written as JSON, at a path.</summary>
    internal static string With(string json, string path, string raw)
    {
        JsonNode root = Root(json: json);
        (JsonNode owner, string step) = Owner(root: root, path: path);
        var value = JsonNode.Parse(json: raw);
        if (owner is JsonArray rows)
        {
            rows[int.Parse(s: step, provider: CultureInfo.InvariantCulture)] = value;
        }
        else
        {
            owner[step] = value;
        }

        return root.ToJsonString();
    }

    /// <summary>Gives the file without the member or the row at a path.</summary>
    internal static string Without(string json, string path)
    {
        JsonNode root = Root(json: json);
        (JsonNode owner, string step) = Owner(root: root, path: path);
        if (owner is JsonArray rows)
        {
            rows.RemoveAt(index: int.Parse(s: step, provider: CultureInfo.InvariantCulture));
        }
        else
        {
            owner.AsObject().Remove(propertyName: step).ShouldBeTrue(customMessage: path);
        }

        return root.ToJsonString();
    }

    /// <summary>
    /// Gets every value that the loaded files gave to the game, one line for each, like <c>Camp.Time.Night = 300</c>.
    /// It reads the stored fields and not the properties, so a value that is only computed does not stand here twice.
    /// Rows of a list have their index. The entries of a table stand in the order of their keys.
    /// </summary>
    internal static ImmutableArray<string> Show(RunDefinitions definitions)
    {
        return Lines(value: definitions);
    }

    /// <summary>Lists every stored value of a record that the client keeps, with the values below it.</summary>
    internal static ImmutableArray<string> Lines(object value)
    {
        ImmutableArray<string>.Builder lines = ImmutableArray.CreateBuilder<string>();
        Show(value: value, path: "", depth: 0, lines: lines);
        return lines.ToImmutable();
    }

    private const int MaximumDepth = 24;

    private static void Show(object? value, string path, int depth, ImmutableArray<string>.Builder lines)
    {
        depth.ShouldBeLessThan(expected: MaximumDepth, customMessage: path);
        if (value is null or string or decimal or JsonElement || value.GetType() is { IsPrimitive: true }
                or { IsEnum: true })
        {
            string text = value is JsonElement json ? json.GetRawText() : string.Create(
                    provider: CultureInfo.InvariantCulture, handler: $"{value ?? "nothing"}");
            lines.Add(item: path + " = " + text);
            return;
        }

        if (value is IEnumerable)
        {
            (string step, object? child)[] rows = [.. Rows(value: value)];
            lines.Add(item: path + ".Count = " + rows.Length.ToString(provider: CultureInfo.InvariantCulture));
            foreach ((string step, object? child) in rows)
            {
                Show(value: child, path: path + "." + step, depth: depth + 1, lines: lines);
            }

            return;
        }

        foreach ((string name, object? child) in Stored(value: value))
        {
            Show(value: child, path: path.Length == 0 ? name : path + "." + name, depth: depth + 1, lines: lines);
        }
    }

    private static IEnumerable<(string step, object? child)> Rows(object value)
    {
        return value is IDictionary table
                ? table.Keys.Cast<string>().Order(comparer: StringComparer.Ordinal).Select(selector: key =>
                        (key, table[key: key]))
                : ((IEnumerable)value).Cast<object?>().Select(selector: (row, index) => (index.ToString(
                        provider: CultureInfo.InvariantCulture), row));
    }

    /// <summary>Gets the stored fields of a value of the core or of a tuple, with those of its base types.</summary>
    private static IEnumerable<(string name, object? value)> Stored(object value)
    {
        Type type = value.GetType();
        string full = type.FullName ?? "";
        bool known = type.Assembly == typeof(RunDefinitions).Assembly || type.Assembly == typeof(FightNumbers).Assembly
                || full.StartsWith(value: "System.ValueTuple", comparisonType: StringComparison.Ordinal);
        known.ShouldBeTrue(customMessage: full);
        for (Type? part = type; part is not null && part != typeof(object); part = part.BaseType)
        {
            foreach (FieldInfo field in part.GetFields(bindingAttr: BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                string name = field.Name.Split(separator: ['<', '>'],
                        options: StringSplitOptions.RemoveEmptyEntries)[0];
                yield return (name, field.GetValue(obj: value));
            }
        }
    }

    private static JsonNode Root(string json)
    {
        return JsonNode.Parse(json: json).ShouldNotBeNull();
    }

    private static (JsonNode owner, string step) Owner(JsonNode root, string path)
    {
        string[] steps = path.Split(separator: '.');
        JsonNode owner = steps[..^1].Aggregate(seed: root, func: (node, step) => (node is JsonArray rows
                ? rows[int.Parse(s: step, provider: CultureInfo.InvariantCulture)] : node[step]).ShouldNotBeNull());
        return (owner, steps[^1]);
    }

    private static void Walk(JsonNode? node, string path, string kind, HashSet<string> known,
            ImmutableArray<string>.Builder paths)
    {
        IEnumerable<(string step, string kind, JsonNode? node)> children = node switch
        {
            JsonObject members => members.Select(selector: member => (member.Key, member.Key, member.Value)),
            JsonArray rows => rows.Select(selector: (row, index) => (index.ToString(
                    provider: CultureInfo.InvariantCulture), "*", row)),
            _ => [],
        };
        foreach ((string step, string part, JsonNode? child) in children)
        {
            step.Contains(value: '.', comparisonType: StringComparison.Ordinal).ShouldBeFalse(customMessage: step);
            string next = path.Length == 0 ? step : path + "." + step;
            string same = kind + "." + part;
            if (known.Add(item: same))
            {
                paths.Add(item: next);
            }

            Walk(node: child, path: next, kind: same, known: known, paths: paths);
        }
    }
}
