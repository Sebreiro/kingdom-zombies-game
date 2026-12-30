using System;
using System.Text.Json;

namespace KingdomZombies.Foundation.Menu;

/// <summary>What the hits of a fight show to the player of this profile.</summary>
internal sealed record PictureSwitches
{
    /// <summary>The packaged preferences that hold the shipped defaults.</summary>
    internal const string DefaultsPath = "content/config/local-preferences.json";

    internal const string Code = "PICTURE_DEFAULTS";

    internal PictureSwitches(bool blood, bool shock)
    {
        Blood = blood;
        Shock = shock;
    }

    /// <summary>Gets whether blood shows.</summary>
    internal bool Blood { get; init; }

    /// <summary>Gets whether a strong hit holds its bodies for a moment and kicks the camera.</summary>
    internal bool Shock { get; init; }

    /// <summary>Gets the switches with the one of an entry of the page turned over.</summary>
    internal PictureSwitches Turned(RunMenuEntry entry)
    {
        return entry is RunMenuEntry.Blood ? this with { Blood = !Blood } : this with { Shock = !Shock };
    }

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
    /// throws with the file and the field, because section 12.3 forbids a silent replacement.
    /// </summary>
    internal static PictureSwitches ReadDefaults(ReadOnlySpan<byte> preferences)
    {
        var fields = new ClientFields(code: Code, path: DefaultsPath);
        return fields.Read(bytes: preferences, id: "DT-25", read: root =>
        {
            JsonElement picture = fields.Member(parent: root, name: "picture", field: "picture",
                    kind: JsonValueKind.Object);
            return new PictureSwitches(blood: fields.Flag(parent: picture, name: "blood", field: "picture.blood"),
                    shock: fields.Flag(parent: picture, name: "hitPauseAndCameraKick",
                            field: "picture.hitPauseAndCameraKick"));
        });
    }
}
