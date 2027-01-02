using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Holds the runs in the order that the player sees and the selected run and save. When the selected one goes, the
/// next older one is selected, else the next newer.
/// </summary>
internal sealed class LoadSelection
{
    /// <summary>Gets the runs, the newest one first.</summary>
    internal ImmutableArray<RunEntry> Runs { get; private set; } = [];

    /// <summary>Gets the selected run, or null when there is none.</summary>
    internal RunEntry? Run => _run < Runs.Length ? Runs[_run] : null;

    /// <summary>Gets the selected save, or null when there is none.</summary>
    internal SaveEntry? Save => Run?.Saves[_save];

    /// <summary>Forgets everything.</summary>
    internal void Clear()
    {
        Runs = [];
        _run = 0;
        _save = 0;
    }

    /// <summary>Takes a new list. What was already there keeps its order, and what is new comes after it.</summary>
    internal void Take(ImmutableArray<RunEntry> runs)
    {
        Replace(runs: [.. Kept(old: Runs, next: runs, key: run => run.RunId).Select(selector: run => run with
        {
            Saves = Kept(old: Runs.FirstOrDefault(predicate: row => Same(one: row.RunId, other: run.RunId))?.Saves
                    ?? [], next: run.Saves, key: Key),
        })]);
    }

    /// <summary>Selects a run with its newest save. False means that it was selected before.</summary>
    internal bool SelectRun(int at)
    {
        if (at == _run || at < 0 || at >= Runs.Length)
        {
            return false;
        }

        _run = at;
        _save = 0;
        return true;
    }

    /// <summary>Selects a save of the selected run. False means that it was selected before.</summary>
    internal bool SelectSave(int at)
    {
        if (at == _save || at < 0 || at >= Run?.Saves.Length)
        {
            return false;
        }

        _save = at;
        return true;
    }

    /// <summary>Selects the next row of one list. It stops at both ends.</summary>
    internal bool Move(bool runs, int step)
    {
        return runs ? SelectRun(at: _run + step) : SelectSave(at: _save + step);
    }

    /// <summary>Takes a save away, and its run when it was the last one.</summary>
    internal void Remove(SaveEntry entry)
    {
        Replace(runs: [.. Runs.Select(selector: run => !Same(one: run.RunId, other: entry.RunId) ? run : run with
        {
            Saves = run.Saves.RemoveAll(match: save => Key(save: save) == Key(save: entry)),
        }).Where(predicate: run => !run.Saves.IsEmpty)]);
    }

    /// <summary>Takes a run away with all its saves.</summary>
    internal void Remove(string runId)
    {
        Replace(runs: Runs.RemoveAll(match: run => Same(one: run.RunId, other: runId)));
    }

    private int _run;
    private int _save;

    private static bool Same(string one, string other)
    {
        return string.Equals(a: one, b: other, comparisonType: StringComparison.Ordinal);
    }

    private static (long sequence, SaveKind kind) Key(SaveEntry save)
    {
        return (save.Sequence, save.Kind);
    }

    private static ImmutableArray<T> Kept<T, TKey>(ImmutableArray<T> old, ImmutableArray<T> next, Func<T, TKey> key)
    {
        ImmutableArray<TKey> order = [.. old.Select(selector: key)];
        return [.. next.OrderBy(keySelector: row => order.IndexOf(item: key(arg: row)) is var at and >= 0
                ? at : int.MaxValue)];
    }

    /// <summary>
    /// Gets the new place of the selected row, or of the nearest older row that is still there, or of the nearest
    /// newer one.
    /// </summary>
    private static int Place<T, TKey>(ImmutableArray<T> old, int at, ImmutableArray<T> next, Func<T, TKey> key)
    {
        ImmutableArray<TKey> left = [.. next.Select(selector: key)];
        return old.Skip(count: at).Concat(second: old.Take(count: at).Reverse())
                .Select(selector: row => left.IndexOf(item: key(arg: row)))
                .FirstOrDefault(predicate: place => place >= 0);
    }

    private void Replace(ImmutableArray<RunEntry> runs)
    {
        (ImmutableArray<RunEntry> old, RunEntry? selected, int save) = (Runs, Run, _save);
        Runs = runs;
        _run = Place(old: old, at: _run, next: runs, key: run => run.RunId);
        _save = Run is { } run && selected is not null && Same(one: selected.RunId, other: run.RunId)
                ? Place(old: selected.Saves, at: save, next: run.Saves, key: Key) : 0;
    }
}
