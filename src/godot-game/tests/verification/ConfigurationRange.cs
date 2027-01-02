using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The numbers that the game accepts for one field, found by loading wrong ones. It asks the error for the limit, loads
/// the limit, and asks again until the limit loads or another field stands in the way.
/// </summary>
internal sealed record ConfigurationRange
{
    /// <summary>Gets the lowest number, or null when only another field decides it.</summary>
    internal decimal? Minimum { get; private init; }

    /// <summary>Gets the highest number, or null when only another field decides it.</summary>
    internal decimal? Maximum { get; private init; }

    /// <summary>
    /// Gets true when only a whole number loads and false when a fraction loads, or null when another rule stands
    /// before.
    /// </summary>
    internal bool? Whole { get; private init; }

    /// <summary>
    /// Gets the other fields that refuse one of the two limits, as the file and the path with a star for each row or
    /// name. The refusal can name several, and one of them is enough.
    /// </summary>
    internal ImmutableArray<ImmutableArray<string>> Others { get; private init; } = [];

    /// <summary>Gets the range and the other fields as one line for a failed test.</summary>
    internal string Text => FormattableString.Invariant(formattable: $"{Minimum}..{Maximum} whole {Whole} needs ")
            + string.Join(separator: ", ", values: Others.Select(selector: others => string.Join(separator: " or ",
                    values: others)));

    /// <summary>
    /// Finds the range of the number at a path of a file. A field that also takes 0, below its lowest other number, has
    /// 0 as the minimum.
    /// </summary>
    internal static ConfigurationRange Measure(string file, string json, string path)
    {
        decimal value = path[1..].Split(separator: '/').Aggregate(seed: JsonNode.Parse(json: json),
                func: (node, step) => node switch
                {
                    JsonArray rows => rows[index: int.Parse(s: step, provider: CultureInfo.InvariantCulture)],
                    JsonObject row => row[propertyName: step],
                    _ => null,
                }).ShouldNotBeNull().GetValue<decimal>();
        path = path[1..].Replace(oldChar: '/', newChar: '.');
        var others = new List<ImmutableArray<string>>();
        decimal? minimum = End(file: file, json: json, path: path, low: true, others: others);
        decimal? maximum = End(file: file, json: json, path: path, low: false, others: others);
        if (minimum > 0 && Refusal(file: file, json: json, path: path, value: 0) is null)
        {
            minimum = 0;
        }

        DefinitionFault? half = Refusal(file: file, json: json, path: path, value: value + 0.5m);
        bool? whole = half is null ? false : half.Reason is DefinitionReason.WholeRange ? true : null;
        return new ConfigurationRange { Minimum = minimum, Maximum = maximum, Whole = whole, Others = [.. others] };
    }

    /// <summary>
    /// Gets the field of the refusal and the other field that it names. The arrow is one row of the projectiles.
    /// </summary>
    internal static ImmutableArray<string> Named(DefinitionFault fault, string file)
    {
        string[] other = (fault.Other ?? "").Replace(oldValue: "projectiles.arrow", newValue: "projectiles",
                comparisonType: StringComparison.Ordinal).Split(separator: ": ");
        return [fault.File + " " + Last(path: fault.Field),
            (other.Length > 1 ? other[0] : fault.File.Length > 0 ? fault.File : file) + " " + Last(path: other[^1])];
    }

    private const string Folder = "content/config/";
    private const decimal Lowest = -1_000_001;
    private const decimal Highest = 1_000_000_001;

    /// <summary>
    /// Follows the errors from a number that is too low or too high to the last one that names no limit.
    /// </summary>
    private static decimal? End(string file, string json, string path, bool low, List<ImmutableArray<string>> others)
    {
        decimal? end = null;
        decimal next = low ? Lowest : Highest;
        while (Refusal(file: file, json: json, path: path, value: next) is { } fault)
        {
            bool own = StringComparer.Ordinal.Equals(x: fault.File, y: file)
                    && StringComparer.Ordinal.Equals(x: fault.Field, y: path);
            decimal? limit = low ? fault.Minimum : fault.Maximum;
            if (own && fault.Reason is DefinitionReason.Fixed && decimal.TryParse(s: fault.Other,
                    style: NumberStyles.Number, provider: CultureInfo.InvariantCulture, result: out decimal only))
            {
                limit = only;
            }

            if (!own || limit is null || limit == next)
            {
                others.Add(item: Named(fault: fault, file: file));
                return end;
            }

            next = limit.Value;
            end = next;
        }

        return end ?? next;
    }

    private static DefinitionFault? Refusal(string file, string json, string path, decimal value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(s: ConfigurationMutation.With(json: json, path: path,
                raw: value.ToString(provider: CultureInfo.InvariantCulture)));
        try
        {
            _ = RunDocuments.Read(read: (name, limit) => StringComparer.Ordinal.Equals(x: name, y: Folder + file)
                    ? bytes : SurvivorsLoadTests.Resource(path: name, limit: limit));
            return null;
        }
        catch (InvalidDataException error)
        {
            return DefinitionFault.Of(error: error).ShouldNotBeNull(customMessage: error.Message);
        }
    }

    /// <summary>Gets the last step of a path that is no row.</summary>
    private static string Last(string path)
    {
        return path.Split(separator: '.').LastOrDefault(predicate: step => !step.All(predicate: char.IsAsciiDigit))
                ?? "";
    }
}
