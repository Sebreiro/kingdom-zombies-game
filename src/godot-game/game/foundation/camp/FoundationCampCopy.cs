using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Serves the TXT-01 camp copy (D-23): strict catalog parsing and typed, single-pass formatting.</summary>
internal sealed partial class FoundationCampCopy
{
    internal const int MaximumBytes = 2_097_152;
    internal const string CatalogPath = "content/text/en.json";
    internal static readonly ImmutableArray<string> RequiredIds =
    [
        "camp.access.main", "camp.access.site", "camp.access.survivor", "camp.action.job", "camp.action.order",
        "camp.action.recruit", "camp.activity.building", "camp.activity.clearing", "camp.activity.collecting-equipment",
        "camp.activity.defending", "camp.activity.delivering", "camp.activity.depositing", "camp.activity.eating",
        "camp.activity.fleeing", "camp.activity.gathering", "camp.activity.guarding", "camp.activity.hauling",
        "camp.activity.hunting", "camp.activity.idle", "camp.activity.repairing", "camp.activity.restocking-arrows",
        "camp.activity.restocking-food", "camp.activity.retreating", "camp.activity.returning",
        "camp.activity.waiting-equipment", "camp.blocked.destroyed", "camp.blocked.full-health",
        "camp.blocked.highest-tier", "camp.blocked.main-tier", "camp.blocked.order", "camp.blocked.portal",
        "camp.blocked.trees", "camp.clock.day", "camp.clock.night", "camp.close", "camp.cue.building",
        "camp.cue.clearing", "camp.cue.danger", "camp.cue.nightfall", "camp.cue.rebuilding", "camp.cue.repair",
        "camp.cue.upgrading", "camp.cue.waiting", "camp.error.destroyed", "camp.error.not-completed",
        "camp.error.unavailable", "camp.explain.clearing", "camp.explain.rebuild", "camp.explain.repair",
        "camp.explain.upgrade", "camp.food.after", "camp.food.clamped", "camp.food.decrease",
        "camp.food.decrease-symbol", "camp.food.empty.body", "camp.food.empty.heading", "camp.food.empty.selected",
        "camp.food.heading", "camp.food.in-stash", "camp.food.increase", "camp.food.increase-symbol",
        "camp.food.invalid", "camp.food.max", "camp.food.max-tooltip", "camp.food.note", "camp.food.proceeds",
        "camp.food.quantity", "camp.food.row", "camp.food.sell", "camp.food.sell-heading", "camp.food.sold",
        "camp.food.stale", "camp.food.stash-money", "camp.food.unit-price", "camp.guard.refuge", "camp.hint.main",
        "camp.hint.site", "camp.hud.close-camp-first", "camp.hud.close-site-first", "camp.money.need",
        "camp.order.build", "camp.order.clear", "camp.order.rebuild", "camp.order.repair", "camp.order.upgrade",
        "camp.orders.heading", "camp.orders.none", "camp.pending.job", "camp.pending.opening", "camp.pending.order",
        "camp.pending.recruiting", "camp.pending.selling", "camp.people.controlled", "camp.people.empty.body",
        "camp.people.empty.heading", "camp.people.fireside", "camp.people.group-heading",
        "camp.people.group.controlled", "camp.people.group.gatherer", "camp.people.group.hunter",
        "camp.people.group.melee-warrior", "camp.people.group.warrior-archer", "camp.people.job",
        "camp.people.job-blocked.away", "camp.people.job-blocked.controlled", "camp.people.job-blocked.fireside",
        "camp.people.job-current", "camp.people.money", "camp.people.name-suffix", "camp.people.population",
        "camp.people.recruit", "camp.people.recruit-blocked.fireside", "camp.people.recruit-blocked.money",
        "camp.people.recruit-blocked.population", "camp.people.recruit-note", "camp.people.requirement-item.bow",
        "camp.people.requirement-item.melee", "camp.people.requirement.bow", "camp.people.requirement.melee",
        "camp.people.requirement.none", "camp.people.status.away", "camp.people.status.home",
        "camp.people.waiting-detail", "camp.role.gatherer", "camp.role.hunter", "camp.role.melee-warrior",
        "camp.role.unassigned", "camp.role.warrior-archer", "camp.side.left", "camp.side.right", "camp.site.archers",
        "camp.site.attached", "camp.site.close", "camp.site.fireside", "camp.site.frame", "camp.site.health",
        "camp.site.name", "camp.site.stash-pages", "camp.site.status", "camp.site.workers", "camp.structure.clearing",
        "camp.structure.main", "camp.structure.tower", "camp.structure.wall", "camp.success.job", "camp.success.order",
        "camp.success.recruit", "camp.success.repair", "camp.success.tier", "camp.survivor.name", "camp.tab.food",
        "camp.tab.main", "camp.tab.people", "camp.tab.stash", "camp.wait.danger", "camp.wait.night", "camp.wait.route",
        "camp.wait.worker", "camp.work.clearing", "camp.work.construction", "camp.work.heading", "camp.work.none",
        "camp.work.rebuild", "camp.work.repair", "camp.work.upgrade", "item.IT-08.name", "item.IT-09.name",
        "item.IT-10.name", "structure.main-1.name", "structure.main-2.name", "structure.main-3.name",
        "structure.wall-1.name", "structure.wall-2.name", "structure.wall-3.name", "structure.tower-1.name",
        "structure.tower-2.name", "structure.tower-3.name",
    ];

