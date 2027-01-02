using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Foundation.Session;

/// <summary>
/// What a guest learns about its join from the first message of the run, and what the host tells it about the other
/// players from then on.
/// </summary>
internal sealed class JoinedState
{
    internal JoinedState(string sessionName, EntryKind entry)
    {
        SessionName = sessionName;
        Entry = entry;
    }

    /// <summary>Gets the name of the run.</summary>
    internal string SessionName { get; }

    /// <summary>Gets which survivor the guest got, and why.</summary>
    internal EntryKind Entry { get; }

    /// <summary>
    /// Keeps a notice until somebody takes it. False means that its number is not above the last one, so it is old.
    /// </summary>
    internal bool Keep(SessionNotice notice)
    {
        if (notice.Number <= _last)
        {
            return false;
        }

        _last = notice.Number;
        _notices.Add(item: notice);
        return true;
    }

    /// <summary>Gets the notices that nobody took yet, each one once.</summary>
    internal ImmutableArray<SessionNotice> Take()
    {
        ImmutableArray<SessionNotice> taken = [.. _notices];
        _notices.Clear();
        return taken;
    }

    /// <summary>Gets the word of an entry in a message, or an empty text without an entry.</summary>
    internal static string Word(EntryKind? entry)
    {
        return entry switch
        {
            EntryKind.Returned => "returned",
            EntryKind.Assigned => "assigned",
            EntryKind.AssignedDead => "dead",
            EntryKind.AssignedTaken => "taken",
            EntryKind.Waiting => "waiting",
            _ => "",
        };
    }

    /// <summary>Gets the entry of a word, or null for a word that no host sends.</summary>
    internal static EntryKind? Read(string word)
    {
        return word switch
        {
            "returned" => EntryKind.Returned,
            "assigned" => EntryKind.Assigned,
            "dead" => EntryKind.AssignedDead,
            "taken" => EntryKind.AssignedTaken,
            "waiting" => EntryKind.Waiting,
            _ => null,
        };
    }

    /// <summary>Gets whether a message can hold this name of a run.</summary>
    internal static bool Fits(string name)
    {
        return !string.IsNullOrWhiteSpace(value: name) && Encoding.UTF8.GetByteCount(s: name) <= MostNameBytes
                && new StringInfo(value: name).LengthInTextElements <= MostNameLetters;
    }

    /// <summary>
    /// Gets the name of a run for a message. When nothing of it is left, the name of the host stands in its place, and
    /// when that is one endless letter, a part of this letter. The list of sessions shows the same name.
    /// </summary>
    internal static string NameOf(string run, string host)
    {
        string name = Shorten(name: run);
        name = name.Length > 0 ? name : Shorten(name: host);
        if (name.Length > 0)
        {
            return name;
        }

        int bytes = 0;
        return string.Concat(values: FoundationDisplay.Line(value: host).EnumerateRunes().TakeWhile(predicate: rune =>
                (bytes += rune.Utf8SequenceLength) <= MostNameBytes));
    }

    /// <summary>
    /// Shortens a name for a message. Forty letters with many parts are longer than a message allows, and the file of a
    /// save can hold a longer name. The cut never goes through a letter.
    /// </summary>
    internal static string Shorten(string name)
    {
        var text = new StringBuilder();
        int bytes = 0;
        int letters = 0;
        TextElementEnumerator parts = StringInfo.GetTextElementEnumerator(str: FoundationDisplay.Line(
                value: name));
        while (parts.MoveNext())
        {
            string letter = parts.GetTextElement();
            bytes += Encoding.UTF8.GetByteCount(s: letter);
            if (bytes > MostNameBytes || ++letters > MostNameLetters)
            {
                break;
            }

            _ = text.Append(value: letter);
        }

        return text.ToString();
    }

    private const int MostNameBytes = 160;
    private const int MostNameLetters = 40;
    private readonly List<SessionNotice> _notices = [];

    /// <summary>The number of the last notice of the host.</summary>
    private long _last;
}
