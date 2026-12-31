using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.PersistenceCopyTable;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the packaged texts of Phase 9: saves, run settings, loading, joining and notices. The expected English stands
/// in <see cref="PersistenceCopyTable"/>, and every text is made by the reader of the game.
/// </summary>
[Trait("Tier", "1")]
public sealed class PersistenceCopyTests
{
    /// <summary>Each key of the phase renders its approved text, in the English and in the long catalog.</summary>
    [Fact]
    public void Catalog_EveryKeyOfThePhase_RendersTheApprovedText()
    {
        FoundationCampCopy english = Copy(file: "en.json", catalogId: "TXT-01");
        FoundationCampCopy expanded = Copy(file: "expanded.json", catalogId: "TXT-02");
        (string Id, string Expected, CampCopyArgument[] Arguments)[] contract = Contract();
        contract.Length.ShouldBe(expected: NewRows);
        New(rows: Rows(file: "en.json")).Select(selector: Id).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: contract.Select(selector: row => row.Id).Order(comparer: StringComparer.Ordinal));
        foreach ((string id, string expected, CampCopyArgument[] arguments) in contract)
        {
            Shown(copy: english, id: id, arguments: arguments).ShouldBe(expected: expected, customMessage: id);
            Shown(copy: expanded, id: id, arguments: arguments).ShouldBe(expected: Long(text: expected),
                    customMessage: id);
        }
    }

    /// <summary>A new run has a name that Start takes, also when the words of a catalog leave no room for a player. The
    /// long catalog has more than 40 characters around the name.</summary>
    [Theory]
    [InlineData("en.json", "TXT-01")]
    [InlineData("expanded.json", "TXT-02")]
    public void DefaultName_OfEachCatalog_IsShortEnough(string file, string catalogId)
    {
        FoundationCampCopy copy = Copy(file: file, catalogId: catalogId);
        foreach (string profile in new[] { "", "Player 1", new string(c: 'W', count: 40), new string(c: '\u68ee',
                count: 40) })
        {
            string name = SetupForm.DefaultName(copy: copy, profile: profile);
            SetupForm.Length(text: name).ShouldBeInRange(from: 1, to: 40, customMessage: file + " " + profile);
            name.ShouldBe(expected: name.Trim());
        }
    }

    /// <summary>The reader of the game knows four kinds of values. A row with another kind stops its screen.</summary>
    [Fact]
    public void Catalog_NewRows_UseOnlyKindsOfTheReader()
    {
        string[] kinds = ["integer", "nonnegative-number", "text", "countdown"];
        foreach (string file in new[] { "en.json", "expanded.json" })
        {
            JsonElement[] rows = [.. New(rows: Rows(file: file))];
            rows.Length.ShouldBe(expected: NewRows, customMessage: file);
            rows.SelectMany(collectionSelector: row => Placeholders(row: row),
                    resultSelector: (row, slot) => (Id: Id(row: row), Kind: slot.Split(separator: ':')[1]))
                    .Where(predicate: slot => !kinds.Contains(value: slot.Kind, comparer: StringComparer.Ordinal))
                    .ShouldBeEmpty(customMessage: file);
        }
    }

    /// <summary>A text with a count reads right for none, for one and for three, in both catalogs.</summary>
    [Fact]
    public void Phase09_UI37_OneAndMany_HaveTheirOwnForm()
    {
        CampCopyArgument day = Whole(name: "day", value: 4);
        CampCopyArgument date = Label(name: "value", value: "2026-12-28 14:05");
        CampCopyArgument run = Label(name: "run", value: "Nina's camp");
        (string Id, CampCopyArgument[] Others, string One, string Many)[] rows =
        [
            ("load.run.facts", [day, date], "Day 4 · # save · 2026-12-28 14:05",
                "Day 4 · # saves · 2026-12-28 14:05"),
            ("load.run.facts-unknown", [date], "Day unknown · # save · 2026-12-28 14:05",
                "Day unknown · # saves · 2026-12-28 14:05"),
            ("load.delete-run.text", [run], "\"Nina's camp\" and its # save are deleted for good.",
                "\"Nina's camp\" and its # saves are deleted for good."),
            ("join.wait", [], "This can take up to # second.", "This can take up to # seconds."),
            ("join.timeout", [], "The host did not answer within # second. Check the address and try again.",
                "The host did not answer within # seconds. Check the address and try again."),
            ("inventory.carried.count", [], "# storage", "# storages"),
            ("inventory.nearby.more", [], "# more page affected.", "# more pages affected."),
            ("inventory.value.items", [], "# item", "# items"),
            ("lan.count", [], "# session", "# sessions"),
            ("target.hint", [], "# thing in reach (E).", "# things in reach (E)."),
            ("target.nearby", [], "People and items nearby (#)", "People and items nearby (#)"),
        ];
        FoundationCampCopy english = Copy(file: "en.json", catalogId: "TXT-01");
        FoundationCampCopy expanded = Copy(file: "expanded.json", catalogId: "TXT-02");
        New(rows: Rows(file: "en.json"))
                .Where(predicate: row => row.TryGetProperty(propertyName: "plural", value: out _)).Select(selector: Id)
                .Order(comparer: StringComparer.Ordinal).ShouldBe(
                        expected: rows.Select(selector: row => row.Id).Order(comparer: StringComparer.Ordinal));
        foreach ((string id, CampCopyArgument[] others, string one, string many) in rows)
        {
            foreach ((long count, string form) in new[] { (0L, many), (1L, one), (3L, many) })
            {
                string expected = form.Replace(oldValue: "#", newValue: count.ToString(
                        provider: CultureInfo.InvariantCulture), comparisonType: StringComparison.Ordinal);
                CampCopyArgument[] arguments = [.. others, Whole(name: "count", value: count)];
                english.Format(id: id, arguments: arguments).ShouldBe(expected: expected);
                expanded.Format(id: id, arguments: arguments).ShouldBe(expected: Long(text: expected));
            }
        }
    }

    /// <summary>A name is put in as it is typed. Braces in it are never read as a placeholder (T-09-126).</summary>
    [Fact]
    public void Format_NameWithBraces_StaysAsTyped()
    {
        FoundationCampCopy copy = Copy(file: "en.json", catalogId: "TXT-01");
        CampCopyArgument player = Label(name: "name", value: "{name}");
        copy.Format(id: "load.delete-save.text", arguments: [Label(name: "save", value: "Autosave · Day 4"),
            Label(name: "run", value: "{day}")]).ShouldBe(
                    expected: "Autosave · Day 4 of \"{day}\" is deleted for good.");
        copy.Format(id: "load.delete-save.text", arguments: [Label(name: "save", value: "{run}"),
            Label(name: "run", value: "{save}")]).ShouldBe(expected: "{run} of \"{save}\" is deleted for good.");
        copy.Format(id: "notice.joined", arguments: [player]).ShouldBe(expected: "{name} joined");
        copy.Format(id: "run-settings.name.default", arguments: [player]).ShouldBe(expected: "{name}'s camp");
    }

    /// <summary>Some limits of the files are negative, so a reason takes its limits as text (T-09-128).</summary>
    [Fact]
    public void Format_NegativeLimit_IsShown()
    {
        FoundationCampCopy copy = Copy(file: "en.json", catalogId: "TXT-01");
        copy.Format(id: "config.reason.range", arguments: [Label(name: "minimum", value: "-4"),
            Label(name: "maximum", value: "2.5")]).ShouldBe(expected: "Must be a number from -4 to 2.5.");
    }

    /// <summary>The long catalog has the same placeholders and forms, and at least twice the text.</summary>
    [Fact]
    public void Catalog_LongForm_HasTheSamePlaceholders()
    {
        JsonElement[] english = [.. New(rows: Rows(file: "en.json"))];
        JsonElement[] expanded = [.. New(rows: Rows(file: "expanded.json"))];
        english.Length.ShouldBe(expected: NewRows);
        expanded.Select(selector: Id).ShouldBe(expected: english.Select(selector: Id));
        foreach ((JsonElement row, JsonElement longer) in english.Zip(second: expanded))
        {
            string id = Id(row: row);
            Placeholders(row: longer).ShouldBe(expected: Placeholders(row: row), customMessage: id);
            (string Name, string Text)[] forms = [.. Forms(row: row)];
            (string Name, string Text)[] longForms = [.. Forms(row: longer)];
            longForms.Select(selector: form => form.Name).ShouldBe(expected: forms.Select(
                    selector: form => form.Name), customMessage: id);
            forms.Zip(second: longForms).All(predicate: pair => pair.Second.Text.Length >= pair.First.Text.Length * 2)
                    .ShouldBeTrue(customMessage: id);
        }
    }

    private const int NewRows = 497;

    /// <summary>The placeholders of a row, each as its name, a colon and its kind.</summary>
    private static string[] Placeholders(JsonElement row)
    {
        return [.. row.GetProperty(propertyName: "placeholders").EnumerateObject()
                .Select(selector: slot => slot.Name + ":" + slot.Value.GetString())];
    }

    /// <summary>The text of a row and its forms for none, one and many.</summary>
    private static IEnumerable<(string Name, string Text)> Forms(JsonElement row)
    {
        yield return ("text", row.GetProperty(propertyName: "text").GetString() ?? "");
        if (row.TryGetProperty(propertyName: "plural", value: out JsonElement plural))
        {
            foreach (JsonProperty form in plural.EnumerateObject())
            {
                yield return (form.Name, form.Value.GetString() ?? "");
            }
        }
    }

    private static FoundationCampCopy Copy(string file, string catalogId)
    {
        return FoundationCampCopy.Parse(catalog: Bytes(file: file), catalogId: catalogId);
    }

    private static byte[] Bytes(string file)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text", path3: file));
    }

    private static JsonElement[] Rows(string file)
    {
        using var document = JsonDocument.Parse(utf8Json: Bytes(file: file));
        return [.. document.RootElement.GetProperty(propertyName: "rows").EnumerateArray()
                .Select(selector: row => row.Clone())];
    }

    /// <summary>The rows whose source is the UI contract of this phase.</summary>
    private static IEnumerable<JsonElement> New(JsonElement[] rows)
    {
        return rows.Where(predicate: row => row.GetProperty(propertyName: "sources").EnumerateArray().Any(
                predicate: source => (source.GetProperty(propertyName: "file").GetString() ?? "").EndsWith(
                        value: "/09-UI-SPEC.md", comparisonType: StringComparison.Ordinal)));
    }

    private static string Id(JsonElement row)
    {
        return row.GetProperty(propertyName: "id").GetString() ?? "";
    }

    private static string Shown(FoundationCampCopy copy, string id, CampCopyArgument[] arguments)
    {
        return arguments.Length is 0 ? copy.Text(id: id) : copy.Format(id: id, arguments: arguments);
    }

    /// <summary>The long catalog says each text twice, with a label between.</summary>
    private static string Long(string text)
    {
        return text + " — Extended inspection label: " + text;
    }
}
