using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the packaged TXT-01 camp copy catalog and its engine-free reader (D-22, D-23).</summary>
[Trait("Tier", "1")]
public sealed class CampCopyTests
{
    /// <summary>The packaged catalog names a survivor by its ordinal and rejects ordinal zero.</summary>
    [Fact]
    public void Parse_PackagedCatalog_NamesSurvivorsByOrdinal()
    {
        var copy = FoundationCampCopy.Parse(catalog: English(), catalogId: "TXT-01");
        copy.SurvivorName(ordinal: 12).ShouldBe(expected: "Survivor 12");
        copy.SurvivorName(ordinal: 100).ShouldBe(expected: "Survivor 100");
        Should.Throw<InvalidDataException>(actual: () => copy.SurvivorName(ordinal: 0)).Message
                .ShouldStartWith(expected: "CAMP_COPY_ARGUMENT");
    }

    /// <summary>A catalog without a required row is rejected before any copy is served.</summary>
    [Fact]
    public void Parse_MissingCampRow_RejectsTheCatalog()
    {
        foreach (string id in new[] { "camp.survivor.name", "config.error.line" })
        {
            byte[] mutated = Mutate(bytes: English(), change: root => Remove(root: root, id: id));
            Should.Throw<InvalidDataException>(actual: () => FoundationCampCopy.Parse(catalog: mutated,
                    catalogId: "TXT-01")).Message.ShouldStartWith(expected: "CAMP_COPY_MISSING " + id);
        }
    }

