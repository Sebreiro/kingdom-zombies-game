using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace KingdomZombies.Core.Content;

/// <summary>Finds the path of an element in its document, and makes the text of its value.</summary>
internal static class FieldPath
{
    /// <summary>
    /// Gets the names and the row numbers from the root to the element, with dots between them. The search compares the
    /// place in the file and never the value, because two rows can be equal. An element of another document has none.
    /// </summary>
    internal static string? Of(JsonElement root, JsonElement element)
    {
        ReadOnlySpan<byte> file = JsonMarshal.GetRawUtf8Value(element: root);
        ReadOnlySpan<byte> part = JsonMarshal.GetRawUtf8Value(element: element);
        if (!file.Overlaps(other: part, elementOffset: out int start))
        {
            return null;
        }

        var steps = new List<string>();
        JsonElement next = root;
        while (JsonMarshal.GetRawUtf8Value(element: next).Length != part.Length)
        {
            if (Enter(file: file, parent: next, start: start) is not { } found)
            {
                return null;
            }

            (string step, next) = found;
            steps.Add(item: step);
        }

        return string.Join(separator: '.', values: steps);
    }

    /// <summary>
    /// Gets a text without its quotes, an empty one with them, and every other value as JSON. A text with half a
    /// character cannot be read, so it stays as it stands in the file.
    /// </summary>
    internal static string Show(JsonElement element)
    {
        try
        {
            return element.ValueKind is JsonValueKind.String
                    ? element.GetString() is { Length: > 0 } text ? text : "\"\"" : Compact(element: element);
        }
        catch (InvalidOperationException)
        {
            return element.GetRawText();
        }
    }

    private static string Compact(JsonElement element)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(bufferWriter: buffer, options: new JsonWriterOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }))
        {
            element.WriteTo(writer: writer);
        }

        return Encoding.UTF8.GetString(bytes: buffer.WrittenSpan);
    }

    /// <summary>Gets the member or the row that holds the place, with its name or its number.</summary>
    private static (string step, JsonElement element)? Enter(ReadOnlySpan<byte> file, JsonElement parent, int start)
    {
        if (parent.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty member in parent.EnumerateObject())
            {
                if (Holds(file: file, element: member.Value, start: start))
                {
                    return (member.Name, member.Value);
                }
            }
        }
        else if (parent.ValueKind is JsonValueKind.Array)
        {
            int row = 0;
            foreach (JsonElement element in parent.EnumerateArray())
            {
                if (Holds(file: file, element: element, start: start))
                {
                    return (row.ToString(provider: CultureInfo.InvariantCulture), element);
                }

                row++;
            }
        }

        return null;
    }

    private static bool Holds(ReadOnlySpan<byte> file, JsonElement element, int start)
    {
        ReadOnlySpan<byte> bytes = JsonMarshal.GetRawUtf8Value(element: element);
        return file.Overlaps(other: bytes, elementOffset: out int first) && first <= start
                && start < first + bytes.Length;
    }
}
