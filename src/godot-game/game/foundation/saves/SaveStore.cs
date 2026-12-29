using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// Keeps the saves of all runs in one folder: a folder for each run, and in it a file for each save. The name of a run
/// is never part of a path. Every method may take long, so only a worker calls it, and only one at a time.
/// </summary>
internal sealed class SaveStore
{
    internal SaveStore(string directory, Action<string, string>? publish = null)
    {
        _root = Path.GetFullPath(path: directory);
        _publish = publish ?? Move;
    }

    /// <summary>
    /// Writes a run as a new file with the next number of its run. The file is read back from the disk with the check
    /// of a load before it gets its name.
    /// </summary>
    internal SaveEntry Write(SaveHeader header, SavedRun run)
    {
        long sequence = Names(runId: header.RunId).Select(selector: name => name.sequence).DefaultIfEmpty().Max() + 1;
        byte[] bytes = SaveContainer.Write(header: header with { Sequence = sequence }, run: run);
        LocalFile.Replace(path: PathOf(runId: header.RunId, sequence: sequence, kind: header.Kind), bytes: bytes,
                publish: (temporary, target) =>
                {
                    _ = SaveContainer.Read(file: File.ReadAllBytes(path: temporary));
                    _publish(arg1: temporary, arg2: target);
                });
        return Entry(runId: header.RunId, sequence: sequence, kind: header.Kind, file: bytes);
    }

    /// <summary>Gets every run and every save of the folder. Each file is read and checked whole.</summary>
    internal RunListing List()
    {
        ImmutableArray<RunEntry> runs = Directory.Exists(path: _root) ? [.. new DirectoryInfo(path: _root)
                .EnumerateDirectories().Select(selector: folder => Run(runId: folder.Name))] : [];
        return new RunListing { Runs = runs, Reason = SaveReason.None };
    }

    /// <summary>Reads the run of a save with every check of a load.</summary>
    internal SavedRun Read(SaveEntry entry)
    {
        return SaveContainer.Read(file: File.ReadAllBytes(path: PathOf(runId: entry.RunId, sequence: entry.Sequence,
                kind: entry.Kind)));
    }

    private const string Ending = ".kzsave";
    private static readonly string[] _kinds = ["manual", "dawn", "exit"];
    private readonly string _root;
    private readonly Action<string, string> _publish;

    /// <summary>Gives the finished file its name. It never replaces a file.</summary>
    private static void Move(string temporary, string target)
    {
        File.Move(sourceFileName: temporary, destFileName: target);
    }

    private static SaveEntry Entry(string runId, long sequence, SaveKind kind, byte[] file)
    {
        (SaveHeader? header, SaveReason reason) = SaveContainer.Check(file: file);
        return new SaveEntry
        {
            RunId = runId,
            Sequence = sequence,
            Kind = kind,
            Header = header,
            Reason = reason,
            SavedAt = header?.SavedAt ?? 0,
        };
    }

    private RunEntry Run(string runId)
    {
        ImmutableArray<SaveEntry> saves = [.. Names(runId: runId).Select(selector: name => Entry(runId: runId,
                sequence: name.sequence, kind: name.kind, file: File.ReadAllBytes(path: PathOf(runId: runId,
                        sequence: name.sequence, kind: name.kind)))).OrderByDescending(
                                keySelector: save => save.SavedAt).ThenByDescending(
                                        keySelector: save => save.Sequence)];
        return new RunEntry { RunId = runId, Name = saves[0].Header?.RunName, Saves = saves };
    }

    private string PathOf(string runId, long sequence, SaveKind kind)
    {
        return Path.Combine(path1: _root, path2: runId, path3: string.Create(provider: CultureInfo.InvariantCulture,
                handler: $"{sequence:D8}-{_kinds[(int)kind]}{Ending}"));
    }

    private IEnumerable<(long sequence, SaveKind kind)> Names(string runId)
    {
        var folder = new DirectoryInfo(path: Path.Combine(path1: _root, path2: runId));
        return folder.Exists ? folder.EnumerateFiles(searchPattern: "*" + Ending).Select(selector: file => (
                long.Parse(s: file.Name[..8], provider: CultureInfo.InvariantCulture),
                (SaveKind)Array.IndexOf(array: _kinds, value: file.Name[9..^Ending.Length]))) : [];
    }
}
