using System;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Writes and reads the header of a save as JSON. The names of the fields and their meaning stay for all later
/// releases; a new field may only be added.
/// </summary>
internal static class SaveHeaderText
{
    /// <summary>Writes the fields in their fixed order.</summary>
    internal static byte[] Write(SaveHeader header)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(utf8Json: stream))
        {
            writer.WriteStartObject();
            writer.WriteNumber(propertyName: "format", value: header.Format);
            writer.WriteNumber(propertyName: "compatibility", value: header.Compatibility);
            writer.WriteString(propertyName: "release", value: header.Release);
            writer.WriteString(propertyName: "runId", value: header.RunId);
            writer.WriteString(propertyName: "runName", value: header.RunName);
            writer.WriteString(propertyName: "kind", value: _kinds[(int)header.Kind]);
            writer.WriteNumber(propertyName: "sequence", value: header.Sequence);
            writer.WriteNumber(propertyName: "day", value: header.Day);
            writer.WriteBoolean(propertyName: "night", value: header.Night);
            writer.WriteString(propertyName: "result", value: _results[header.Victory ? 1 : 0]);
            writer.WriteNumber(propertyName: "savedAt", value: header.SavedAt);
            writer.WriteNumber(propertyName: "bodyLength", value: header.BodyLength);
            writer.WriteNumber(propertyName: "bodyLimit", value: header.BodyLimit);
            writer.WriteString(propertyName: "bodySha256", value: header.BodySha256);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <summary>Reads the fields of a good header.</summary>
    internal static SaveHeader Read(ReadOnlyMemory<byte> json)
    {
        using var document = JsonDocument.Parse(utf8Json: json);
        JsonElement root = document.RootElement;
        return new SaveHeader
        {
            Format = root.GetProperty(propertyName: "format").GetInt32(),
            Compatibility = root.GetProperty(propertyName: "compatibility").GetInt32(),
            Release = Text(root: root, name: "release"),
            RunId = Text(root: root, name: "runId"),
            RunName = Text(root: root, name: "runName"),
            Kind = (SaveKind)Array.IndexOf(array: _kinds, value: Text(root: root, name: "kind")),
            Sequence = root.GetProperty(propertyName: "sequence").GetInt64(),
            Day = root.GetProperty(propertyName: "day").GetInt32(),
            Night = root.GetProperty(propertyName: "night").GetBoolean(),
            Victory = Text(root: root, name: "result") is "victory",
            SavedAt = root.GetProperty(propertyName: "savedAt").GetInt64(),
            BodyLength = root.GetProperty(propertyName: "bodyLength").GetInt32(),
            BodyLimit = root.GetProperty(propertyName: "bodyLimit").GetInt32(),
            BodySha256 = Text(root: root, name: "bodySha256"),
        };
    }

    private static readonly string[] _kinds = ["manual", "dawn", "exit"];
    private static readonly string[] _results = ["in-progress", "victory"];

    private static string Text(JsonElement root, string name)
    {
        return root.GetProperty(propertyName: name).GetString() ?? "";
    }
}
