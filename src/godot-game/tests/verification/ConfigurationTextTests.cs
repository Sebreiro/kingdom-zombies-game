using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the documentation of each text and each switch of a configuration file says what the game takes there.
/// The readers of the game decide it, not a list in this test.
/// </summary>
[Trait("Tier", "1")]
public sealed class ConfigurationTextTests
{
    /// <summary>Gets the name of each file whose texts are checked.</summary>
    public static TheoryData<string> Files => ConfigurationFieldTests.Files;

    /// <summary>
    /// The test gives each text field a word that no file has. When the game refuses it, the page names the choices:
    /// each one loads, no other known name does, and a field that must change too stands in the relationships. When the
    /// game takes the word, the page says "any text", and a longer text in another script loads as well.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Files))]
    public void Texts_AllowedValues_AreThoseOfTheGame(string file)
    {
        string json = ConfigurationFieldTests.Shipped(file: file);
        JsonNode[] entries = [.. ConfigurationFieldTests.Entries(file: file).Where(predicate: entry =>
                entry["default"]?.GetValueKind() is JsonValueKind.String)];
        entries.ShouldNotBeEmpty();
        ILookup<string, string> known = entries.ToLookup(keySelector: Star, elementSelector: Shipped,
                comparer: StringComparer.Ordinal);
        var ends = entries.GroupBy(keySelector: Star, comparer: StringComparer.Ordinal).SelectMany(selector: rows =>
                new[] { Path(entry: rows.First()), Path(entry: rows.Last()) }).ToHashSet(
                        comparer: StringComparer.Ordinal);
        string[] wrong = [.. entries.AsParallel().AsOrdered().Select(selector: entry => (path: Path(entry: entry),
                fault: Fault(file: file, json: json, entry: entry, others: ends.Contains(item: Path(entry: entry))
                        ? Candidates(shipped: known[key: Star(entry: entry)]) : [])))
                .Where(predicate: row => row.fault.Length > 0).Select(selector: row => row.path + ": " + row.fault)];
        wrong.ShouldBeEmpty(customMessage: string.Join(separator: '\n', values: wrong));
    }

    /// <summary>A switch lists both values when the other one loads, and else only its own.</summary>
    [Theory]
    [MemberData(memberName: nameof(Files))]
    public void Switches_AllowedValues_AreThoseOfTheGame(string file)
    {
        string json = ConfigurationFieldTests.Shipped(file: file);
        string[] wrong = [.. ConfigurationFieldTests.Entries(file: file).Where(predicate: entry =>
                entry["default"]?.GetValueKind() is JsonValueKind.True or JsonValueKind.False).Where(
                        predicate: entry => !IsTrueSwitch(file: file, json: json, entry: entry)).Select(
                                selector: Path)];
        wrong.ShouldBeEmpty(customMessage: string.Join(separator: '\n', values: wrong));
    }

    /// <summary>A word that stands in no file and means nothing.</summary>
    private const string Nonsense = "another-name";

    /// <summary>The refusals of a button that another action has, or that this action cannot have.</summary>
    private static readonly ImmutableArray<string> _buttonRules = ["is a button that is already taken",
        "is a button that this action cannot have"];

    private static bool IsTrueSwitch(string file, string json, JsonNode entry)
    {
        string other = entry["default"].ShouldNotBeNull().GetValue<bool>() ? "false" : "true";
        bool loads = Refusal(file: file, json: json, path: Path(entry: entry), raw: other) is null;
        return entry["allowed"].ShouldNotBeNull()["choices"]?.AsArray().Count == (loads ? 2 : 1);
    }

