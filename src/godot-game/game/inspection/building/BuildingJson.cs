using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Inspection.Building;

/// <summary>Reads required values from the building definition documents.</summary>
internal static class BuildingJson
{
    internal static string Text(JsonElement value, string name)
    {
        return value.GetProperty(propertyName: name).GetString()
                ?? throw new InvalidDataException(message: "BUILDING_NULL_TEXT " + name);
    }

    internal static void ValidateValue(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!names.Add(item: property.Name))
                {
                    throw new InvalidDataException(message: "BUILDING_DUPLICATE_KEY");
                }

                ValidateValue(value: property.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            if (value.GetArrayLength() > 512)
            {
                throw new InvalidDataException(message: "BUILDING_ARRAY_LIMIT");
            }

            foreach (JsonElement element in value.EnumerateArray())
            {
                ValidateValue(value: element);
            }
        }
        else if (value.ValueKind == JsonValueKind.Number && !double.IsFinite(d: value.GetDouble()))
        {
            throw new InvalidDataException(message: "BUILDING_NONFINITE");
        }
    }

    internal static void RequireDefense(bool valid, string diagnostic)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "DEFENSE_" + diagnostic);
        }
    }

    internal static JsonElement DefensePart(JsonElement pack, string key)
    {
        foreach (JsonElement part in pack.GetProperty(propertyName: "parts").EnumerateArray())
        {
            if (StringComparer.Ordinal.Equals(x: Text(value: part, name: "key"), y: key))
            {
                return part;
            }
        }

        throw new InvalidDataException(message: "DEFENSE_PART_REFERENCE " + key);
    }

    internal static void DefensePair(JsonElement pair, double first, double second, string diagnostic)
    {
        RequireDefense(valid: pair.GetArrayLength() == 2 && pair[0].GetDouble() == first
                && pair[1].GetDouble() == second, diagnostic: diagnostic);
    }

    internal static void DefenseRectSize(JsonElement part, int width, int height)
    {
        JsonElement rect = part.GetProperty(propertyName: "atlasRect");
        RequireDefense(valid: rect[2].GetInt32() == width && rect[3].GetInt32() == height,
                diagnostic: "PART_SIZE");
    }
}
