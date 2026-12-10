using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Builds the independent census of the 180 required obligation IDs and reads the approved
/// expected-obligations register and the pack index reference to it; each failure becomes one diagnostic.
/// </summary>
internal static class ContentCensus
{
    internal static Dictionary<string, string> Census()
    {
        var result = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach ((string prefix, int count) in new (string, int)[]
        {
            ("CH", 13), ("AN", 18), ("IT", 24), ("BL", 16), ("EN", 11), ("FX", 12),
            ("UI", 27), ("AU", 30), ("DT", 27), ("TXT", 2),
        })
        {
            for (int number = 1; number <= count; number++)
            {
                result.Add(key: prefix + "-" + number.ToString(format: "D2", provider: CultureInfo.InvariantCulture),
                        value: "Unavailable metadata — independent register invalid or missing");
            }
        }

        return result;
    }

    internal static void ReadExpected(byte[]? bytes, Dictionary<string, string> expected, List<string> errors)
    {
        try
        {
            using JsonDocument parsed = Parse(bytes: bytes);
            JsonElement root = parsed.RootElement;
            if (bytes?.Length != 25345 || !StringComparer.Ordinal.Equals(x: Digest(bytes: bytes), y: ExpectedSha256)
                    || Integer(row: root, field: "schemaVersion") != 1
                    || !StringComparer.Ordinal.Equals(x: Text(row: root, field: "authority"),
                            y: "specs/0.1/assets-and-resources.md"))
            {
                throw new FormatException(message: "approved independent register bytes/header/hash required");
            }

            JsonElement[] rows = Rows(root: root, field: "obligations");
            if (rows.Length != 180 || rows.Select(selector: row => Text(row: row, field: "id"))
                    .Distinct(comparer: StringComparer.Ordinal).Count() != 180
                    || rows.Any(predicate: row => !expected.ContainsKey(key: Text(row: row, field: "id"))))
            {
                throw new FormatException(message: "exact independent180 census required");
            }

            foreach (JsonElement row in rows)
            {
                expected[Text(row: row, field: "id")] = Text(row: row, field: "name") + "\nSource: "
                        + Text(row: row, field: "source");
            }
        }
        catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
        {
            errors.Add(item: Diagnostic(id: "expected", path: ExpectedPath, field: "$", value: "independent180",
                    reason: error.Message));
        }
    }

    internal static void CheckExpectedReference(JsonElement root, List<string> errors)
    {
        try
        {
            JsonElement row = Required(row: root, field: "expectedObligations");
            if (StringComparer.Ordinal.Equals(x: Text(row: row, field: "path"), y: "src/godot-game/" + ExpectedPath)
                    && Integer(row: row, field: "bytes") == 25345
                    && StringComparer.Ordinal.Equals(x: Text(row: row, field: "sha256"), y: ExpectedSha256))
            {
                return;
            }

            throw new FormatException(message: "exact approved independent register reference required");
        }
        catch (FormatException error)
        {
            errors.Add(item: Diagnostic(id: "expected", path: ExpectedPath, field: "expectedObligations",
                    value: root.TryGetProperty(propertyName: "expectedObligations", value: out JsonElement row)
                            ? row.GetRawText() : "missing", reason: error.Message));
        }
    }
}
