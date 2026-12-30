using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Menu;

/// <summary>What the hits of a fight show on this computer.</summary>
internal sealed record PictureSwitches
{
    /// <summary>The packaged preferences that hold the shipped defaults.</summary>
    internal const string DefaultsPath = "content/config/local-preferences.json";

    internal PictureSwitches(bool blood, bool shock)
    {
        Blood = blood;
        Shock = shock;
    }

    /// <summary>Gets whether blood shows.</summary>
    internal bool Blood { get; init; }

    /// <summary>Gets whether a strong hit holds its bodies for a moment and kicks the camera.</summary>
    internal bool Shock { get; init; }

    /// <summary>Gets the state of the switch of a menu entry, or null for every other entry.</summary>
    internal bool? Of(RunMenuEntry entry)
    {
        return entry switch
        {
            RunMenuEntry.Blood => Blood,
            RunMenuEntry.Shock => Shock,
            _ => null,
        };
    }

    /// <summary>
    /// Reads the shipped defaults from the packaged preferences. A missing or invalid value is a broken game file and
    /// throws, because section 12.3 forbids a silent replacement.
    /// </summary>
    internal static PictureSwitches ReadDefaults(ReadOnlySpan<byte> preferences)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8Json: preferences.ToArray(),
                    options: new JsonDocumentOptions { MaxDepth = 32 });
            JsonElement picture = document.RootElement.GetProperty(propertyName: "picture");
            return new PictureSwitches(blood: picture.GetProperty(propertyName: "blood").GetBoolean(),
                    shock: picture.GetProperty(propertyName: "hitPauseAndCameraKick").GetBoolean());
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException(message: "PICTURE_DEFAULTS " + DefaultsPath + " " + error.Message,
                    innerException: error);
        }
    }
}
