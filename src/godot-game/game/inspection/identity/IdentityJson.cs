using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Inspection.Identity;

/// <summary>Bounds, reads and compares the strict JSON values of the identity inspection documents.</summary>
internal static class IdentityJson
{
    internal static void ValidateValue(JsonElement value, ref int count)
    {
        if (++count > 16000)
        {
            throw new InvalidDataException(message: "IDENTITY_DOCUMENT_COUNT");
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!keys.Add(item: property.Name) || property.Name is "__proto__" or "constructor" or "prototype")
                {
                    throw new InvalidDataException(message: "IDENTITY_DOCUMENT_KEY");
                }

                ValidateValue(value: property.Value, count: ref count);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in value.EnumerateArray())
            {
                ValidateValue(value: child, count: ref count);
            }
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            string text = value.GetString() ?? throw new InvalidDataException(message: "IDENTITY_DOCUMENT_TEXT");
            if (text.Length > 4096 || !text.IsNormalized(normalizationForm: NormalizationForm.FormC)
                    || text.Any(predicate: character => char.IsControl(c: character)))
            {
                throw new InvalidDataException(message: "IDENTITY_DOCUMENT_TEXT");
            }
        }
        else if (value.ValueKind == JsonValueKind.Number && !double.IsFinite(d: value.GetDouble()))
        {
            throw new InvalidDataException(message: "IDENTITY_DOCUMENT_NUMBER");
        }
    }

    internal static string Text(JsonElement value, string name)
    {
        string text = value.GetProperty(propertyName: name).GetString()
                ?? throw new InvalidDataException(message: "IDENTITY_TEXT");
        if (text.Length is 0 or > 256)
        {
            throw new InvalidDataException(message: "IDENTITY_TEXT");
        }

        return text;
    }

    internal static JsonElement Find(JsonElement values, string id)
    {
        return values.EnumerateArray().Single(predicate: value =>
                Same(left: Text(value: value, name: "id"), right: id));
    }

    internal static string EventText(JsonElement input)
    {
        string kind = Text(value: input, name: "kind");
        string key = Text(value: input, name: "key");
        string[] modifiers = [.. input.GetProperty(propertyName: "modifiers").EnumerateArray()
                .Select(selector: value => value.GetString()
                        ?? throw new InvalidDataException(message: "IDENTITY_BINDING_EVENT"))];
        string[] order = ["Ctrl", "Alt", "Shift", "Meta"];
        if (kind is not ("key" or "mouse") || modifiers.Length > 4
                || modifiers.Distinct(comparer: StringComparer.Ordinal).Count() != modifiers.Length
                || modifiers.Any(predicate: value => !order.Contains(value: value, comparer: StringComparer.Ordinal)))
        {
            throw new InvalidDataException(message: "IDENTITY_BINDING_EVENT");
        }

        return string.Join(separator: " + ", values: order.Where(predicate: value => modifiers.Contains(
                value: value, comparer: StringComparer.Ordinal))
                .Append(element: kind is "mouse" ? "Mouse " + key : key));
    }

    internal static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }
}
