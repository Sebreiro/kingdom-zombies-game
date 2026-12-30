using System;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound;

/// <summary>
/// Keeps the volumes of a local profile in <c>preferences.json</c> in its folder. A missing, oversized, corrupt or
/// newer file gives the shipped defaults, and a single missing or invalid value gives its own default.
/// </summary>
internal sealed class SoundPreferenceFile
{
    internal const string FileName = "preferences.json";
    internal const int Schema = 1;
    internal const int MaximumBytes = LocalSettingsFile.MaximumBytes;

    /// <summary><paramref name="shared"/> is the folder of the file that all profiles shared before.</summary>
    internal SoundPreferenceFile(string directory, Action<string, string>? publish = null, string? shared = null)
    {
        _file = new LocalSettingsFile(directory: directory, name: FileName, schema: Schema, publish: publish,
                shared: shared);
    }

    internal SoundVolumes Read(SoundVolumes defaults)
    {
        return _file.Read(section: "sound", read: sound => Volumes(sound: sound, defaults: defaults),
                fallback: defaults);
    }

    /// <summary>
    /// Replaces the whole file at once and keeps a copy of a newer game's one. Returns false when the computer refuses
    /// either; the file then stays as it was.
    /// </summary>
    internal bool Write(SoundVolumes volumes)
    {
        return _file.Write(content: new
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
        });
    }

    private readonly LocalSettingsFile _file;

    private static SoundVolumes Volumes(JsonElement sound, SoundVolumes defaults)
    {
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
