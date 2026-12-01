using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Foundation;

/// <summary>Serves the TXT-01 camp copy (D-23): strict catalog parsing and typed, single-pass formatting.</summary>
internal sealed partial class FoundationCampCopy
{
    internal const int MaximumBytes = 2_097_152;
    internal const string CatalogPath = "content/text/en.json";
    internal static readonly ImmutableArray<string> RequiredIds = ["camp.survivor.name"];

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

    internal string Format(string id, params ReadOnlySpan<Argument> arguments)
    {
        Row row = Find(id: id);
        Dictionary<string, string> values = Render(id: id, row: row, arguments: arguments);
        return Substitute(template: row.Text, values: values);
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

        return argument.Whole >= 0 ? argument.Whole.ToString(provider: CultureInfo.InvariantCulture)
                : throw Fail(code: "CAMP_COPY_ARGUMENT", detail: detail);
    }

    /// <summary>One typed format argument; each factory serves exactly one declared placeholder type.</summary>
    [StructLayout(layoutKind: LayoutKind.Auto)]
    internal readonly record struct Argument
    {
        internal string Name { get; }
        internal string Kind { get; }
        internal long Whole { get; }

        internal static Argument Integer(string name, long value)
        {
            return new Argument(name: name, kind: "integer", whole: value);
        }

        private Argument(string name, string kind, long whole)
        {
            Name = name;
            Kind = kind;
            Whole = whole;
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
