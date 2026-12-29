using System;
using System.Text.Json;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The settings of the view and the sounds from <c>presentation.json</c>. They belong to this computer and never change
/// a run.
/// </summary>
internal sealed record PresentationSettings
{
    internal const string Path = "content/config/presentation.json";
    internal const string Code = "PRESENTATION";

    /// <summary>
    /// Gets the settings in use: the shipped ones until the start of the program gives those of the packaged file.
    /// </summary>
    internal static PresentationSettings Current { get; private set; } =
            Read(presentation: ShippedFile.Read(path: Path));

    /// <summary>Gets how many world units the screen shows from left to right.</summary>
    internal required double HorizontalUnits { get; init; }

    /// <summary>Gets the time in which the view covers about two thirds of the way to the survivor.</summary>
    internal required double SmoothingSeconds { get; init; }

    /// <summary>Gets how many sounds of the game play at once.</summary>
    internal required int SoundLimit { get; init; }

    /// <summary>Gets how many times one sound plays at once.</summary>
    internal required int EffectLimit { get; init; }

    /// <summary>Takes the settings of the packaged file. Only the start of the program calls this, and once.</summary>
    internal static void Use(PresentationSettings settings)
    {
        Current = settings;
    }

    /// <summary>Reads the file. A missing or wrong value throws with the file and the field.</summary>
    internal static PresentationSettings Read(ReadOnlySpan<byte> presentation)
    {
        var fields = new ClientFields(code: Code, path: Path);
        return fields.Read(bytes: presentation, id: "DT-17", read: root =>
        {
            JsonElement camera = fields.Member(parent: root, name: "camera", field: "camera",
                    kind: JsonValueKind.Object);
            JsonElement audio = fields.Member(parent: root, name: "audio", field: "audio",
                    kind: JsonValueKind.Object);
            var settings = new PresentationSettings
            {
                HorizontalUnits = fields.Number(parent: camera, name: "horizontalUnits",
                        field: "camera.horizontalUnits", minimum: 20, maximum: 80),
                SmoothingSeconds = fields.Number(parent: camera, name: "smoothingSeconds",
                        field: "camera.smoothingSeconds", minimum: 0.01, maximum: 2),
                SoundLimit = fields.Whole(parent: audio, name: "gameplayConcurrentLimit",
                        field: "audio.gameplayConcurrentLimit", minimum: 1, maximum: 64),
                EffectLimit = fields.Whole(parent: audio, name: "repeatedEffectLimit",
                        field: "audio.repeatedEffectLimit", minimum: 1, maximum: 16),
            };
            return settings.EffectLimit <= settings.SoundLimit ? settings
                    : throw fields.Refuse(field: "audio.repeatedEffectLimit",
                            reason: "must not be above audio.gameplayConcurrentLimit");
        });
    }
}
