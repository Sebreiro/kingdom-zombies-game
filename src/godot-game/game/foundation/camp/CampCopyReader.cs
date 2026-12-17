using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads and checks the TXT catalog: the strict JSON identity, the row shape, the plural forms, the placeholder match
/// between a row and its text, and the token scanner the formatter shares. It keeps no state; a malformed catalog fails
/// here with its CAMP_COPY code. <see cref="FoundationCampCopy"/> parses a catalog through it.
/// </summary>
internal static class CampCopyReader
{
    internal static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    internal static void CheckUniqueProperties(JsonElement value)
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

    internal static void CheckIdentity(JsonElement root, string catalogId)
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

    internal static FrozenDictionary<string, CampCopyRow> ReadRows(JsonElement rows)
    {
        var read = new Dictionary<string, CampCopyRow>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement element in rows.EnumerateArray())
        {
            (string id, CampCopyRow row) = ReadRow(element: element, index: index);
            if (!read.TryAdd(key: id, value: row))
            {
                throw Fail(code: "CAMP_COPY_DUPLICATE", detail: id);
            }

            CheckPlaceholders(id: id, row: row);
            index++;
        }

        return read.ToFrozenDictionary(comparer: StringComparer.Ordinal);
    }

    internal static (int At, int Length)? NextToken(string text, int start)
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

    private static readonly ImmutableArray<string> _pluralForms = ["zero", "one", "other"];
    private static readonly FrozenSet<string> _pluralKeys = FrozenSet.Create(equalityComparer: StringComparer.Ordinal,
            source: _pluralForms.AsSpan());
    private static readonly FrozenSet<string> _rowKeys = FrozenSet.Create(equalityComparer: StringComparer.Ordinal,
            source: ["id", "text", "placeholders", "sources", "bindingRef", "plural"]);
    private static readonly FrozenSet<string> _englishKeys = FrozenSet.Create(
            equalityComparer: StringComparer.Ordinal, source: ["schemaVersion", "id", "version", "locale", "rows"]);
    private static readonly FrozenSet<string> _expandedKeys = FrozenSet.Create(
            equalityComparer: StringComparer.Ordinal,
            source: ["schemaVersion", "id", "version", "testReplacementOnly", "shippedLocale", "rows", "fixtures"]);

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

    private static (string Id, CampCopyRow Row) ReadRow(JsonElement element, int index)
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
        var row = new CampCopyRow(text: element.GetProperty(propertyName: "text").GetString() ?? "",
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

    private static void CheckPlaceholders(string id, CampCopyRow row)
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
}
