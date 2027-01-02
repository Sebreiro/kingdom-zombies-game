using System;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation;

/// <summary>
/// Reads the members of a file of this computer. A wrong value stops the start with the code of the file, its path and
/// the field, because section 12.3 forbids a silent replacement. A member that the game does not know is left alone.
/// </summary>
internal sealed class ClientFields
{
    internal ClientFields(string code, string path)
    {
        _place = code + " " + path;
    }

    /// <summary>Reads the whole file after its form, its identity and its version are right.</summary>
    internal T Read<T>(ReadOnlySpan<byte> bytes, string id, Func<JsonElement, T> read)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes.ToArray(),
                    options: new JsonDocumentOptions { MaxDepth = 8 });
            JsonElement root = document.RootElement;
            if (root.ValueKind is not JsonValueKind.Object)
            {
                throw new InvalidDataException(message: _place + " is not a JSON object");
            }

            if (!StringComparer.Ordinal.Equals(x: Text(parent: root, name: "id", field: "id"), y: id))
            {
                throw Refuse(field: "id", reason: "must be " + id);
            }

            _ = Number(parent: root, name: "version", field: "version", minimum: 1, maximum: 1);
            return read(arg: root);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: _place + " is not valid JSON", innerException: error);
        }
    }

    internal JsonElement Member(JsonElement parent, string name, string field, JsonValueKind kind)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind == kind ? value
                : throw Refuse(field: field, reason: "must be there as " + kind);
    }

    internal string Text(JsonElement parent, string name, string field)
    {
        return Member(parent: parent, name: name, field: field, kind: JsonValueKind.String).GetString() ?? "";
    }

    internal double Number(JsonElement parent, string name, string field, double minimum, double maximum)
    {
        double value = Member(parent: parent, name: name, field: field, kind: JsonValueKind.Number).GetDouble();
        return value >= minimum && value <= maximum ? value : throw Refuse(field: field,
                reason: FormattableString.Invariant(formattable: $"must be a number from {minimum} to {maximum}"));
    }

    internal bool Flag(JsonElement parent, string name, string field)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? value.GetBoolean() : throw Refuse(field: field, reason: "must be true or false");
    }

    internal int Whole(JsonElement parent, string name, string field, int minimum, int maximum)
    {
        double value = Number(parent: parent, name: name, field: field, minimum: minimum, maximum: maximum);
        return value == Math.Floor(d: value) ? (int)value : throw Refuse(field: field,
                reason: "must be a whole number");
    }

    internal InvalidDataException Refuse(string field, string reason)
    {
        return new InvalidDataException(message: _place + " " + field + " " + reason);
    }

    private readonly string _place;
}
