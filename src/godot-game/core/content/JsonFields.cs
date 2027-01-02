using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.FieldRules;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads and checks single fields of the authored definition documents, and converts authored seconds to
/// milliseconds and authored units to subunits. A failed read or check throws an InvalidDataException whose
/// message is the field name (for a cross-document check, the field and its authority), with the place of the wrong
/// value and the reason inside (<see cref="FieldFault"/>). <see cref="DefinitionReader"/> puts the document path in
/// front. RunDefinitions and the camp definition readers share these members.
/// </summary>
internal static class JsonFields
{
    internal static decimal Milliseconds(JsonElement root, string name, decimal minimum = 0)
    {
        return Number(parent: root, field: name, minimum: minimum,
                maximum: RunDefinitions.MaximumDurationSeconds) * 1000;
    }

    /// <summary>
    /// Gets a row by its ID from the index of a list. The known IDs tell a wrong one in the list from a missing row.
    /// </summary>
    internal static JsonElement FieldFrom(Dictionary<string, JsonElement> rows, string id, JsonElement list,
            string field, ImmutableArray<string> known)
    {
        return rows.TryGetValue(key: id, value: out JsonElement row) ? row
                : throw Absent(id: id, rows: list, field: field, known: known);
    }

    internal static Dictionary<string, JsonElement> IndexById(JsonElement rows, string field)
    {
        var indexed = new Dictionary<string, JsonElement>(capacity: rows.GetArrayLength(),
                comparer: StringComparer.Ordinal);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string id = Text(parent: row, field: field);
            Require(condition: indexed.TryAdd(key: id, value: row), field: field + "." + id,
                    place: Field(parent: row, field: field), cause: FaultCause.Twice);
        }

        return indexed;
    }

    internal static ImmutableArray<string> ReadOutfit(JsonElement parent, string field)
    {
        JsonElement list = Array(parent: parent, field: field);
        ImmutableArray<string>.Builder texts = ImmutableArray.CreateBuilder<string>(
                initialCapacity: list.GetArrayLength());
        foreach (JsonElement value in list.EnumerateArray())
        {
            texts.Add(item: ReadText(value: value, field: field));
        }

        return texts.MoveToImmutable();
    }

    internal static JsonElement Array(JsonElement parent, string field)
    {
        JsonElement value = Field(parent: parent, field: field);
        Require(condition: value.ValueKind is JsonValueKind.Array, field: field, place: value,
                cause: FaultCause.Entries);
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
        JsonElement value = Field(parent: parent, field: field);
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw FieldFault.At(message: field, value: value, cause: FaultCause.Fixed(
                    expected: "true or false")),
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
                ? text : throw FieldFault.At(message: field, value: value, cause: FaultCause.Text);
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

    internal static void RequireText(JsonElement parent, string field, string expected)
    {
        Expect(parent: parent, field: field, (field, expected));
    }

    internal static void RequireFlag(JsonElement parent, string field, bool expected)
    {
        Expect(parent: parent, field: field, (field, expected));
    }

    /// <summary>Refuses the value at the place when another file holds a different one for the same rule.</summary>
    internal static void RequireSame(bool condition, string field, string authority, JsonElement place)
    {
        Require(condition: condition, field: field + " != " + authority, place: place,
                cause: FaultCause.Same(authority: authority));
    }

    internal static long Subunits(JsonElement parent, string field, int minimum, int maximum)
    {
        return checked(Integer(parent: parent, field: field, minimum: minimum, maximum: maximum)
                * RunWorld.SubunitsPerUnit);
    }
}
