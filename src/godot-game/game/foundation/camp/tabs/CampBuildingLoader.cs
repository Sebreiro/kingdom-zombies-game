using System.IO;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>Reads the packaged buildings.json on the main thread and parses it into the building facts.</summary>
internal static class CampBuildingLoader
{
    internal static CampBuildingFacts Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + CampBuildingFacts.Path,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > CampBuildingFacts.MaximumBytes)
        {
            throw new InvalidDataException(message: CampBuildingFacts.Code + " size " + CampBuildingFacts.Path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length || file.GetError() is not (Error.Ok or Error.FileEof))
        {
            throw new InvalidDataException(message: CampBuildingFacts.Code + " read " + CampBuildingFacts.Path);
        }

        return CampBuildingFacts.Parse(document: bytes);
    }
}
