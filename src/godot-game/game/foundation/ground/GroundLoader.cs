using System.IO;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Ground;

/// <summary>Reads the packaged ground of the map on the main thread.</summary>
internal static class GroundLoader
{
    internal static GroundMap Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + GroundReader.DocumentPath,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > GroundReader.MaximumBytes)
        {
            throw new InvalidDataException(message: "WORLD_GROUND_RESOURCE_SIZE " + GroundReader.DocumentPath);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        return (ulong)bytes.Length == length && file.GetError() is Error.Ok or Error.FileEof
                ? GroundReader.Parse(bytes: bytes)
                : throw new InvalidDataException(message: "WORLD_GROUND_RESOURCE_READ " + GroundReader.DocumentPath);
    }
}
