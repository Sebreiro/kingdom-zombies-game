using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Reads the packaged resources a run needs from the native resource tree.</summary>
internal static class RootResources
{
    internal static Dictionary<string, byte[]?> Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var resources = new Dictionary<string, byte[]?>(comparer: StringComparer.Ordinal);
        (ImmutableArray<string> paths, int limit) = FoundationSession.RequiredRunResources;
        foreach (string path in paths)
        {
            using var file = Godot.FileAccess.Open(path: "res://" + path,
                    flags: Godot.FileAccess.ModeFlags.Read);
            ulong length = file?.GetLength() ?? 0;
            if (file is null || length is 0 || length > (ulong)limit)
            {
                continue;
            }

            int expected = checked((int)length);
            byte[] bytes = file.GetBuffer(length: expected);
            resources.Add(key: path, value: bytes.Length == expected
                    && file.GetError() is Error.Ok or Error.FileEof ? bytes : null);
        }

        return resources;
    }
}
