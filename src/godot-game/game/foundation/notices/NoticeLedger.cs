using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Knows every open notice and decides which of them show, where and how long. It gets finished texts and the time of
/// each call, so it knows no catalog and no clock.
/// </summary>
internal sealed class NoticeLedger
{
    /// <summary>What a lost connection gets at least in the lower band. On the map it is less.</summary>
    internal const int LostInBand = 240;

    /// <summary>Uses <paramref name="measure"/> for the width of a text of 16 px.</summary>
    internal NoticeLedger(Func<string, int> measure)
    {
        _measure = measure;
    }

    /// <summary>Gets what the last <see cref="Show"/> put on the screen, for the frame record.</summary>
    internal (NoticePlace place, ImmutableArray<NoticeRow> rows) Shown { get; private set; } = (NoticePlace.Stack, []);

    /// <summary>Gets whether nothing is open.</summary>
    internal bool Empty => _entries.Count == 0;

    /// <summary>Gets whether a failed save is open, also while it has no place on the screen.</summary>
    internal bool Failing => _entries.Exists(match: entry => entry.Kind is NoticeKind.SaveFailed);

    /// <summary>
    /// Opens a notice. The result of a save takes the row of the save that ran: a good one once that row was readable,
    /// a failure at once. A failure takes every older result of a save away, good or bad, so no "Saved" stands below
    /// "Not saved". A good result only takes the same one away. <paramref name="brief"/> is the short text of a failed
    /// save, and for a notice about a player the name that may be cut. A silent host and a world that stands still have
    /// one row, however often it is asked for.
    /// </summary>
    internal void Add(NoticeKind kind, string text, long now, string? brief = null)
    {
        if (kind is NoticeKind.HostSilent or NoticeKind.WorldStopped
                && _entries.Exists(match: entry => entry.Kind == kind))
        {
            return;
        }

        NoticeEntry? running = kind is NoticeKind.Saved or NoticeKind.SaveFailed ? _entries.FirstOrDefault(
                predicate: entry => entry is { Kind: NoticeKind.Saving, Next: null }) : null;
        if (kind is NoticeKind.SaveFailed)
        {
            Forget();
            Remove(kind: kind);
        }
        else if (kind is NoticeKind.Saved)
        {
            _entries.RemoveAll(match: entry => StringComparer.Ordinal.Equals(x: text,
                    y: entry.Kind == kind ? entry.Text : entry.Next?.Text));
        }

        long ready = kind is NoticeKind.Saved && running is not null ? running.From + SavingLeast : now;
        var added = new NoticeEntry
        {
            Kind = kind,
            Text = text,
            Brief = brief,
            From = Math.Max(val1: now, val2: ready),
        };
        if (kind is NoticeKind.Saved && running is not null)
        {
            running.Next = added;
            return;
        }

        _entries.Add(item: added);
    }

    /// <summary>Closes every notice of a kind.</summary>
    internal void Remove(NoticeKind kind)
    {
        _entries.RemoveAll(match: entry => entry.Kind == kind);
    }

    /// <summary>Closes the save that runs and every good result, also one that waits for its turn.</summary>
    internal void Forget()
    {
        Remove(kind: NoticeKind.Saving);
        Remove(kind: NoticeKind.Saved);
    }

    /// <summary>Closes the failed save.</summary>
    internal void Dismiss()
    {
        Remove(kind: NoticeKind.SaveFailed);
    }

    /// <summary>Forgets everything at the end of a run and at a defeat.</summary>
    internal void Clear()
    {
        _entries.Clear();
        Shown = (Shown.place, []);
    }

    /// <summary>Gets what stands on the screen now, in order. Until the next call it counts as seen.</summary>
    internal ImmutableArray<NoticeRow> Show(NoticePlace place, int width, long now)
    {
        Advance(now: now);
        if (place is NoticePlace.Hidden)
        {
            _entries.Clear();
        }

        NoticeEntry[] sorted = [.. _entries.OrderBy(keySelector: entry => Rank(kind: entry.Kind))];
        ImmutableArray<(NoticeEntry entry, NoticeRow row)> shown = place switch
        {
            NoticePlace.LowerBand => NoticeBand.Fit(entries: sorted, width: width, lost: LostInBand, measure: _measure),
            NoticePlace.Map => NoticeBand.Fit(entries: sorted, width: width, lost: LostOnMap, measure: _measure),
            _ => Stack(sorted: sorted, width: width),
        };
        foreach (NoticeEntry entry in _entries)
        {
            entry.Shown = shown.Any(predicate: pair => pair.entry == entry);
        }

        Shown = (place, [.. shown.Select(selector: pair => pair.row)]);
        return Shown.rows;
    }

    private const int StackLimit = 3;

    private const int LostOnMap = 200;
    private const long SavingLeast = 500;
    private const long SavedTime = 3000;
    private const long PlayerTime = 4000;
    private const long LostTime = 6000;
    private readonly Func<string, int> _measure;
    private readonly List<NoticeEntry> _entries = [];
    private long _last;

    /// <summary>A save that runs and one that is done stand in the order in which they came.</summary>
    private static NoticeKind Rank(NoticeKind kind)
    {
        return kind is NoticeKind.Saved ? NoticeKind.Saving : kind;
    }

    /// <summary>
    /// Takes the first three notices. A failed save beside three others is a fourth one, so it never waits here.
    /// </summary>
    private static ImmutableArray<(NoticeEntry entry, NoticeRow row)> Stack(NoticeEntry[] sorted, int width)
    {
        HashSet<NoticeEntry> others = [.. sorted.Where(predicate: entry => entry.Kind is not NoticeKind.SaveFailed)
                .Take(count: StackLimit)];
        return [.. sorted.Where(predicate: entry => entry.Kind is NoticeKind.SaveFailed || others.Contains(item: entry))
                .Select(selector: entry => (entry, NoticeRow.Of(entry: entry, text: entry.Text, left: 0,
                        width: width)))];
    }

    /// <summary>
    /// Lets the time pass. A lost connection only gets older while it stands on the screen, everything else always.
    /// </summary>
    private void Advance(long now)
    {
        for (int index = 0; index < _entries.Count; index++)
        {
            NoticeEntry entry = _entries[index: index];
            entry.Seen += entry.Shown ? now - _last : 0;
            if (entry.Next is { } next && now >= next.From)
            {
                _entries[index: index] = next;
            }
        }

        _last = now;
        _entries.RemoveAll(match: entry => entry.Kind switch
        {
            NoticeKind.Lost => entry.Seen >= LostTime,
            NoticeKind.Saved => now - entry.From >= SavedTime,
            NoticeKind.Joined or NoticeKind.Left => now - entry.From >= PlayerTime,
            _ => false,
        });
    }
}
