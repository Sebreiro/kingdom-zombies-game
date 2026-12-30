using System;
using System.Text.Json;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Keeps the picture switches of this computer in <c>picture.json</c> beside the volumes and the buttons. A missing,
/// oversized, corrupt or newer file gives the shipped defaults, and a missing or invalid switch gives its own default.
/// </summary>
internal sealed class PicturePreferenceFile
{
    internal const string FileName = "picture.json";
    internal const int Schema = 1;

    internal PicturePreferenceFile(string directory, Action<string, string>? publish = null)
    {
        _file = new LocalSettingsFile(directory: directory, name: FileName, schema: Schema, publish: publish);
    }

    internal PictureSwitches Read(PictureSwitches defaults)
    {
        return _file.Read(section: "picture", read: picture => new PictureSwitches(
                blood: Switch(picture: picture, name: "blood", fallback: defaults.Blood),
                shock: Switch(picture: picture, name: "hitPauseAndCameraKick", fallback: defaults.Shock)),
                fallback: defaults);
    }

    /// <summary>Replaces the file. Returns false when the computer refuses it; the file then stays as it was.</summary>
    internal bool Write(PictureSwitches switches)
    {
        return _file.Write(content: new
        {
            schema = Schema,
            picture = new { blood = switches.Blood, hitPauseAndCameraKick = switches.Shock },
        });
    }

    private readonly LocalSettingsFile _file;

    private static bool Switch(JsonElement picture, string name, bool fallback)
    {
        return picture.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : fallback;
    }
}
