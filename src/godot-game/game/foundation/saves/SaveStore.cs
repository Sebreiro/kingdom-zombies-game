using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// Writes, lists, reads and deletes the saves of all runs in one folder. No fault of a save takes an older one away.
/// Every method may take long, so only a worker calls it, and only one at a time.
/// </summary>
internal sealed class SaveStore
{
    /// <summary>
    /// Uses this folder, which need not be there yet. <paramref name="publish"/> gives a finished file its name,
    /// <paramref name="hold"/> is called at the two stops of <see cref="LocalFile.Replace"/>, and
    /// <paramref name="modified"/> gives the time of the last change of a file in Unix seconds.
    /// </summary>
    internal SaveStore(string directory, Action<string, string>? publish = null, Action<string>? hold = null,
            Func<string, long>? modified = null)
    {
        _folder = new SaveFolder(directory: directory);
        _publish = publish ?? LocalFile.Move;
        _hold = hold;
        _modified = modified;
    }

    /// <summary>
    /// Gets why old files could not be removed after the last dawn or exit save, or null. The save itself is good. The
    /// text stays until such a save has removed everything that is too much. It also names a new file whose name is not
    /// yet safe on the disk; then nothing older goes.
    /// </summary>
    internal string? RetentionFault { get; private set; }

    /// <summary>
    /// Writes a run as a new file with the next number of its run. The file is read back from the disk with the check
    /// of a load, then it gets its name, and only then older files go. Every fault before that is a
    /// <see cref="SaveException"/>, and all older files are as they were.
    /// </summary>
    internal SaveEntry Write(SaveHeader header, SavedRun run)
    {
        string runId = header.RunId;
        if (_folder.PathOf(runId: runId, sequence: 1, kind: header.Kind) is null)
        {
            throw Refusal(problem: BadPath, reason: SaveReason.Write);
        }

        if (_folder.IsLinked(runId: runId))
        {
            throw Refusal(problem: "SAVE_LINK", reason: SaveReason.Access);
        }

        try
        {
            long sequence = _folder.NextSequence(runId: runId)
                    ?? throw Refusal(problem: BadPath, reason: SaveReason.Write);
            byte[] bytes = SaveContainer.Write(header: header with { Sequence = sequence }, run: run);
            string path = _folder.PathOf(runId: runId, sequence: sequence, kind: header.Kind)
                    ?? throw Refusal(problem: BadPath, reason: SaveReason.Write);
            _folder.RemoveLeftovers(runId: runId, isYoung: IsYoung);
            LocalFile.Replace(path: path, bytes: bytes, publish: (temporary, target) =>
            {
                RequireGood(temporary: temporary);
                _ = LocalFile.Patiently(act: () =>
                {
                    _publish(arg1: temporary, arg2: target);
                    return true;
                });
            }, hold: _hold);
            SaveEntry written = Judged(runId: runId, name: (sequence, header.Kind), path: path, file: bytes);
            Retain(written: written, path: path, autosaves: run.Documents.Session.AutosavesPerRun);
            _folder.RemoveForgotten(isYoung: IsYoung);
            return written;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw Refusal(error: error, reason: ReasonOf(error: error, reading: false));
        }

        bool IsYoung(string leftover)
        {
            return _modified is not null && Math.Abs(value: header.SavedAt - _modified(arg: leftover)) < YoungSeconds;
        }
    }

