using System;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Reads the strict JSON of the camp audio catalog and packs (AC-41, A-15): the size-checked, depth-limited document
/// open, the typed field reads and the CAMP_AUDIO failure. It keeps no state; <see cref="FoundationCampAudio"/> parses
/// the catalog and the packs through it and the player reads its documents with its failure.
/// </summary>
internal static class CampAudioJson
{
    internal static JsonDocument Open(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length is 0 or > FoundationCampAudio.MaximumDocumentBytes)
        {
            throw Fail(code: "CAMP_AUDIO_SIZE", detail: bytes.Length.ToString(provider: CultureInfo.InvariantCulture));
        }

        try
        {
            return JsonDocument.Parse(utf8Json: bytes.ToArray(), options: new JsonDocumentOptions
            {
                MaxDepth = 16,
                AllowDuplicateProperties = false,
            });
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: "CAMP_AUDIO_JSON " + error.Message, innerException: error);
        }
    }

    internal static double Percent(JsonElement parent, string name)
    {
        return Integer(parent: parent, name: name, minimum: 0, maximum: 100, code: "CAMP_AUDIO_ROUTE");
    }

    internal static JsonElement Field(JsonElement parent, string name, string code)
    {
        return parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: code, detail: name);
    }

    internal static string Text(JsonElement parent, string name, string code)
    {
        JsonElement value = Field(parent: parent, name: name, code: code);
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : throw Fail(code: code,
                detail: name);
    }

    internal static long Integer(JsonElement parent, string name, long minimum, long maximum, string code)
    {
        JsonElement value = Field(parent: parent, name: name, code: code);
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(value: out long number)
                && number >= minimum && number <= maximum ? number : throw Fail(code: code, detail: name);
    }

    internal static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }
}