    internal static FoundationCampCopy Parse(ReadOnlySpan<byte> catalog, string catalogId)
    {
        if (catalog.Length is 0 or > MaximumBytes)
        {
            throw Fail(code: "CAMP_COPY_SIZE", detail: catalog.Length.ToString(provider: CultureInfo.InvariantCulture));
        }

        try
        {
            _ = _utf8.GetCharCount(bytes: catalog);
            using var document = JsonDocument.Parse(utf8Json: catalog.ToArray(),
                    options: new JsonDocumentOptions { MaxDepth = 16 });
            JsonElement root = document.RootElement;
            CheckUniqueProperties(value: root);
            CheckIdentity(root: root, catalogId: catalogId);
            FrozenDictionary<string, Row> rows = ReadRows(rows: root.GetProperty(propertyName: "rows"));
            foreach (string id in RequiredIds)
            {
                if (!rows.ContainsKey(key: id))
                {
                    throw Fail(code: "CAMP_COPY_MISSING", detail: id);
                }
            }

            return new FoundationCampCopy(rows: rows);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: "CAMP_COPY_JSON " + error.Message, innerException: error);
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException(message: "CAMP_COPY_ENCODING " + error.Message, innerException: error);
        }
    }

    internal string Text(string id)
    {
        Row row = Find(id: id);
        if (row.Placeholders.Count > 0 || row.Plural is not null)
        {
            throw Fail(code: "CAMP_COPY_ARGUMENT", detail: id);
        }

        return row.Text;
    }

    internal string Format(string id, params ReadOnlySpan<Argument> arguments)
    {
        Row row = Find(id: id);
        Dictionary<string, string> values = Render(id: id, row: row, arguments: arguments);
        string template = row.Plural is { } forms ? forms[PluralIndex(id: id, row: row, arguments: arguments)]
                : row.Text;
        return Substitute(template: template, values: values);
    }

    internal string SurvivorName(long ordinal)
    {
        if (ordinal < 1)
        {
            throw Fail(code: "CAMP_COPY_ARGUMENT", detail: "camp.survivor.name ordinal");
        }

        return Format(id: "camp.survivor.name", arguments: [Argument.Integer(name: "ordinal", value: ordinal)]);
    }

    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);
    private static readonly ImmutableArray<string> _pluralForms = ["zero", "one", "other"];
    private static readonly FrozenSet<string> _pluralKeys = FrozenSet.Create(equalityComparer: StringComparer.Ordinal,
            source: _pluralForms.AsSpan());
    private static readonly FrozenSet<string> _types = FrozenSet.Create(equalityComparer: StringComparer.Ordinal,
            source: ["integer", "nonnegative-number", "text", "countdown"]);
    private static readonly FrozenSet<string> _rowKeys = FrozenSet.Create(equalityComparer: StringComparer.Ordinal,
            source: ["id", "text", "placeholders", "sources", "bindingRef", "plural"]);
    private static readonly FrozenSet<string> _englishKeys = FrozenSet.Create(
            equalityComparer: StringComparer.Ordinal, source: ["schemaVersion", "id", "version", "locale", "rows"]);
    private static readonly FrozenSet<string> _expandedKeys = FrozenSet.Create(
            equalityComparer: StringComparer.Ordinal,
            source: ["schemaVersion", "id", "version", "testReplacementOnly", "shippedLocale", "rows", "fixtures"]);
    private readonly FrozenDictionary<string, Row> _rows;

    private FoundationCampCopy(FrozenDictionary<string, Row> rows)
    {
        _rows = rows;
    }

    private static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    private static void CheckUniqueProperties(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!seen.Add(item: property.Name))
                {
                    throw Fail(code: "CAMP_COPY_JSON", detail: "duplicate property " + property.Name);
                }

                CheckUniqueProperties(value: property.Value);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement child in value.EnumerateArray())
            {
                CheckUniqueProperties(value: child);
            }
        }
    }

    private static void CheckIdentity(JsonElement root, string catalogId)
    {
        bool english = StringComparer.Ordinal.Equals(x: catalogId, y: "TXT-01");
        bool expanded = StringComparer.Ordinal.Equals(x: catalogId, y: "TXT-02");
        if ((!english && !expanded) || root.ValueKind is not JsonValueKind.Object
                || !HasExactly(value: root, keys: english ? _englishKeys : _expandedKeys)
                || !IsOne(value: root.GetProperty(propertyName: "schemaVersion"))
                || !IsOne(value: root.GetProperty(propertyName: "version"))
                || !IsText(value: root.GetProperty(propertyName: "id"), expected: catalogId)
                || root.GetProperty(propertyName: "rows").ValueKind is not JsonValueKind.Array)
        {
            throw Fail(code: "CAMP_COPY_IDENTITY", detail: catalogId);
        }

        bool header = english ? IsText(value: root.GetProperty(propertyName: "locale"), expected: "en")
                : root.GetProperty(propertyName: "testReplacementOnly").ValueKind is JsonValueKind.True
                        && root.GetProperty(propertyName: "shippedLocale").ValueKind is JsonValueKind.False
                        && root.GetProperty(propertyName: "fixtures").ValueKind is JsonValueKind.Object;
        if (!header)
        {
            throw Fail(code: "CAMP_COPY_IDENTITY", detail: catalogId);
        }
    }

    private static bool HasExactly(JsonElement value, FrozenSet<string> keys)
    {
        int count = 0;
        foreach (JsonProperty property in value.EnumerateObject())
        {
            if (!keys.Contains(item: property.Name))
            {
                return false;
            }

            count++;
        }

        return count == keys.Count;
    }

    private static bool IsOne(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out int number) && number == 1;
    }

    private static bool IsText(JsonElement value, string expected)
    {
        return value.ValueKind is JsonValueKind.String
                && StringComparer.Ordinal.Equals(x: value.GetString(), y: expected);
    }

    private static FrozenDictionary<string, Row> ReadRows(JsonElement rows)
    {
        var read = new Dictionary<string, Row>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement element in rows.EnumerateArray())
        {
            (string id, Row row) = ReadRow(element: element, index: index);
            if (!read.TryAdd(key: id, value: row))
            {
                throw Fail(code: "CAMP_COPY_DUPLICATE", detail: id);
            }

            CheckPlaceholders(id: id, row: row);
            index++;
        }

        return read.ToFrozenDictionary(comparer: StringComparer.Ordinal);
    }

    private static (string Id, Row Row) ReadRow(JsonElement element, int index)
    {
        string detail = index.ToString(provider: CultureInfo.InvariantCulture);
        if (element.ValueKind is not JsonValueKind.Object || !HasRowShape(element: element))
        {
            throw Fail(code: "CAMP_COPY_ROW", detail: detail);
        }

        var placeholders = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (JsonProperty property in element.GetProperty(propertyName: "placeholders").EnumerateObject())
        {
            if (property.Value.ValueKind is not JsonValueKind.String)
            {
                throw Fail(code: "CAMP_COPY_ROW", detail: detail);
            }

            placeholders.Add(key: property.Name, value: property.Value.GetString() ?? "");
        }

        string id = element.GetProperty(propertyName: "id").GetString() ?? "";
        ImmutableArray<string>? plural = element.TryGetProperty(propertyName: "plural", value: out JsonElement forms)
                ? ReadPlural(id: id, forms: forms) : null;
        var row = new Row(text: element.GetProperty(propertyName: "text").GetString() ?? "",
                placeholders: placeholders.ToFrozenDictionary(comparer: StringComparer.Ordinal), plural: plural);
        return (id, row);
    }

    private static bool HasRowShape(JsonElement element)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!_rowKeys.Contains(item: property.Name))
            {
                return false;
            }
        }

        return element.TryGetProperty(propertyName: "id", value: out JsonElement id)
                && id.ValueKind is JsonValueKind.String && id.GetString() is { Length: > 0 }
                && element.TryGetProperty(propertyName: "text", value: out JsonElement text)
                && text.ValueKind is JsonValueKind.String
                && element.TryGetProperty(propertyName: "placeholders", value: out JsonElement placeholders)
                && placeholders.ValueKind is JsonValueKind.Object
                && (!element.TryGetProperty(propertyName: "sources", value: out JsonElement sources)
                        || sources.ValueKind is JsonValueKind.Array)
                && (!element.TryGetProperty(propertyName: "bindingRef", value: out JsonElement binding)
                        || binding.ValueKind is JsonValueKind.String);
    }

    private static ImmutableArray<string> ReadPlural(string id, JsonElement forms)
    {
        if (forms.ValueKind is not JsonValueKind.Object || !HasExactly(value: forms, keys: _pluralKeys))
        {
            throw Fail(code: "CAMP_COPY_PLURAL", detail: id);
        }

        ImmutableArray<string>.Builder read = ImmutableArray.CreateBuilder<string>(initialCapacity: 3);
        foreach (string key in _pluralForms)
        {
            JsonElement form = forms.GetProperty(propertyName: key);
            if (form.ValueKind is not JsonValueKind.String)
            {
                throw Fail(code: "CAMP_COPY_PLURAL", detail: id);
            }

            read.Add(item: form.GetString() ?? "");
        }

        return read.MoveToImmutable();
    }

    private static void CheckPlaceholders(string id, Row row)
    {
        bool matches = SameNames(declared: row.Placeholders, text: row.Text);
        foreach (string form in row.Plural ?? [])
        {
            matches &= SameNames(declared: row.Placeholders, text: form);
        }

        if (!matches)
        {
            throw Fail(code: "CAMP_COPY_PLACEHOLDER", detail: id);
        }
    }

    private static bool SameNames(FrozenDictionary<string, string> declared, string text)
    {
        var found = new HashSet<string>(comparer: StringComparer.Ordinal);
        int index = 0;
        while (NextToken(text: text, start: index) is (int at, int length))
        {
            _ = found.Add(item: text.Substring(startIndex: at + 1, length: length - 2));
            index = at + length;
        }

        return found.SetEquals(other: declared.Keys);
    }

    private static (int At, int Length)? NextToken(string text, int start)
    {
        for (int at = start; at < text.Length; at++)
        {
            if (text[at] != '{' || at + 1 >= text.Length || !char.IsAsciiLetter(c: text[at + 1]))
            {
                continue;
            }

            int end = at + 2;
            while (end < text.Length && char.IsAsciiLetterOrDigit(c: text[end]))
            {
                end++;
            }

            if (end < text.Length && text[end] == '}')
            {
                return (at, end - at + 1);
            }
        }

        return null;
    }

    private static string Substitute(string template, Dictionary<string, string> values)
    {
        var output = new StringBuilder(capacity: template.Length);
        int index = 0;
        while (NextToken(text: template, start: index) is (int at, int length))
        {
            string value = values[template.Substring(startIndex: at + 1, length: length - 2)];
            _ = output.Append(value: template, startIndex: index, count: at - index).Append(value: value);
            index = at + length;
            if (value.EndsWith(value: '.') && index < template.Length && template[index] == '.')
            {
                index++;
            }
        }

        return output.Append(value: template, startIndex: index, count: template.Length - index).ToString();
    }

    private Row Find(string id)
    {
        return _rows.TryGetValue(key: id, value: out Row? row) ? row
                : throw Fail(code: "CAMP_COPY_MISSING", detail: id);
    }

    private static Dictionary<string, string> Render(string id, Row row, ReadOnlySpan<Argument> arguments)
    {
        var values = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (Argument argument in arguments)
        {
            if (argument.Name is null || !row.Placeholders.TryGetValue(key: argument.Name, value: out string? type)
                    || values.ContainsKey(key: argument.Name))
            {
                throw Fail(code: "CAMP_COPY_ARGUMENT", detail: id + " " + argument.Name);
            }

            values.Add(key: argument.Name, value: Value(id: id, type: type, argument: argument));
        }

        foreach (string name in row.Placeholders.Keys)
        {
            if (!values.ContainsKey(key: name))
            {
                throw Fail(code: "CAMP_COPY_ARGUMENT", detail: id + " " + name);
            }
        }

        return values;
    }

    private static string Value(string id, string type, Argument argument)
    {
        string detail = id + " " + argument.Name;
        if (!_types.Contains(item: type))
        {
            throw Fail(code: "CAMP_COPY_TYPE", detail: detail);
        }

        if (!StringComparer.Ordinal.Equals(x: argument.Kind, y: type))
        {
            throw Fail(code: "CAMP_COPY_ARGUMENT", detail: detail);
        }

        return type switch
        {
            "integer" when argument.Whole >= 0 => argument.Whole.ToString(provider: CultureInfo.InvariantCulture),
            "nonnegative-number" => Hundredths(detail: detail, value: argument.Real),
            "text" when argument.Content is not null => argument.Content,
            "countdown" when argument.Whole >= 0 => Countdown(milliseconds: argument.Whole),
            _ => throw Fail(code: "CAMP_COPY_ARGUMENT", detail: detail),
        };
    }

    private static string Hundredths(string detail, double value)
    {
        if (!double.IsFinite(d: value) || value < 0)
        {
            throw Fail(code: "CAMP_COPY_ARGUMENT", detail: detail);
        }

        try
        {
            decimal shown = decimal.Truncate(d: (decimal)value * 100) / 100;
            return shown.ToString(format: "0.##", provider: CultureInfo.InvariantCulture);
        }
        catch (OverflowException error)
        {
            throw new InvalidDataException(message: "CAMP_COPY_ARGUMENT " + detail, innerException: error);
        }
    }

    private static string Countdown(long milliseconds)
    {
        long seconds = (milliseconds / 1000) + (milliseconds % 1000 == 0 ? 0 : 1);
        return (seconds / 60).ToString(provider: CultureInfo.InvariantCulture) + ":"
                + (seconds % 60).ToString(format: "00", provider: CultureInfo.InvariantCulture);
    }

    private static int PluralIndex(string id, Row row, ReadOnlySpan<Argument> arguments)
    {
        if (row.Placeholders.TryGetValue(key: "count", value: out string? type)
                && StringComparer.Ordinal.Equals(x: type, y: "integer"))
        {
            foreach (Argument argument in arguments)
            {
                if (StringComparer.Ordinal.Equals(x: argument.Name, y: "count"))
                {
                    return argument.Whole switch
                    {
                        0 => 0,
                        1 => 1,
                        _ => 2,
                    };
                }
            }
        }

        throw Fail(code: "CAMP_COPY_ARGUMENT", detail: id + " count");
    }

    /// <summary>One typed format argument; each factory serves exactly one declared placeholder type.</summary>
    [StructLayout(layoutKind: LayoutKind.Auto)]
    internal readonly record struct Argument
    {
        internal string Name { get; }
        internal string Kind { get; }
        internal long Whole { get; }
        internal double Real { get; }
        internal string? Content { get; }

        internal static Argument Integer(string name, long value)
        {
            return new Argument(name: name, kind: "integer", whole: value, real: 0, content: null);
        }

        internal static Argument Number(string name, double value)
        {
            return new Argument(name: name, kind: "nonnegative-number", whole: 0, real: value, content: null);
        }

        internal static Argument Label(string name, string value)
        {
            return new Argument(name: name, kind: "text", whole: 0, real: 0, content: value);
        }

        internal static Argument Countdown(string name, long milliseconds)
        {
            return new Argument(name: name, kind: "countdown", whole: milliseconds, real: 0, content: null);
        }

        private Argument(string name, string kind, long whole, double real, string? content)
        {
            Name = name;
            Kind = kind;
            Whole = whole;
            Real = real;
            Content = content;
        }
    }

    private sealed class Row
    {
        internal Row(string text, FrozenDictionary<string, string> placeholders, ImmutableArray<string>? plural)
        {
            Text = text;
            Placeholders = placeholders;
            Plural = plural;
        }

        internal string Text { get; }
        internal FrozenDictionary<string, string> Placeholders { get; }
        internal ImmutableArray<string>? Plural { get; }
    }
}
