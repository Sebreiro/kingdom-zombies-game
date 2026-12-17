using System.IO;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Reads the packaged TXT-01 catalog on the main thread and parses it into the camp copy.</summary>
internal static class CampCopyLoader
{
    internal static FoundationCampCopy Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + FoundationCampCopy.CatalogPath,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > FoundationCampCopy.MaximumBytes)
        {
            throw new InvalidDataException(message: "CAMP_COPY_RESOURCE_SIZE " + FoundationCampCopy.CatalogPath);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw new InvalidDataException(message: "CAMP_COPY_RESOURCE_READ " + FoundationCampCopy.CatalogPath);
        }

        return FoundationCampCopy.Parse(catalog: bytes, catalogId: "TXT-01");
    }
}
