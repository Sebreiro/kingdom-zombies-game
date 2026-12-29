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
    /// <summary>Gets what the last <see cref="Show"/> put on the screen, for the frame record.</summary>
    internal (NoticePlace place, ImmutableArray<NoticeRow> rows) Shown { get; private set; } = (NoticePlace.Stack, []);

    /// <summary>
    /// Opens a notice. A finished save takes the row of the one that ran, once that row was readable.
    /// </summary>
    internal void Add(NoticeKind kind, string text, long now)
    {
        Entry? running = kind is NoticeKind.Saved ? _entries.FirstOrDefault(predicate: entry => entry is
        {
            Kind: NoticeKind.Saving,
            Next: null,
        }) : null;
        var added = new Entry { Kind = kind, Text = text, From = now };
        if (running is null)
        {
            _entries.Add(item: added);
        }
        else
        {
            running.Next = added;
            added.From = Math.Max(val1: now, val2: running.From + SavingLeast);
        }
    }

    internal void Clear()
    {
        _entries.Clear();
        Shown = (Shown.place, []);
    }

    /// <summary>Gets what stands on the screen now, in order.</summary>
    internal ImmutableArray<NoticeRow> Show(NoticePlace place, int width, long now)
    {
        for (int index = 0; index < _entries.Count; index++)
        {
            if (_entries[index: index].Next is { } next && now >= next.From)
            {
                _entries[index: index] = next;
            }
        }

        _entries.RemoveAll(match: entry => entry.Kind is NoticeKind.Saved && now - entry.From >= SavedTime);
        Shown = (place, [.. _entries.Take(count: StackLimit).Select(selector: entry => new NoticeRow
        {
            Kind = entry.Kind,
            Text = entry.Text,
            Width = width,
        })]);
        return Shown.rows;
    }

    private const int StackLimit = 3;
    private const long SavingLeast = 500;
    private const long SavedTime = 3000;
    private readonly List<Entry> _entries = [];

    private sealed class Entry
    {
        internal required NoticeKind Kind { get; init; }
        internal required string Text { get; init; }

        /// <summary>Gets or sets when the notice began, or begins.</summary>
        internal required long From { get; set; }

        /// <summary>Gets or sets what takes the row over as soon as it begins.</summary>
        internal Entry? Next { get; set; }
    }
}
