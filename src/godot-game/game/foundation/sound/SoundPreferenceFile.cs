using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound;

/// <summary>
/// Keeps the volumes of this computer in <c>preferences.json</c> beside the local profiles. The file is never sent to
/// a host and is not part of a save. Reading never fails: a missing, oversized, corrupt or newer file gives the
/// shipped defaults, and a single missing or invalid value gives its own default.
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
            var file = new FileInfo(fileName: _path);
            if (!file.Exists || file.Length > MaximumBytes)
            {
                return defaults;
            }

            using var document = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: _path),
                    options: new JsonDocumentOptions { MaxDepth = 8 });
            JsonElement root = document.RootElement;
            return root.GetProperty(propertyName: "schema").GetInt32() == Schema
                    ? Volumes(sound: root.GetProperty(propertyName: "sound"), defaults: defaults) : defaults;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return defaults;
        }
    }

    /// <summary>Replaces the whole file at once. Returns false when the computer refuses it.</summary>
    internal bool Write(SoundVolumes volumes)
    {
        try
        {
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
