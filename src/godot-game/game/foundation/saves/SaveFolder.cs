using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// Knows the names in the folder of the saves: a folder for each run, and in it a file for each save. Only folders and
/// files with exactly these names are seen, and no link is followed. A path comes from an ID, a number and a kind that
/// were checked, never from a text of a player.
/// </summary>
internal sealed class SaveFolder
{
    internal SaveFolder(string directory)
    {
        _root = Path.GetFullPath(path: directory);
    }

    /// <summary>Gets whether something else stands where the folder should be: a file or a link.</summary>
    internal bool IsBlocked => File.Exists(path: _root) || IsLink(place: new DirectoryInfo(path: _root));

    /// <summary>
    /// Gets the path of a save, or null when the ID, the number or the kind is none that the game uses.
    /// </summary>
    internal string? PathOf(string runId, long sequence, SaveKind kind)
    {
        return IsRunId(text: runId) && sequence is >= 1 and <= MaximumSequence && Enum.IsDefined(value: kind)
                ? Path.Combine(path1: _root, path2: runId, path3: FileName(sequence: sequence, kind: kind)) : null;
    }

    /// <summary>Gets whether a link leads to the run. Nothing is read, written or deleted through one.</summary>
    internal bool IsLinked(string runId)
    {
        return IsLink(place: new DirectoryInfo(path: _root)) || IsLink(place: RunFolder(runId: runId));
    }

    /// <summary>Gets the IDs of the runs that have a folder.</summary>
    internal ImmutableArray<string> Runs()
    {
        var root = new DirectoryInfo(path: _root);
        return root.Exists ? [.. root.EnumerateDirectories().Where(predicate: folder => IsRunId(text: folder.Name)
                && !IsLink(place: folder)).Select(selector: folder => folder.Name)] : [];
    }

    /// <summary>
    /// Gets the saves of a run by the names of their files. With <paramref name="all"/> a folder and a link count too,
    /// because their number is taken.
    /// </summary>
    internal ImmutableArray<(long sequence, SaveKind kind)> Names(string runId, bool all = false)
    {
        DirectoryInfo folder = RunFolder(runId: runId);
        return folder.Exists && !IsLinked(runId: runId) ? [.. folder.EnumerateFileSystemInfos().Where(
                predicate: place => all || (place is FileInfo && !IsLink(place: place))).Select(
                        selector: place => Parse(name: place.Name)).OfType<(long, SaveKind)>()] : [];
    }

    /// <summary>
    /// Gets the number of the next save of a run: the one after the highest taken number that has a free one after it.
    /// That is one more than the highest number, except when a person has put a file with the last number of all there.
    /// Null means that every number is taken.
    /// </summary>
    internal long? NextSequence(string runId)
    {
        HashSet<long> taken = [0, .. Names(runId: runId, all: true).Select(selector: name => name.sequence)];
        return taken.Select(selector: number => number + 1).Where(predicate: number => number <= MaximumSequence
                && !taken.Contains(item: number)).Select(selector: number => (long?)number).Max();
    }

    /// <summary>
    /// Removes the temporary files that stopped saves of a run have left. One that cannot be removed waits for the next
    /// save, and so does one that <paramref name="isYoung"/> names, because another game may be writing it.
    /// </summary>
    internal void RemoveLeftovers(string runId, Func<string, bool>? isYoung = null)
    {
        foreach (string path in Leftovers(runId: runId).Where(predicate: path => isYoung?.Invoke(arg: path) != true))
        {
            _ = Remove(path: path);
        }
    }

