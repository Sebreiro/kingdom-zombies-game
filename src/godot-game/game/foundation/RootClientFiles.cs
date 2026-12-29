using System.IO;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>
/// Reads the packaged files of this computer: the shipped buttons and the settings of the view and the sounds. A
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

    private static byte[] Bytes(string path, string code, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        byte[] bytes = Godot.FileAccess.GetFileAsBytes(path: "res://" + path);
        return bytes.Length > 0 ? bytes : throw new InvalidDataException(message: code + " " + path);
    }
}
