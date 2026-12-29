using System;
using System.IO;

namespace KingdomZombies.Foundation;

/// <summary>Replaces one small local file at once, so a reader never sees half of it.</summary>
internal static class LocalFile
{
    /// <summary>The name of the stop after the first half of the bytes.</summary>
    internal const string Half = "half";

    /// <summary>The name of the stop before the finished file moves.</summary>
    internal const string Whole = "whole";

    /// <summary>
    /// Writes the bytes to a new temporary file in the same folder, flushes it to the disk and moves it over the
    /// target. A failed write removes the temporary file again; only a game or computer that stops in the middle
    /// leaves one behind. Nothing ever reads it, and the target is whole either way. When <paramref name="hold"/> is
    /// given, it is called at two stops: at <see cref="Half"/> after the first half of the bytes is on the disk, and at
    /// <see cref="Whole"/> after the last flush, when the file is closed and has not moved yet.
    /// </summary>
    internal static void Replace(string path, byte[] bytes, Action<string, string>? publish = null,
            Action<string>? hold = null)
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
                int half = hold is null ? 0 : bytes.Length / 2;
                if (hold is not null)
                {
                    stream.Write(buffer: bytes.AsSpan(start: 0, length: half));
                    stream.Flush(flushToDisk: true);
                    hold(obj: Half);
                }

                stream.Write(buffer: bytes.AsSpan(start: half));
                stream.Flush(flushToDisk: true);
            }

            hold?.Invoke(obj: Whole);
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
