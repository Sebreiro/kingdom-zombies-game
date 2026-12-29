using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads and checks single fields of the authored definition documents, and converts authored seconds to
/// milliseconds and authored units to subunits. A failed read or check throws an InvalidDataException whose
/// message is the field name (for a cross-document check, the field and its authority); the run definitions
/// loader prefixes the document path. RunDefinitions and the camp definition readers share these members.
/// </summary>
internal static class JsonFields
{
    internal static decimal Milliseconds(JsonElement root, string name, decimal minimum = 0)
    {
        return Number(parent: root, field: name, minimum: minimum,
                maximum: RunDefinitions.MaximumDurationSeconds) * 1000;
    }

    internal static JsonElement FieldFrom(Dictionary<string, JsonElement> rows, string id)
    {
        return rows.TryGetValue(key: id, value: out JsonElement row) ? row : throw Invalid(field: id);
    }

    internal static Dictionary<string, JsonElement> IndexById(JsonElement rows, string field)
    {
        var indexed = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string id = Text(parent: row, field: field);
            Require(condition: indexed.TryAdd(key: id, value: row), field: field + "." + id);
        }

        return indexed;
    }

    internal static ImmutableArray<string> ReadOutfit(JsonElement parent, string field)
    {
        return [.. Array(parent: parent, field: field).EnumerateArray()
                .Select(selector: value => ReadText(value: value, field: field))];
    }

    internal static JsonElement Array(JsonElement parent, string field)
    {
        JsonElement value = Field(parent: parent, field: field);
        Require(condition: value.ValueKind is JsonValueKind.Array, field: field);
        return value;
    }

    internal static JsonElement Field(JsonElement parent, string field)
    {
        if (parent.ValueKind is not JsonValueKind.Object)
        {
            throw FieldFault.At(message: field, value: parent, cause: FaultCause.Entries);
        }

        return parent.TryGetProperty(propertyName: field, value: out JsonElement value) ? value
                : throw FieldFault.Missing(message: field, parent: parent, member: field, cause: FaultCause.Empty);
    }

    internal static bool Flag(JsonElement parent, string field)
    {
        return Field(parent: parent, field: field).ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw Invalid(field: field),
        };
    }

    internal static string Text(JsonElement parent, string field)
    {
        return ReadText(value: Field(parent: parent, field: field), field: field);
    }

    internal static string? NullableText(JsonElement parent, string field)
    {
        JsonElement value = Field(parent: parent, field: field);
        return value.ValueKind is JsonValueKind.Null ? null : ReadText(value: value, field: field);
    }

    internal static string ReadText(JsonElement value, string field)
    {
        return value.ValueKind is JsonValueKind.String && value.GetString() is { Length: > 0 and <= 128 } text
                ? text : throw Invalid(field: field);
    }

    internal static int Integer(JsonElement parent, string field, int minimum, int maximum)
    {
        return ReadInteger(value: Field(parent: parent, field: field), field: field, minimum: minimum,
                maximum: maximum);
    }

    internal static int ReadInteger(JsonElement value, string field, int minimum, int maximum)
    {
        if (value.ValueKind is not JsonValueKind.Number)
        {
            throw FieldFault.At(message: field, value: value, cause: FaultCause.Number);
        }

        return value.TryGetInt32(value: out int number) && number >= minimum && number <= maximum ? number
                : throw FieldFault.At(message: field, value: value, cause: FaultCause.Whole(minimum: minimum,
                        maximum: maximum));
    }

    internal static decimal Number(JsonElement parent, string field, decimal minimum, decimal maximum)
    {
        JsonElement value = Field(parent: parent, field: field);
        if (value.ValueKind is not JsonValueKind.Number)
        {
            throw FieldFault.At(message: field, value: value, cause: FaultCause.Number);
        }

        return value.TryGetDecimal(value: out decimal number) && number >= minimum && number <= maximum ? number
                : throw FieldFault.At(message: field, value: value, cause: FaultCause.Between(minimum: minimum,
                        maximum: maximum));
    }

    internal static void Require(bool condition, string field)
    {
        if (!condition)
        {
            throw Invalid(field: field);
        }
    }

    internal static InvalidDataException Invalid(string field)
    {
        return new InvalidDataException(message: field);
    }

    internal static void RequireText(JsonElement parent, string field, string expected)
    {
        Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: parent, field: field), y: expected),
                field: field);
    }

    internal static void RequireFlag(JsonElement parent, string field, bool expected)
    {
        Require(condition: Flag(parent: parent, field: field) == expected, field: field);
    }

    internal static void RequireSame(bool condition, string field, string authority)
    {
        Require(condition: condition, field: field + " != " + authority);
    }

    internal static long Subunits(JsonElement parent, string field, int minimum, int maximum)
    {
        return checked(Integer(parent: parent, field: field, minimum: minimum, maximum: maximum)
                * RunWorld.SubunitsPerUnit);
    }
}
