using System;
using System.IO;
using System.Threading;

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

    /// <summary>
    /// Works with a new file, and tries again for about a second while another program holds it. On Windows a virus
    /// scanner opens each new file for a moment. Only a worker may call this, because it waits.
    /// </summary>
    internal static T Patiently<T>(Func<T> act)
    {
        using var pause = new ManualResetEventSlim();
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return act();
            }
            catch (Exception error) when (attempt < Attempts && IsHeld(error: error))
            {
                _ = pause.Wait(millisecondsTimeout: PauseMilliseconds);
            }
        }
    }

    /// <summary>
    /// Waits until a file that has just got its name is safe on the disk with this name. A move alone does not wait for
    /// the disk. Only a worker may call this.
    /// </summary>
    internal static void Settle(string path)
    {
        using FileStream stream = Patiently(act: () => new FileStream(path: path, mode: FileMode.Open,
                access: FileAccess.Write, share: FileShare.Read | FileShare.Delete));
        stream.Flush(flushToDisk: true);
    }

    /// <summary>
    /// Gives a finished file its name in one step. It never replaces a file. Outside of Windows a move without the
    /// right to replace can become a copy, and a game that stops in it would leave half a file. So the target is looked
    /// at first, and then the file is renamed.
    /// </summary>
    internal static void Move(string temporary, string target)
    {
        if (!OperatingSystem.IsWindows() && Path.Exists(path: target))
        {
            throw new IOException(message: "LOCAL_FILE_EXISTS");
        }

        File.Move(sourceFileName: temporary, destFileName: target, overwrite: !OperatingSystem.IsWindows());
    }

    private const int Attempts = 10;
    private const int PauseMilliseconds = 100;

    private static bool IsHeld(Exception error)
    {
        return OperatingSystem.IsWindows() && (error is UnauthorizedAccessException
                || unchecked((uint)error.HResult) is 0x80070020 or 0x80070021);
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