    /// <summary>
    /// Gets what is wrong with the entry of a text field, or an empty text. A refusal with the reason "fixed" means
    /// that exactly one text is right, so no other one has to be tried.
    /// </summary>
    private static string Fault(string file, string json, JsonNode entry, IEnumerable<string> others)
    {
        string path = Path(entry: entry);
        JsonNode allowed = entry["allowed"].ShouldNotBeNull();
        string[] choices = [.. (allowed["choices"]?.AsArray() ?? []).Select(selector: choice => choice.ShouldNotBeNull()
                .GetValue<string>())];
        InvalidDataException? refusal = Refused(word: Nonsense);
        if (refusal is null)
        {
            bool any = allowed["text"]?.GetValue<string>() is "any" && choices.Length == 0;
            return !any ? "takes any text"
                    : Refused(word: "Größe 王") is not null ? "refuses a text with other letters" : "";
        }

        if (!choices.Contains(value: Shipped(entry: entry), comparer: StringComparer.Ordinal))
        {
            return "needs its choices: " + refusal.Message;
        }

        string[] stale = [.. choices.Where(predicate: choice => Refused(word: choice) is { } error
                && !_buttonRules.Any(predicate: rule => error.Message.Contains(value: rule,
                        comparisonType: StringComparison.Ordinal)))];
        bool exact = DefinitionFault.Of(error: refusal)?.Reason is DefinitionReason.Fixed && choices.Length == 1;
        string[] missing = exact ? [] : [.. others.Except(second: choices, comparer: StringComparer.Ordinal).Where(
                predicate: other => Refused(word: other) is null)];
        return stale.Length > 0 ? "refuses " + string.Join(separator: ", ", value: stale)
                : missing.Length > 0 ? "also takes " + string.Join(separator: ", ", value: missing)
                        : Related(file: file, entry: entry, refusal: refusal);

        InvalidDataException? Refused(string word)
        {
            return Refusal(file: file, json: json, path: path, raw: JsonSerializer.Serialize(value: word));
        }
    }

    /// <summary>Gets the other field that refuses a text when the page does not name it, or an empty text.</summary>
    private static string Related(string file, JsonNode entry, InvalidDataException refusal)
    {
        if (DefinitionFault.Of(error: refusal) is not { Reason: DefinitionReason.Relation } fault)
        {
            return "";
        }

        ImmutableArray<string> others = ConfigurationRange.Named(fault: fault, file: file);
        return entry["dependencies"].ShouldNotBeNull().AsArray().Select(selector: row => row.ShouldNotBeNull()
                .GetValue<string>()).Where(predicate: text => text.Contains(value: ".json/",
                        comparisonType: StringComparison.Ordinal)).Select(selector: ConfigurationFieldTests.Named)
                .Any(predicate: named => others.Contains(value: named, comparer: StringComparer.Ordinal)) ? ""
                : "does not name " + string.Join(separator: " or ", values: others);
    }

    private static InvalidDataException? Refusal(string file, string json, string path, string raw)
    {
        try
        {
            ConfigurationFieldTests.Load(file: file, json: ConfigurationMutation.With(json: json,
                    path: path[1..].Replace(oldChar: '/', newChar: '.'), raw: raw));
            return null;
        }
        catch (InvalidDataException error)
        {
            return error;
        }
    }

    /// <summary>
    /// Gets the names that could fit too: those of the other rows, and every item when one of them is an item.
    /// </summary>
    private static IEnumerable<string> Candidates(IEnumerable<string> shipped)
    {
        string[] names = [.. shipped.Distinct(comparer: StringComparer.Ordinal)];
        return names.Any(predicate: name => name.StartsWith(value: "IT-", comparisonType: StringComparison.Ordinal))
                ? names.Union(second: RunDefinitions.Default.Items.Keys, comparer: StringComparer.Ordinal) : names;
    }

    private static string Path(JsonNode entry)
    {
        return entry["path"].ShouldNotBeNull().GetValue<string>();
    }

    private static string Star(JsonNode entry)
    {
        return ConfigurationFieldTests.Place(path: Path(entry: entry));
    }

    private static string Shipped(JsonNode entry)
    {
        return entry["default"].ShouldNotBeNull().GetValue<string>();
    }
}
