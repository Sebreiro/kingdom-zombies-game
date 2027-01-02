using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.Content.FieldRules;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads one configuration file. It checks the size, the encoding, the depth, the names, the ID and the version before
/// the reader of the file sees the fields. Each refusal is an <see cref="InvalidDataException"/> that names the path
/// and carries a <see cref="DefinitionFault"/>.
/// </summary>
internal static class DefinitionReader
{
    internal static T Read<T>(string path, string id, Func<string, int, byte[]?> read, Func<JsonElement, T> parse)
    {
        try
        {
            byte[] bytes = Filled(path: path, bytes: read(arg1: path, arg2: RunDefinitions.MaximumDocumentBytes));
            _ = _utf8.GetCharCount(bytes: bytes);
            using var document = JsonDocument.Parse(utf8Json: bytes,
                    options: new JsonDocumentOptions { MaxDepth = 16 });
            return ReadOpen(path: path, id: id, root: document.RootElement, parse: parse);
        }
        catch (Exception error) when (IsRefusal(error: error) && DefinitionFault.Of(error: error) is null)
        {
            throw Refuse(path: path, error: error, fault: Whole(path: path, error: error));
        }
    }

    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    /// <summary>Refuses a missing file, an empty one and one above the largest size, each with a reason.</summary>
    private static byte[] Filled(string path, byte[]? bytes)
    {
        if (bytes is { Length: > 0 and <= RunDefinitions.MaximumDocumentBytes })
        {
            return bytes;
        }

        DefinitionReason reason = bytes is null ? DefinitionReason.MissingFile
                : bytes.Length == 0 ? DefinitionReason.EmptyFile : DefinitionReason.LargeFile;
        throw Refuse(path: path, error: new InvalidDataException(message: "bytes"), fault: new DefinitionFault(
                file: Path.GetFileName(path: path), field: "", value: null, reason: reason)
        {
            Maximum = reason is DefinitionReason.LargeFile ? RunDefinitions.MaximumDocumentBytes : null,
        });
    }

    /// <summary>Reads the fields. The place of a wrong value is known only while the document is open.</summary>
    private static T ReadOpen<T>(string path, string id, JsonElement root, Func<JsonElement, T> parse)
    {
        try
        {
            CheckUniqueProperties(value: root);
            Expect(parent: root, field: "header", ("id", id), ("version", 1));
            return parse(arg: root);
        }
        catch (InvalidDataException error) when (FieldFault.Of(error: error) is not null)
        {
            throw Refuse(path: path, error: error, fault: FieldFault.Of(error: error)?.In(
                    file: Path.GetFileName(path: path), root: root) ?? Whole(path: path, error: error));
        }
    }

    private static bool IsRefusal(Exception error)
    {
        return error is JsonException or InvalidDataException or IOException or DecoderFallbackException
                or UnauthorizedAccessException or InvalidOperationException;
    }

    /// <summary>Gets a fault without a field, for an error that knows no place.</summary>
    private static DefinitionFault Whole(string path, Exception error)
    {
        return new DefinitionFault(file: Path.GetFileName(path: path), field: "", value: null,
                reason: error is InvalidDataException ? DefinitionReason.Other : DefinitionReason.Format);
    }

    private static InvalidDataException Refuse(string path, Exception error, DefinitionFault fault)
    {
        return DefinitionCause.Carry(message: "RUN_DEFINITION_INVALID " + path + ": " + error.Message, fault: fault,
                first: error);
    }

    private static void CheckUniqueProperties(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            var seen = new HashSet<string>(capacity: value.GetPropertyCount(), comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                Require(condition: seen.Add(item: property.Name), field: property.Name, place: property.Value,
                        cause: FaultCause.Twice);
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
}
