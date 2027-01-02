using System;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation;

/// <summary>
/// One small settings file of a local profile: a JSON object with a schema number and one section. The file is never
/// sent to a host and is not part of a save. Reading never fails: a missing, oversized,
/// corrupt or newer file gives the fallback. The file of a newer game stays as it is until a setting changes, and then
/// a copy of it stays beside the new file. Before each profile had its own file, all of them shared one. That one is
/// only read: the first use of a profile copies it.
/// </summary>
internal sealed class LocalSettingsFile
{
    internal const int MaximumBytes = 65_536;

    /// <summary>
    /// Names the file in the folder of a profile. <paramref name="shared"/> is the folder of the file that all
    /// profiles shared. When both folders are the same, the file is the shared one and no write changes it.
    /// </summary>
    internal LocalSettingsFile(string directory, string name, int schema, Action<string, string>? publish,
            string? shared = null)
    {
        _path = Path.Combine(path1: Path.GetFullPath(path: directory), path2: name);
        _shared = shared is null ? null : Path.Combine(path1: Path.GetFullPath(path: shared), path2: name);
        _schema = schema;
        _publish = publish;
    }

    /// <summary>
    /// Reads the section, or gets the fallback when the file has no such object. A name or a text with half of a
    /// surrogate pair is valid JSON, and reading it is an invalid operation.
    /// </summary>
    internal T Read<T>(string section, Func<JsonElement, T> read, T fallback)
    {
        try
        {
            using JsonDocument? document = Load(path: Adopt());
            return document is not null && SchemaOf(document: document) == _schema
                    && document.RootElement.TryGetProperty(propertyName: section, value: out JsonElement found)
                    && found.ValueKind is JsonValueKind.Object ? read(arg: found) : fallback;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
                or InvalidOperationException)
        {
            return fallback;
        }
    }

    /// <summary>
    /// Replaces the whole file at once and keeps a copy of a newer game's one. Returns false when the computer refuses
    /// either; the file then stays as it was. The shared file always stays as it is.
    /// </summary>
    internal bool Write(object content)
    {
        if (StringComparer.Ordinal.Equals(x: _path, y: _shared))
        {
            return false;
        }

        try
        {
            KeepNewer();
            LocalFile.Replace(path: _path, bytes: JsonSerializer.SerializeToUtf8Bytes(value: content),
                    publish: _publish);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private readonly string _path;
    private readonly string? _shared;
    private readonly int _schema;
    private readonly Action<string, string>? _publish;

    /// <summary>Gets the version of the file, or null when it has none that can be read.</summary>
    private static int? SchemaOf(JsonDocument document)
    {
        try
        {
            return document.RootElement.ValueKind is JsonValueKind.Object
                    && document.RootElement.TryGetProperty(propertyName: "schema", value: out JsonElement schema)
                    && schema.ValueKind is JsonValueKind.Number && schema.TryGetInt32(value: out int version)
                    ? version : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Reads the file, or null when it is missing, oversized or no JSON.</summary>
    private static JsonDocument? Load(string path)
    {
        var file = new FileInfo(fileName: path);
        if (!file.Exists || file.Length > MaximumBytes)
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: path),
                    options: new JsonDocumentOptions { MaxDepth = 8 });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Copies the shared file to its place at the first use of the profile, byte for byte, and gives the file to read.
    /// While the computer refuses the copy that is the shared one, so nobody misses the own settings meanwhile.
    /// </summary>
    private string Adopt()
    {
        if (_shared is null || File.Exists(path: _path)
                || new FileInfo(fileName: _shared) is not { Exists: true, Length: <= MaximumBytes })
        {
            return _path;
        }

        try
        {
            LocalFile.Replace(path: _path, bytes: File.ReadAllBytes(path: _shared), publish: _publish);
            return _path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return _shared;
        }
    }

    /// <summary>
    /// Copies the file of a newer game to <c>name.schema-{version}.json</c>. A copy from before is older than the file
    /// and is replaced.
    /// </summary>
    private void KeepNewer()
    {
        using JsonDocument? document = Load(path: _path);
        if (document is not null && SchemaOf(document: document) is { } version && version > _schema)
        {
            string kept = string.Create(provider: CultureInfo.InvariantCulture, handler: $"schema-{version}.json");
            File.Copy(sourceFileName: _path, destFileName: Path.ChangeExtension(path: _path, extension: kept),
                    overwrite: true);
        }
    }
}
