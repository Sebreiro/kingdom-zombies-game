using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Puts notices side by side into a row of one line. Everything about players starts at the left end, everything about
/// saves at the right end. What has no room waits.
/// </summary>
internal static class NoticeBand
{
    /// <summary>The width and the space of the Dismiss button of a row.</summary>
    internal const int DismissWidth = 80;
    internal const int DismissGap = 8;

    /// <summary>What a box is wider than its text.</summary>
    internal const int BoxMargin = 24;

    /// <summary>
    /// Takes the notices by their importance. A name that may be cut asks only for <paramref name="lost"/> px, so more
    /// notices fit, and gets what is left over at the end. A failed save takes its short text when the whole one has no
    /// room. The first lost connection always has a place, and no later one passes one that waits.
    /// </summary>
    internal static ImmutableArray<(NoticeEntry entry, NoticeRow row)> Fit(IReadOnlyList<NoticeEntry> entries,
            int width, int lost, Func<string, int> measure)
    {
        List<Box> boxes = [];
        int free = width;
        bool turns = false;
        foreach (NoticeEntry entry in entries)
        {
            int room = free - (boxes.Count > 0 ? Gap : 0);
            Box? box = turns && entry.Kind is NoticeKind.Lost ? null : Boxes(entry: entry, lost: lost,
                    measure: measure).FirstOrDefault(predicate: form => form.Width <= room);
            if (box is null && boxes.Count == 0 && entry.Kind is NoticeKind.Lost)
            {
                box = new Box { Entry = entry, Text = entry.Text, Width = room, Whole = room };
            }

            if (box is null)
            {
                turns |= entry.Kind is NoticeKind.Lost;
                continue;
            }

            boxes.Add(item: box);
            free = room - box.Width;
        }

        free = Grow(boxes: [.. boxes.Where(predicate: box => box.Entry.Kind is NoticeKind.Lost)], free: free);
        Grow(boxes: boxes, free: free);
        return Place(boxes: boxes, width: width, measure: measure);
    }

    /// <summary>
    /// Cuts the place of the sentence about a new control from the left end of a row. It is as wide as its text, which
    /// is <paramref name="text"/> px. While other notices are open it leaves room for a lost connection, and a longer
    /// sentence ends with an ellipsis.
    /// </summary>
    internal static (InventoryModelRect own, InventoryModelRect rest) Split(InventoryModelRect band, int text,
            bool shared)
    {
        int own = Math.Min(val1: text + BoxMargin, val2: shared ? band.Width - Gap - NoticeLedger.LostInBand
                : band.Width);
        int taken = Math.Min(val1: own + Gap, val2: band.Width);
        return (band with { Width = own }, band with { X = band.X + taken, Width = band.Width - taken });
    }

    private const int Gap = 16;
    private const string Cut = "\u2026";

    /// <summary>Gives the forms of a notice, the best one first.</summary>
    private static IEnumerable<Box> Boxes(NoticeEntry entry, int lost, Func<string, int> measure)
    {
        bool failed = entry.Kind is NoticeKind.SaveFailed;
        int beside = BoxMargin + (failed ? DismissGap + DismissWidth : 0);
        int whole = measure(arg: entry.Text) + beside;
        bool cuts = !failed && entry.Brief is not null;
        yield return new Box
        {
            Entry = entry,
            Text = entry.Text,
            Width = cuts ? Math.Min(val1: whole, val2: lost) : whole,
            Whole = whole,
        };
        if (failed && entry.Brief is { } brief)
        {
            int small = measure(arg: brief) + beside;
            yield return new Box { Entry = entry, Text = brief, Width = small, Whole = small };
        }
    }

    /// <summary>Shares the free space alike between the boxes that are cut, and gives what is left.</summary>
    private static int Grow(IReadOnlyList<Box> boxes, int free)
    {
        for (; ; )
        {
            Box[] cut = [.. boxes.Where(predicate: box => box.Width < box.Whole)];
            if (cut.Length == 0 || free < cut.Length)
            {
                return free;
            }

            int share = free / cut.Length;
            foreach (Box box in cut)
            {
                int more = Math.Min(val1: share, val2: box.Whole - box.Width);
                box.Width += more;
                free -= more;
            }
        }
    }

    private static ImmutableArray<(NoticeEntry entry, NoticeRow row)> Place(IReadOnlyList<Box> boxes, int width,
            Func<string, int> measure)
    {
        int left = 0;
        int right = width;
        List<(NoticeEntry entry, NoticeRow row)> placed = [];
        foreach (Box box in boxes)
        {
            bool save = box.Entry.Kind is NoticeKind.SaveFailed or NoticeKind.Saving or NoticeKind.Saved;
            placed.Add(item: (box.Entry, NoticeRow.Of(entry: box.Entry, text: Shorten(box: box, measure: measure),
                    left: save ? right - box.Width : left, width: box.Width)));
            if (save)
            {
                right -= box.Width + Gap;
            }
            else
            {
                left += box.Width + Gap;
            }
        }

        return [.. placed];
    }

    /// <summary>Cuts the end of the name until the text fits into its box. The other words always stay.</summary>
    private static string Shorten(Box box, Func<string, int> measure)
    {
        string text = box.Text;
        int limit = box.Width - BoxMargin;
        if (box.Entry.Kind is NoticeKind.SaveFailed || box.Entry.Brief is not { Length: > 0 } name
                || measure(arg: text) <= limit)
        {
            return text;
        }

        int at = text.IndexOf(value: name, comparisonType: StringComparison.Ordinal);
        int[] letters = at < 0 ? [] : StringInfo.ParseCombiningCharacters(str: name);
        for (int kept = letters.Length - 1; kept >= 0; kept--)
        {
            text = box.Text[..at] + name[..letters[kept]].TrimEnd() + Cut + box.Text[(at + name.Length)..];
            if (measure(arg: text) <= limit)
            {
                break;
            }
        }

        return text;
    }

    /// <summary>One notice in one of its forms. <see cref="Whole"/> is the width without a cut name.</summary>
    private sealed class Box
    {
        internal required NoticeEntry Entry { get; init; }
        internal required string Text { get; init; }
        internal required int Width { get; set; }
        internal required int Whole { get; init; }
    }
}