    /// <summary>
    /// Removes the old temporary files of each run, and the folder of a run whose first save stopped in the middle. No
    /// list shows such a run, so nobody else can remove it.
    /// </summary>
    internal void RemoveForgotten(Func<string, bool> isYoung)
    {
        try
        {
            foreach (string runId in Runs())
            {
                string[] leftovers = Leftovers(runId: runId);
                if (leftovers.Length > 0 && !leftovers.Any(predicate: isYoung))
                {
                    RemoveEmpty(runId: runId);
                }

                RemoveLeftovers(runId: runId, isYoung: isYoung);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return;
        }
    }

    /// <summary>Removes the folder of a run without a save. A file of somebody else keeps it.</summary>
    internal void RemoveEmpty(string runId)
    {
        try
        {
            DirectoryInfo folder = RunFolder(runId: runId);
            if (folder.Exists && Names(runId: runId, all: true).IsEmpty)
            {
                RemoveLeftovers(runId: runId);
                if (!folder.EnumerateFileSystemInfos().Any())
                {
                    folder.Delete();
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return;
        }
    }

    /// <summary>
    /// Reads a file. It stops one byte above the largest size of a save, so the check of the content refuses a file
    /// that is larger, and the memory never holds it whole.
    /// </summary>
    internal static byte[] Load(string path)
    {
        using var stream = new FileStream(path: path, mode: FileMode.Open, access: FileAccess.Read,
                share: FileShare.Read | FileShare.Delete);
        byte[] bytes = new byte[Math.Min(val1: stream.Length, val2: SaveContainer.MaximumFileBytes + 1L)];
        int count = stream.ReadAtLeast(buffer: bytes, minimumBytes: bytes.Length, throwOnEndOfStream: false);
        return count == bytes.Length ? bytes : bytes[..count];
    }

    /// <summary>Deletes a file, and gives why it stays, or null when it is gone.</summary>
    internal static string? Remove(string path)
    {
        try
        {
            File.Delete(path: path);
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return error.Message;
        }
    }

    /// <summary>
    /// Gets whether a link stands at a place. A file does not exist for the system where a folder or a link to one
    /// stands, and the other way round, so the place is asked as both.
    /// </summary>
    internal static bool IsLink(FileSystemInfo place)
    {
        return new FileSystemInfo[] { new FileInfo(fileName: place.FullName), new DirectoryInfo(path: place.FullName) }
                .Any(predicate: kind => kind.Exists && kind.Attributes.HasFlag(flag: FileAttributes.ReparsePoint));
    }

    private const string Ending = ".kzsave";
    private const string LeftoverEnding = ".tmp";
    private const int IdLength = 32;
    private const int SequenceDigits = 8;
    private const long MaximumSequence = 99_999_999;
    private static readonly string[] _kinds = ["manual", "dawn", "exit"];
    private readonly string _root;

    private static bool IsRunId(string text)
    {
        return text.Length == IdLength && text.All(predicate: char.IsAsciiHexDigitLower);
    }

    private static string FileName(long sequence, SaveKind kind)
    {
        return string.Create(provider: CultureInfo.InvariantCulture,
                handler: $"{sequence:D8}-{_kinds[(int)kind]}{Ending}");
    }

    /// <summary>Gets the number and the kind of a file name, or null when it is not exactly of this form.</summary>
    private static (long sequence, SaveKind kind)? Parse(string name)
    {
        if (name.Length <= SequenceDigits + Ending.Length || !long.TryParse(s: name.AsSpan(start: 0,
                length: SequenceDigits), style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                result: out long sequence) || sequence == 0)
        {
            return null;
        }

        int kind = Array.IndexOf(array: _kinds, value: name[(SequenceDigits + 1)..^Ending.Length]);
        return kind >= 0 && StringComparer.Ordinal.Equals(x: name, y: FileName(sequence: sequence,
                kind: (SaveKind)kind)) ? (sequence, (SaveKind)kind) : null;
    }

    /// <summary>
    /// Says whether a name is the one that <see cref="LocalFile"/> gives to the temporary file of a save: the name of
    /// the save, a full stop, 32 digits, and the ending.
    /// </summary>
    private static bool IsLeftover(string name)
    {
        string[] parts = name.Split(separator: '.');
        return parts.Length == 3 && StringComparer.Ordinal.Equals(x: "." + parts[2], y: LeftoverEnding)
                && IsRunId(text: parts[1]) && Parse(name: parts[0] + Ending) is not null;
    }

    private string[] Leftovers(string runId)
    {
        DirectoryInfo folder = RunFolder(runId: runId);
        return folder.Exists ? [.. folder.EnumerateFiles().Where(predicate: file => IsLeftover(name: file.Name))
                .Select(selector: file => file.FullName)] : [];
    }

    private DirectoryInfo RunFolder(string runId)
    {
        return new DirectoryInfo(path: Path.Combine(path1: _root, path2: runId));
    }
}
