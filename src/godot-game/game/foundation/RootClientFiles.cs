using System.IO;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>
/// Reads the packaged files of this computer: the shipped buttons and the settings of the view, the sounds and the
/// effects of a fight. A
/// missing or wrong file stops the start with its field, because section 12.3 forbids a silent replacement.
/// </summary>
internal static class RootClientFiles
{
    internal static ControlBindings Buttons(MainThreadGateway gateway)
    {
        return ControlDefaults.Read(preferences: Bytes(path: ControlDefaults.Path, code: ControlDefaults.Code,
                gateway: gateway));
    }

    internal static PresentationSettings Presentation(MainThreadGateway gateway)
    {
        return PresentationSettings.Read(presentation: Bytes(path: PresentationSettings.Path,
                code: PresentationSettings.Code, gateway: gateway));
    }

    internal static PictureSwitches Picture(MainThreadGateway gateway)
    {
        return PictureSwitches.ReadDefaults(preferences: Bytes(path: PictureSwitches.DefaultsPath,
                code: PictureSwitches.Code, gateway: gateway));
    }

    internal static FightNumbers Fight(MainThreadGateway gateway)
    {
        return FightNumbersReader.Read(presentation: Bytes(path: FightNumbersReader.DocumentPath,
                code: PresentationSettings.Code, gateway: gateway));
    }

    /// <summary>
    /// Reads a small file of the game. One that is missing, empty or larger than a rule file may be is refused, and a
    /// larger one is not read.
    /// </summary>
    internal static byte[] Bytes(string path, string code, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return RootResources.Packaged(path: path, limit: RunDocuments.MaximumDocumentBytes)
                is { Length: > 0 and <= RunDocuments.MaximumDocumentBytes } bytes ? bytes
                : throw new InvalidDataException(message: code + " " + path);
    }
}
