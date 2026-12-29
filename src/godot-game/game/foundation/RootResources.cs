using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Reads the packaged resources a run needs from the native resource tree.</summary>
internal static class RootResources
{
    /// <summary>
    /// Reads each file once. A file that cannot be opened or that ends early gives null, an empty one an empty array,
    /// and one above the limit an array with one byte more than the limit, without a read. The core names the reason.
    /// </summary>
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
                resources.Add(key: path, value: file is null ? null : length is 0 ? [] : new byte[limit + 1]);
                continue;
            }

            int expected = checked((int)length);
            byte[] bytes = file.GetBuffer(length: expected);
            resources.Add(key: path, value: bytes.Length == expected
                    && file.GetError() is Error.Ok or Error.FileEof ? bytes : null);
        }

        return resources;
    }

    /// <summary>
    /// Reads the present session file of this computer. A missing or wrong file is refused with its name and field.
    /// </summary>
    internal static SessionSettings Session(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return SessionSettings.Parse(json: Godot.FileAccess.GetFileAsBytes(path: "res://" + RunDocuments.SessionPath));
    }

    /// <summary>
    /// Reads the files of a new run and checks them. What a screen shows and what a run opens with is one such set.
    /// </summary>
    internal static SetupFiles Files(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Dictionary<string, byte[]?> resources = Load(gateway: gateway);
        return SetupFiles.Of(read: (path, _) => resources.GetValueOrDefault(key: path));
    }
}