    /// <summary>
    /// Gets every run and every save of the folder. Each file is read and checked whole, one after the other. A folder
    /// that cannot be opened gives a reason beside the runs that could be read. It never throws and deletes nothing.
    /// </summary>
    internal RunListing List()
    {
        var runs = new List<RunEntry>();
        SaveReason reason = _folder.IsBlocked ? SaveReason.Read : SaveReason.None;
        try
        {
            foreach (string runId in reason is SaveReason.None ? _folder.Runs() : [])
            {
                RunEntry? run = Run(runId: runId, readable: out bool readable);
                reason = readable ? reason : SaveReason.Read;
                if (run is not null)
                {
                    runs.Add(item: run);
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            reason = SaveReason.Read;
        }

        return new RunListing
        {
            Runs = [.. runs.OrderByDescending(keySelector: run => run.Saves[0].SavedAt).ThenBy(
                    keySelector: run => run.RunId, comparer: StringComparer.Ordinal)],
            Reason = reason,
        };
    }

    /// <summary>
    /// Reads the run of a save with every check of a load. A save that is wrong, gone or in the wrong place is refused
    /// with a <see cref="SaveException"/>, and its file stays as it is.
    /// </summary>
    internal SavedRun Read(SaveEntry entry)
    {
        string path = Known(entry: entry) ?? throw Refusal(problem: BadPath, reason: SaveReason.Read);
        byte[] file;
        try
        {
            file = SaveFolder.Load(path: path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw Refusal(error: error, reason: ReasonOf(error: error, reading: true));
        }

        return SaveContainer.Check(file: file) is { header: { } header, reason: SaveReason.None }
                && !IsAtHome(header: header, runId: entry.RunId, name: (entry.Sequence, entry.Kind))
                ? throw Refusal(problem: "SAVE_PLACE", reason: SaveReason.Changed) : SaveContainer.Read(file: file);
    }

    /// <summary>
    /// Deletes one save. A save whose file is already gone gives no error. With the last save of a run its folder goes
    /// too, unless a file of somebody else is in it.
    /// </summary>
    internal SaveReason Delete(SaveEntry entry)
    {
        if (Known(entry: entry) is not { } path || SaveFolder.Remove(path: path) is not null)
        {
            return SaveReason.Delete;
        }

        _folder.RemoveEmpty(runId: entry.RunId);
        return SaveReason.None;
    }

    /// <summary>Deletes every save of a run. When one of them stays, the others are gone all the same.</summary>
    internal SaveReason DeleteRun(string runId)
    {
        if (_folder.PathOf(runId: runId, sequence: 1, kind: SaveKind.Manual) is null
                || _folder.IsLinked(runId: runId))
        {
            return SaveReason.Delete;
        }

        try
        {
            int left = Remove(runId: runId, names: _folder.Names(runId: runId)).Length;
            _folder.RemoveEmpty(runId: runId);
            return left == 0 ? SaveReason.None : SaveReason.Delete;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return SaveReason.Delete;
        }
    }

    private const string BadPath = "SAVE_PATH";
    private const string RetentionProblem = "SAVE_RETENTION ";

    /// <summary>So long a temporary file may belong to a save of another game that is still running.</summary>
    private const long YoungSeconds = 600;
    private readonly SaveFolder _folder;
    private readonly Action<string, string> _publish;
    private readonly Action<string>? _hold;
    private readonly Func<string, long>? _modified;

    /// <summary>
    /// Reads the new file from the disk with the check of a load. Whatever is wrong with it, the save has failed
    /// because its content is wrong. The error of the reader is inside.
    /// </summary>
    private static void RequireGood(string temporary)
    {
        byte[] file = LocalFile.Patiently(act: () => SaveFolder.Load(path: temporary));
        try
        {
            _ = SaveContainer.Read(file: file);
        }
        catch (SaveException error)
        {
            throw Refusal(error: error, reason: SaveReason.Changed);
        }
    }

    /// <summary>
    /// Gets the reason of an error of the system. Windows gives a code of its own, Linux its error number: 28 and 122
    /// are a full disk and a full quota, 30 is a disk that is read only.
    /// </summary>
    private static SaveReason ReasonOf(Exception error, bool reading)
    {
        if (reading)
        {
            return error is FileNotFoundException or DirectoryNotFoundException ? SaveReason.Gone : SaveReason.Read;
        }

        return error is UnauthorizedAccessException ? SaveReason.Access : unchecked((uint)error.HResult) switch
        {
            0x80070070 or 0x80070027 or 28 or 122 => SaveReason.Space,
            0x80070013 or 30 => SaveReason.Access,
            _ => SaveReason.Write,
        };
    }

    private static SaveException Refusal(string problem, SaveReason reason)
    {
        return new SaveException(message: problem) { Reason = reason };
    }

    private static SaveException Refusal(Exception error, SaveReason reason)
    {
        return new SaveException(message: error.Message, innerException: error) { Reason = reason };
    }

    /// <summary>Says whether a save stands at the place that its own header names.</summary>
    private static bool IsAtHome(SaveHeader header, string runId, (long sequence, SaveKind kind) name)
    {
        return StringComparer.Ordinal.Equals(x: header.RunId, y: runId) && header.Sequence == name.sequence
                && header.Kind == name.kind;
    }

    /// <summary>Gets the path of a listed save, or null when it is none of the game or a link leads there.</summary>
    private string? Known(SaveEntry entry)
    {
        return _folder.PathOf(runId: entry.RunId, sequence: entry.Sequence, kind: entry.Kind) is { } path
                && !_folder.IsLinked(runId: entry.RunId) && !SaveFolder.IsLink(place: new FileInfo(fileName: path))
                ? path : null;
    }

    /// <summary>
    /// Removes what a new save makes too much: the autosaves with the lowest numbers, or every exit save that the run
    /// has passed. No clock is looked at. A damaged file counts like any other autosave, and like an older exit save.
    /// An autosave with a higher number than the new one is not from the game, so it stays and takes no place. Nothing
    /// goes before the new file and its name are safe on the disk.
    /// </summary>
    private void Retain(SaveEntry written, string path, int autosaves)
    {
        try
        {
            LocalFile.Settle(path: path);
            if (written.Kind is SaveKind.Manual)
            {
                return;
            }

            string runId = written.RunId;
            IEnumerable<(long sequence, SaveKind kind)> same = _folder.Names(runId: runId).Where(
                    predicate: name => name.kind == written.Kind
                            && (name.kind is not SaveKind.Dawn || name.sequence <= written.Sequence));
            string[] faults = Remove(runId: runId, names: written.Kind is SaveKind.Dawn ? same.OrderBy(
                    keySelector: name => name.sequence).SkipLast(count: autosaves) : same.Where(
                            predicate: name => name.sequence != written.Sequence && !Stays(old: name,
                                    written: written)));
            RetentionFault = faults.Length == 0 ? null : RetentionProblem + string.Join(separator: ' ',
                    values: faults);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            RetentionFault = RetentionProblem + error.Message;
        }
    }

    /// <summary>
    /// Says whether an old exit save is further in the run than the new one: the player loaded an earlier save and left
    /// again. A file that cannot be read now stays too, and the next exit looks at it again. One of another release is
    /// good for that release.
    /// </summary>
    private bool Stays((long sequence, SaveKind kind) old, SaveEntry written)
    {
        return Look(runId: written.RunId, name: old) switch
        {
            { Reason: SaveReason.Read } => true,
            { Reason: SaveReason.None or SaveReason.Release, Header: { } header } => IsAtHome(header: header,
                    runId: written.RunId, name: old) && written.Header is { } now && header.IsFurtherThan(other: now),
            _ => false,
        };
    }

    /// <summary>Deletes these saves of a run and gives a text for each one that stays.</summary>
    private string[] Remove(string runId, IEnumerable<(long sequence, SaveKind kind)> names)
    {
        return [.. names.Select(selector: name => _folder.PathOf(runId: runId, sequence: name.sequence,
                kind: name.kind)).OfType<string>().Select(selector: path => SaveFolder.Remove(path: path) is { } fault
                        ? Path.GetFileName(path: path) + ": " + fault : null).OfType<string>()];
    }

    /// <summary>Gets a run with its saves, or null when it has none or its folder cannot be opened.</summary>
    private RunEntry? Run(string runId, out bool readable)
    {
        readable = true;
        try
        {
            SaveEntry[] saves = [.. _folder.Names(runId: runId).Select(selector: name => Look(runId: runId,
                    name: name)).OfType<SaveEntry>().OrderByDescending(keySelector: save => save.SavedAt)
                    .ThenByDescending(keySelector: save => save.Sequence)];
            return saves.Length == 0 ? null : new RunEntry
            {
                RunId = runId,
                Name = saves.Select(selector: save => save.Header).OfType<SaveHeader>().Where(predicate: header =>
                        StringComparer.Ordinal.Equals(x: header.RunId, y: runId)).Select(selector: header =>
                                header.RunName).FirstOrDefault(predicate: name => name.Length > 0),
                Saves = [.. saves],
            };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            readable = false;
            return null;
        }
    }

    /// <summary>Reads and checks one file for the list, or gives null when it has just vanished.</summary>
    private SaveEntry? Look(string runId, (long sequence, SaveKind kind) name)
    {
        if (_folder.PathOf(runId: runId, sequence: name.sequence, kind: name.kind) is not { } path)
        {
            return null;
        }

        try
        {
            return Judged(runId: runId, name: name, path: path, file: SaveFolder.Load(path: path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return ReasonOf(error: error, reading: true) is SaveReason.Gone ? null : Entry(runId: runId, name: name,
                    path: path, header: null, reason: SaveReason.Read);
        }
    }

    /// <summary>Checks the bytes of a file. A good save at a place that is not its own has a wrong content.</summary>
    private SaveEntry Judged(string runId, (long sequence, SaveKind kind) name, string path, byte[] file)
    {
        (SaveHeader? header, SaveReason reason) = SaveContainer.Check(file: file);
        bool moved = reason is SaveReason.None && header is not null && !IsAtHome(header: header, runId: runId,
                name: name);
        return Entry(runId: runId, name: name, path: path, header: header, reason: moved ? SaveReason.Changed
                : reason);
    }

    private SaveEntry Entry(string runId, (long sequence, SaveKind kind) name, string path, SaveHeader? header,
            SaveReason reason)
    {
        return new SaveEntry
        {
            RunId = runId,
            Sequence = name.sequence,
            Kind = name.kind,
            Header = header,
            Reason = reason,
            SavedAt = header is { SavedAt: > 0 } ? header.SavedAt
                    : _modified?.Invoke(arg: path) is { } time and >= 0 and <= SaveHeader.LatestTime ? time : 0,
        };
    }
}
