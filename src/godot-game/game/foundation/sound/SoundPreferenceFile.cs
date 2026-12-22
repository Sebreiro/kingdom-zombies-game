using System;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound;

/// <summary>
/// Keeps the volumes of this computer in <c>preferences.json</c> beside the local profiles. The file is never sent to
/// a host and is not part of a save. Reading never fails: a missing, oversized, corrupt or newer file gives the
/// shipped defaults, and a single missing or invalid value gives its own default. The file of a newer game stays as it
/// is until the player changes a volume, and then a copy of it stays beside the new file.
/// </summary>
internal sealed class SoundPreferenceFile
{
    internal const string FileName = "preferences.json";
    internal const int Schema = 1;
    internal const int MaximumBytes = 65_536;

    internal SoundPreferenceFile(string directory, Action<string, string>? publish = null)
    {
        _path = Path.Combine(path1: Path.GetFullPath(path: directory), path2: FileName);
        _publish = publish;
    }

    internal SoundVolumes Read(SoundVolumes defaults)
    {
        try
        {
            using JsonDocument? document = Load();
            return document is not null && SchemaOf(document: document) == Schema
                    && document.RootElement.TryGetProperty(propertyName: "sound", value: out JsonElement sound)
                    ? Volumes(sound: sound, defaults: defaults) : defaults;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return defaults;
        }
    }

    /// <summary>
    /// Replaces the whole file at once and keeps a copy of a newer game's one. Returns false when the computer refuses
    /// either; the file then stays as it was.
    /// </summary>
    internal bool Write(SoundVolumes volumes)
    {
        try
        {
            KeepNewer();
            LocalFile.Replace(path: _path, bytes: JsonSerializer.SerializeToUtf8Bytes(value: new
            {
                schema = Schema,
                sound = new
                {
                    masterPercent = volumes.Master,
                    effectsPercent = volumes.Effects,
                    ambiencePercent = volumes.Ambience,
                    musicPercent = volumes.Music,
                    muted = volumes.Muted,
                },
            }), publish: _publish);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private readonly string _path;
    private readonly Action<string, string>? _publish;

    /// <summary>Gets the version of the file, or null when it has none.</summary>
    private static int? SchemaOf(JsonDocument document)
    {
        return document.RootElement.ValueKind is JsonValueKind.Object
                && document.RootElement.TryGetProperty(propertyName: "schema", value: out JsonElement schema)
                && schema.ValueKind is JsonValueKind.Number && schema.TryGetInt32(value: out int version)
                ? version : null;
    }

    /// <summary>Reads the file, or null when it is missing, oversized or no JSON.</summary>
    private JsonDocument? Load()
    {
        var file = new FileInfo(fileName: _path);
        if (!file.Exists || file.Length > MaximumBytes)
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: _path),
                    options: new JsonDocumentOptions { MaxDepth = 8 });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Copies the file of a newer game to <c>preferences.schema-{version}.json</c>. A copy from before is older than
    /// the file and is replaced.
    /// </summary>
    private void KeepNewer()
    {
        using JsonDocument? document = Load();
        if (document is not null && SchemaOf(document: document) is { } version && version > Schema)
        {
            string kept = string.Create(provider: CultureInfo.InvariantCulture, handler: $"schema-{version}.json");
            File.Copy(sourceFileName: _path, destFileName: Path.ChangeExtension(path: _path, extension: kept),
                    overwrite: true);
        }
    }

    private static SoundVolumes Volumes(JsonElement sound, SoundVolumes defaults)
    {
        if (sound.ValueKind is not JsonValueKind.Object)
        {
            return defaults;
        }

        return new SoundVolumes(
                master: Percent(sound: sound, name: "masterPercent", fallback: defaults.Master),
                effects: Percent(sound: sound, name: "effectsPercent", fallback: defaults.Effects),
                ambience: Percent(sound: sound, name: "ambiencePercent", fallback: defaults.Ambience),
                music: Percent(sound: sound, name: "musicPercent", fallback: defaults.Music),
                muted: sound.TryGetProperty(propertyName: "muted", value: out JsonElement muted)
                        ? muted.ValueKind is JsonValueKind.True : defaults.Muted);
    }

    private static int Percent(JsonElement sound, string name, int fallback)
    {
        bool valid = sound.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out int percent)
                && percent is >= SoundVolumes.Minimum and <= SoundVolumes.Maximum;
        return valid ? SoundVolumes.Nearest(percent: value.GetInt32()) : fallback;
    }
}