    /// <summary>Every packaged camp row is required, and the reused item and tier names are served.</summary>
    [Fact]
    public void Parse_PackagedCatalog_ServesEveryCampRow()
    {
        var copy = FoundationCampCopy.Parse(catalog: English(), catalogId: "TXT-01");
        FoundationCampCopy.RequiredIds.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 552);
        string[] required = [.. FoundationCampCopy.RequiredIds
                .Where(predicate: id => id.StartsWith(value: "camp.", comparisonType: StringComparison.Ordinal))
                .Order(comparer: StringComparer.Ordinal)];
        string[] packaged = [.. Rows(bytes: English()).Keys
                .Where(predicate: id => id.StartsWith(value: "camp.", comparisonType: StringComparison.Ordinal))
                .Order(comparer: StringComparer.Ordinal)];
        required.Length.ShouldBe(expected: 257);
        packaged.ShouldBe(expected: required);
        copy.Text(id: "item.IT-08.name").ShouldBe(expected: "Berries");
        copy.Text(id: "structure.wall-2.name").ShouldBe(expected: "Reinforced wood");
    }

    /// <summary>Contract rows render the approved English with typed values.</summary>
    [Fact]
    public void Format_ContractRows_RenderTheApprovedCopy()
    {
        var copy = FoundationCampCopy.Parse(catalog: English(), catalogId: "TXT-01");
        copy.Format(id: "camp.people.recruit", arguments: [CampCopyArgument.Integer(name: "price", value: 12)])
                .ShouldBe(expected: "Buy recruit · 12 money");
        copy.Format(id: "camp.food.sell", arguments: [CampCopyArgument.Integer(name: "count", value: 4),
            CampCopyArgument.Label(name: "food", value: "Berries"),
            CampCopyArgument.Integer(name: "proceeds", value: 8)])
                .ShouldBe(expected: "Sell 4 × Berries · 8 money");
        copy.Format(id: "camp.food.stale", arguments: [CampCopyArgument.Integer(name: "count", value: 4),
            CampCopyArgument.Label(name: "food", value: "Berries")])
                .ShouldBe(expected: "Sale not completed: the stash now "
                        + "has 4 × Berries. No food or money moved. Check the new quote and press Sell again.");
        copy.Format(id: "camp.people.plus-blocked.building", arguments: [
            CampCopyArgument.Label(name: "structure", value: "sawmill")])
                .ShouldBe(expected: "No working sawmill. Build or rebuild one first.");
        string reason = copy.Format(id: "camp.people.recruit-blocked.population", arguments: [
            CampCopyArgument.Integer(name: "population", value: 100),
            CampCopyArgument.Integer(name: "places", value: 100)]);
        copy.Format(id: "camp.error.not-completed", arguments: [
            CampCopyArgument.Label(name: "action", value: copy.Text(id: "camp.action.recruit")),
            CampCopyArgument.Label(name: "reason", value: reason)])
                .ShouldBe(expected: "Recruitment not completed: No free place (100 / 100). Upgrade the main "
                        + "building, or build, rebuild or upgrade a barracks. No money was spent.");
        copy.Format(id: "camp.site.status", arguments: [CampCopyArgument.Label(name: "structure", value: "Wall"),
            CampCopyArgument.Integer(name: "tier", value: 2),
            CampCopyArgument.Label(name: "tierName", value: "Reinforced wood")])
                .ShouldBe(expected: "Wall · Tier 2 · Reinforced wood");
        copy.Format(id: "camp.work.repair", arguments: [CampCopyArgument.Number(name: "current", value: 1119.999),
            CampCopyArgument.Number(name: "maximum", value: 1400)])
                .ShouldBe(expected: "Paid repair · Health 1119.99 / 1400");
        copy.Format(id: "camp.clock.day", arguments: [CampCopyArgument.Integer(name: "day", value: 2),
            CampCopyArgument.Integer(name: "stage", value: 1)])
                .ShouldBe(expected: "Day 2 · Daylight · Stage 1");
        copy.Format(id: "camp.people.person-controlled", arguments: [
            CampCopyArgument.Label(name: "role", value: "Hunter"), CampCopyArgument.Integer(name: "slot", value: 2)])
                .ShouldBe(expected: "Hunter · Controlled by P2");
        copy.Format(id: "camp.people.name-suffix", arguments: [
            CampCopyArgument.Label(name: "name", value: "Survivor 3"),
            CampCopyArgument.Integer(name: "suffix", value: 2)]).ShouldBe(expected: "Survivor 3 · 2");
        copy.Format(id: "camp.site.name", arguments: [CampCopyArgument.Label(name: "structure", value: "Wall"),
            CampCopyArgument.Integer(name: "number", value: 1), CampCopyArgument.Label(name: "side", value: "left")])
                .ShouldBe(expected: "Wall 1 (left)");
        copy.Text(id: "camp.pending.opening").ShouldBe(expected: "Opening camp…");
        copy.Text(id: "camp.food.decrease-symbol").ShouldBe(expected: "−");
    }

    /// <summary>Count-governed rows carry zero/one/other forms, and the count selects the form.</summary>
    [Fact]
    public void Format_CountRows_SelectZeroOneOtherForms()
    {
        Dictionary<string, JsonElement> rows = Rows(bytes: English());
        JsonElement[] counted = [.. rows.Where(predicate: row => row.Key.StartsWith(value: "camp.",
                comparisonType: StringComparison.Ordinal) && row.Value.GetProperty(propertyName: "placeholders")
                        .TryGetProperty(propertyName: "count", value: out _)).Select(selector: row => row.Value)];
        counted.Length.ShouldBe(expected: 21);
        counted.All(predicate: row => row.TryGetProperty(propertyName: "plural", value: out _)).ShouldBeTrue();
        byte[] mutated = Mutate(bytes: English(), change: root =>
        {
            JsonObject plural = Child(node: Row(root: root, id: "camp.people.job-count"), name: "plural");
            plural["zero"] = "{role} · none {count}";
            plural["one"] = "{role} · one {count}";
            plural["other"] = "{role} · many {count}";
        });
        var copy = FoundationCampCopy.Parse(catalog: mutated, catalogId: "TXT-01");
        (long Count, string Expected)[] forms =
        [
            (0, "Gatherer · none 0"), (1, "Gatherer · one 1"), (7, "Gatherer · many 7"),
        ];
        foreach ((long count, string expected) in forms)
        {
            copy.Format(id: "camp.people.job-count", arguments: [
                CampCopyArgument.Label(name: "role", value: "Gatherer"),
                CampCopyArgument.Integer(name: "count", value: count)]).ShouldBe(expected: expected);
        }

        Should.Throw<InvalidDataException>(actual: () => copy.Format(id: "camp.people.job-count",
                arguments: [CampCopyArgument.Label(name: "role", value: "Gatherer")])).Message
                .ShouldStartWith(expected: "CAMP_COPY_ARGUMENT");
    }

    /// <summary>Quantities use invariant digits, truncation toward zero and rounded-up countdowns.</summary>
    [Fact]
    public void Format_Quantities_UseInvariantDigitsTruncationAndCountdowns()
    {
        FoundationCampCopy copy = WithCountdown();
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            (long Milliseconds, string Shown)[] countdowns =
            [
                (0, "0:00"), (1, "0:01"), (59_000, "0:59"), (60_001, "1:01"), (600_000, "10:00"),
            ];
            foreach (string culture in new[] { "fr-FR", "de-DE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name: culture);
                copy.Format(id: "camp.people.money", arguments: [
                    CampCopyArgument.Integer(name: "money", value: 1_000_000)])
                        .ShouldBe(expected: "Your money 1000000");
                Health(copy: copy, current: 0.29, maximum: 2.5).ShouldBe(expected: "Health 0.29 / 2.5");
                Health(copy: copy, current: 1400, maximum: 1119.999).ShouldBe(expected: "Health 1400 / 1119.99");
                foreach ((long milliseconds, string shown) in countdowns)
                {
                    copy.Format(id: "camp.clock.night", arguments: [CampCopyArgument.Integer(name: "day", value: 3),
                        CampCopyArgument.Countdown(name: "remaining", milliseconds: milliseconds)])
                            .ShouldBe(expected: "Day 3 · Dawn in " + shown);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>
    /// No packaged row can show a remaining time: none has a placeholder of the countdown type or of that name (U-02).
    /// </summary>
    [Fact]
    public void Catalog_NoRow_ShowsARemainingTime()
    {
        Dictionary<string, JsonElement> rows = Rows(bytes: English());
        rows.Count.ShouldBeGreaterThan(expected: 500);
        rows.Where(predicate: row => row.Value.GetProperty(propertyName: "placeholders").EnumerateObject()
                .Any(predicate: slot => slot.Name is "remaining" || slot.Value.GetString() is "countdown"))
                .Select(selector: row => row.Key).ShouldBeEmpty();
    }

    /// <summary>Bad arguments, unknown IDs and placeholder rows read as text reject without partial text.</summary>
    [Fact]
    public void Format_InvalidArguments_RejectWithoutPartialText()
    {
        FoundationCampCopy copy = WithCountdown();
        var price = CampCopyArgument.Integer(name: "price", value: 5);
        (string Id, CampCopyArgument[] Arguments)[] invalid =
        [
            ("camp.people.recruit", []),
            ("camp.people.recruit", [price, CampCopyArgument.Integer(name: "money", value: 1)]),
            ("camp.people.recruit", [price, price]),
            ("camp.people.recruit", [CampCopyArgument.Label(name: "price", value: "5")]),
            ("camp.people.recruit", [CampCopyArgument.Integer(name: "price", value: -1)]),
            ("camp.site.health", [CampCopyArgument.Number(name: "current", value: double.NaN), Max()]),
            ("camp.site.health", [CampCopyArgument.Number(name: "current", value: double.PositiveInfinity), Max()]),
            ("camp.site.health", [CampCopyArgument.Number(name: "current", value: -0.5), Max()]),
            ("camp.site.health", [CampCopyArgument.Number(name: "current", value: 1e300), Max()]),
            ("camp.clock.night", [CampCopyArgument.Integer(name: "day", value: 1),
                CampCopyArgument.Countdown(name: "remaining", milliseconds: -1)]),
        ];
        foreach ((string id, CampCopyArgument[] arguments) in invalid)
        {
            Should.Throw<InvalidDataException>(actual: () => copy.Format(id: id, arguments: arguments)).Message
                    .ShouldStartWith(expected: "CAMP_COPY_ARGUMENT " + id);
        }

        foreach (string id in new[] { "camp.missing", "CAMP.TAB.STASH" })
        {
            Should.Throw<InvalidDataException>(actual: () => copy.Format(id: id, arguments: [])).Message
                    .ShouldStartWith(expected: "CAMP_COPY_MISSING " + id);
        }

        Should.Throw<InvalidDataException>(actual: () => copy.Text(id: "camp.people.recruit")).Message
                .ShouldStartWith(expected: "CAMP_COPY_ARGUMENT camp.people.recruit");
        Should.Throw<InvalidDataException>(actual: () => copy.Format(id: "hub.loading",
                arguments: [CampCopyArgument.Label(name: "id", value: "x")])).Message
                .ShouldStartWith(expected: "CAMP_COPY_TYPE hub.loading id");
    }

    /// <summary>Label values keep their exact Unicode and are never re-read as template syntax.</summary>
    [Fact]
    public void Format_LabelValues_InsertVerbatimInOnePass()
    {
        var copy = FoundationCampCopy.Parse(catalog: English(), catalogId: "TXT-01");
        const string Precomposed = "Élodie";
        const string Decomposed = "Élodie";
        string first = Joined(copy: copy, name: Precomposed);
        string second = Joined(copy: copy, name: Decomposed);
        StringComparer.Ordinal.Equals(x: first, y: second).ShouldBeFalse();
        first.ShouldBe(expected: Precomposed + " joined the camp.");
        second.ShouldBe(expected: Decomposed + " joined the camp.");
        Joined(copy: copy, name: "{price}").ShouldBe(expected: "{price} joined the camp.");
        Joined(copy: copy, name: "Survivor 9").ShouldBe(expected: "Survivor 9 joined the camp.");
    }

    /// <summary>Each malformed catalog is rejected whole with its own diagnostic code.</summary>
    [Fact]
    public void Parse_MalformedCatalog_RejectsAtomically()
    {
        byte[] english = English();
        int half = english.Length / 2;
        while ((english[half] & 0xC0) == 0x80)
        {
            half--;
        }

        byte[] invalidByte = [.. english];
        invalidByte[20] = 0xFF;
        string source = Encoding.UTF8.GetString(bytes: english);
        (byte[] Catalog, string Code)[] variants =
        [
            ([], "CAMP_COPY_SIZE"),
            (new byte[FoundationCampCopy.MaximumBytes + 1], "CAMP_COPY_SIZE"),
            (invalidByte, "CAMP_COPY_ENCODING"),
            (english[..half], "CAMP_COPY_JSON"),
            (Encoding.UTF8.GetBytes(s: Once(source: source, value: "\"schemaVersion\": 1,",
                    replacement: "\"schemaVersion\": 1, \"schemaVersion\": 1,")), "CAMP_COPY_JSON"),
            (Mutate(bytes: english, change: root => root["id"] = "TXT-02"), "CAMP_COPY_IDENTITY"),
            (Mutate(bytes: english, change: root => RowArray(root: root).Add(
                    item: Row(root: root, id: "camp.tab.food").DeepClone())), "CAMP_COPY_DUPLICATE camp.tab.food"),
            (Mutate(bytes: english, change: root => Child(node: Row(root: root, id: "camp.food.sell"),
                    name: "placeholders").Remove(propertyName: "food")), "CAMP_COPY_PLACEHOLDER camp.food.sell"),
            (Mutate(bytes: english, change: root => Child(node: Row(root: root, id: "camp.food.sell"),
                    name: "plural")["few"] = "x"), "CAMP_COPY_PLURAL camp.food.sell"),
            (Mutate(bytes: english, change: root => Child(node: Row(root: root, id: "campaign.rally.out"),
                    name: "plural")["one"] = "Squad out: 1 warrior"), "CAMP_COPY_PLACEHOLDER campaign.rally.out"),
            (Mutate(bytes: english, change: root => Row(root: root, id: "camp.food.sell")["note"] = "x"),
                    "CAMP_COPY_ROW"),
            (Mutate(bytes: english, change: root => Remove(root: root, id: "camp.cue.danger")),
                    "CAMP_COPY_MISSING camp.cue.danger"),
        ];
        foreach ((byte[] catalog, string code) in variants)
        {
            Should.Throw<InvalidDataException>(actual: () => FoundationCampCopy.Parse(catalog: catalog,
                    catalogId: "TXT-01")).Message.ShouldStartWith(expected: code);
        }
    }

    /// <summary>The expanded replacement catalog keeps IDs, placeholders and forms with at least double text.</summary>
    [Fact]
    public void Parse_ExpandedCatalog_KeepsIdsPlaceholdersAndForms()
    {
        byte[] expanded = File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/expanded.json"));
        var copy = FoundationCampCopy.Parse(catalog: expanded, catalogId: "TXT-02");
        Dictionary<string, JsonElement> english = Rows(bytes: English());
        Dictionary<string, JsonElement> longer = Rows(bytes: expanded);
        foreach (string id in FoundationCampCopy.RequiredIds)
        {
            Text(row: longer[id]).Length.ShouldBeGreaterThanOrEqualTo(expected: Text(row: english[id]).Length * 2,
                    customMessage: id);
        }

        copy.Format(id: "camp.food.stale", arguments: [CampCopyArgument.Integer(name: "count", value: 4),
            CampCopyArgument.Label(name: "food", value: "Berries")]).ShouldContain(expected: "4 × Berries");
        Should.Throw<InvalidDataException>(actual: () => FoundationCampCopy.Parse(catalog: expanded,
                catalogId: "TXT-01")).Message.ShouldStartWith(expected: "CAMP_COPY_IDENTITY");
    }

    private static byte[] English()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json"));
    }

    /// <summary>
    /// The packaged catalog with one countdown row. The type stays in the text format, but no packaged row uses it.
    /// </summary>
    private static FoundationCampCopy WithCountdown()
    {
        return FoundationCampCopy.Parse(catalog: Mutate(bytes: English(), change: root =>
        {
            JsonObject row = Row(root: root, id: "camp.clock.night");
            row["text"] = "Day {day} · Dawn in {remaining}";
            row["placeholders"] = new JsonObject { ["day"] = "integer", ["remaining"] = "countdown" };
        }), catalogId: "TXT-01");
    }

    private static Dictionary<string, JsonElement> Rows(byte[] bytes)
    {
        using var document = JsonDocument.Parse(utf8Json: bytes);
        return document.RootElement.GetProperty(propertyName: "rows").EnumerateArray().ToDictionary(
                keySelector: row => row.GetProperty(propertyName: "id").GetString() ?? "",
                elementSelector: row => row.Clone(), comparer: StringComparer.Ordinal);
    }

    private static string Text(JsonElement row)
    {
        return row.GetProperty(propertyName: "text").GetString() ?? "";
    }

    private static string Health(FoundationCampCopy copy, double current, double maximum)
    {
        return copy.Format(id: "camp.site.health", arguments: [CampCopyArgument.Number(name: "current", value: current),
            CampCopyArgument.Number(name: "maximum", value: maximum)]);
    }

    private static CampCopyArgument Max()
    {
        return CampCopyArgument.Number(name: "maximum", value: 1400);
    }

    private static string Joined(FoundationCampCopy copy, string name)
    {
        return copy.Format(id: "camp.success.recruit", arguments: [CampCopyArgument.Label(name: "name", value: name)]);
    }

    private static string Once(string source, string value, string replacement)
    {
        int at = source.IndexOf(value: value, comparisonType: StringComparison.Ordinal);
        at.ShouldBeGreaterThanOrEqualTo(expected: 0);
        return string.Concat(str0: source[..at], str1: replacement, str2: source[(at + value.Length)..]);
    }

    private static byte[] Mutate(byte[] bytes, Action<JsonObject> change)
    {
        JsonObject root = JsonNode.Parse(utf8Json: bytes)?.AsObject()
                ?? throw new InvalidDataException(message: "Catalog object required");
        change(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static JsonArray RowArray(JsonObject root)
    {
        return root["rows"]?.AsArray() ?? throw new InvalidDataException(message: "Rows required");
    }

    private static JsonObject Row(JsonObject root, string id)
    {
        return RowArray(root: root).Single(predicate: item => StringComparer.Ordinal.Equals(
                x: item?["id"]?.GetValue<string>(), y: id))?.AsObject()
                ?? throw new InvalidDataException(message: "Row required " + id);
    }

    private static JsonObject Child(JsonObject node, string name)
    {
        return node[name]?.AsObject() ?? throw new InvalidDataException(message: "Object required " + name);
    }

    private static void Remove(JsonObject root, string id)
    {
        _ = RowArray(root: root).Remove(item: Row(root: root, id: id));
    }
}
