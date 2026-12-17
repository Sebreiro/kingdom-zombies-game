using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Inspection.Camp;

/// <summary>Reads, bounds and compares the strict JSON values and hashes of the camp inspection documents.</summary>
internal static class CampJson
{
    internal static JsonElement ReadDocument(byte[] bytes, bool mapDependency)
    {
        if (bytes.Length is 0 or > 1048576 || bytes[0] == 239)
        {
            throw new InvalidDataException(message: "CAMP_DOCUMENT_SIZE");
        }

        string text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes: bytes);
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 20 });
        int count = 0;
        Check(value: document.RootElement, count: ref count, mapPosition: mapDependency ? 0 : -1);
        return document.RootElement.Clone();
    }

    internal static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static string Text(JsonElement value, string key)
    {
        string text = value.GetProperty(propertyName: key).GetString()
                ?? throw new InvalidDataException(message: "CAMP_TEXT " + key);
        if (text.Length is 0 or > 4096)
        {
            throw new InvalidDataException(message: "CAMP_TEXT " + key);
        }

        return text;
    }

    internal static int Number(JsonElement value, string key, int minimum, int maximum)
    {
        if (!value.GetProperty(propertyName: key).TryGetInt32(value: out int number)
                || number < minimum || number > maximum)
        {
            throw new InvalidDataException(message: "CAMP_RANGE " + key);
        }

        return number;
    }

    internal static void Require(bool condition, string code)
    {
        if (!condition)
        {
            throw new InvalidDataException(message: code);
        }
    }

    internal static void Unique(JsonElement rows)
    {
        Require(condition: rows.GetArrayLength() is > 0 and <= 128
                && rows.EnumerateArray().Select(selector: row => Text(value: row, key: "id"))
                        .Distinct(comparer: StringComparer.Ordinal).Count() == rows.GetArrayLength(),
                code: "CAMP_DUPLICATE_ID");
    }

    internal static JsonElement Find(JsonElement rows, string id)
    {
        JsonElement[] matches = [.. rows.EnumerateArray().Where(predicate: row =>
                Same(left: Text(value: row, key: "id"), right: id))];
        Require(condition: matches.Length == 1, code: "CAMP_REFERENCE " + id);
        return matches[0];
    }

    internal static void Bind(JsonElement manifest, byte[][] inputs)
    {
        JsonElement bindings = manifest.GetProperty(propertyName: "bindings");
        Require(condition: Same(left: Text(value: manifest, key: "id"), right: "ui-camp")
                && manifest.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && !manifest.GetProperty(propertyName: "gameplayTransactions").GetBoolean()
                && bindings.GetArrayLength() == _paths.Length && inputs.Length == _paths.Length,
                code: "CAMP_BINDINGS");
        for (int index = 0; index < _paths.Length; index++)
        {
            Require(condition: inputs[index].Length > 0 && inputs[index].Length <= 16777216,
                    code: "CAMP_BINDING_SIZE");
            string digest = Convert.ToHexStringLower(inArray: SHA256.HashData(source: inputs[index]));
            Require(condition: Same(left: Text(value: bindings[index], key: "path"), right: _paths[index])
                    && Same(left: Text(value: bindings[index], key: "sha256"), right: digest),
                    code: "CAMP_BINDING_HASH " + _paths[index]);
        }
    }

    internal static void BindWarnings(JsonElement manifest, byte[][] inputs)
    {
        string[] paths = ["content/ui/map-spectator-warnings.json", "content/world/map.json",
            "content/packs/ui-identity.json", "assets/ui/InspectionTheme.tres", "assets/ui/LiberationSans.ttf",
            "assets/ui/PerfectDOSVGA437.ttf", "assets/ui/Fallback.ttf", "assets/common/donor-kit.png"];
        JsonElement bindings = manifest.GetProperty(propertyName: "bindings");
        Require(condition: Same(left: Text(value: manifest, key: "id"), right: "ui-map-warnings")
                && manifest.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && !manifest.GetProperty(propertyName: "gameplayTransactions").GetBoolean()
                && bindings.GetArrayLength() == paths.Length && inputs.Length == paths.Length,
                code: "CAMP_MAP_BINDINGS");
        for (int index = 0; index < paths.Length; index++)
        {
            Require(condition: inputs[index].Length is > 0 and <= 16777216, code: "CAMP_BINDING_SIZE");
            Require(condition: Same(left: Text(value: bindings[index], key: "path"), right: paths[index])
                    && Same(left: Text(value: bindings[index], key: "sha256"), right:
                            Convert.ToHexStringLower(inArray: SHA256.HashData(source: inputs[index]))),
                    code: "CAMP_BINDING_HASH " + paths[index]);
        }
    }

    private static readonly string[] _paths = ["content/ui/camp-panels.json", "content/config/items.json",
        "content/world/main-assemblies.json", "content/world/defense-assemblies.json", "content/world/map.json",
        "content/packs/ui-identity.json", "assets/ui/InspectionTheme.tres", "assets/ui/LiberationSans.ttf",
        "assets/ui/PerfectDOSVGA437.ttf", "assets/ui/Fallback.ttf", "assets/equipment/items-01-10.png",
        "assets/equipment/items-11-24.png", "assets/common/donor-kit.png"];

    private static void Check(JsonElement value, ref int count, int mapPosition)
    {
        Require(condition: ++count <= 30000, code: "CAMP_DOCUMENT_COUNT");
        if (value.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                Require(condition: keys.Add(item: property.Name)
                        && property.Name is not ("__proto__" or "prototype" or "constructor"),
                        code: "CAMP_DOCUMENT_KEY");
                int position = mapPosition == 0 && Same(left: property.Name, right: "native") ? 1 : -1;
                if (mapPosition == 1 && Same(left: property.Name, right: "nodes"))
                {
                    position = 2;
                }

                Check(value: property.Value, count: ref count, mapPosition: position);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            Require(condition: value.GetArrayLength() <= (mapPosition == 2 ? 512 : 256),
                    code: "CAMP_ARRAY_COUNT");
            foreach (JsonElement child in value.EnumerateArray())
            {
                Check(value: child, count: ref count, mapPosition: -1);
            }
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            string text = value.GetString() ?? "";
            Require(condition: text.Length <= 4096 && text.IsNormalized(normalizationForm: NormalizationForm.FormC)
                    && !text.Any(predicate: character => char.IsControl(c: character)), code: "CAMP_ENCODING");
        }
        else if (value.ValueKind == JsonValueKind.Number)
        {
            Require(condition: double.IsFinite(d: value.GetDouble()), code: "CAMP_NUMBER");
        }
    }
}
