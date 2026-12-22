using System;
using System.IO;

namespace KingdomZombies.Foundation;

/// <summary>Replaces one small local file at once, so a reader never sees half of it.</summary>
internal static class LocalFile
{
    /// <summary>
    /// Writes the bytes to a new temporary file in the same folder, flushes it to the disk and moves it over the
    /// target. A failed write removes the temporary file again; only a game or computer that stops in the middle
    /// leaves one behind. Nothing ever reads it, and the target is whole either way.
    /// </summary>
    internal static void Replace(string path, byte[] bytes, Action<string, string>? publish = null)
    {
        string directory = Path.GetDirectoryName(path: path) ?? throw new IOException(message: "LOCAL_FILE_FOLDER");
        Directory.CreateDirectory(path: directory);
        string temporary = Path.Combine(path1: directory, path2: Path.GetFileNameWithoutExtension(path: path) + "."
                + Guid.NewGuid().ToString(format: "N") + ".tmp");
        try
        {
            using (var stream = new FileStream(path: temporary, mode: FileMode.CreateNew, access: FileAccess.Write,
                    share: FileShare.None))
            {
                stream.Write(buffer: bytes);
                stream.Flush(flushToDisk: true);
            }

            (publish ?? Publish)(arg1: temporary, arg2: path);
        }
        finally
        {
            File.Delete(path: temporary);
        }
    }

    private static void Publish(string temporary, string destination)
    {
        if (File.Exists(path: destination))
        {
            File.Replace(sourceFileName: temporary, destinationFileName: destination, destinationBackupFileName: null);
        }
        else
        {
            File.Move(sourceFileName: temporary, destFileName: destination);
        }
    }
}
