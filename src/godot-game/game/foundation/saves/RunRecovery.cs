using System;
using System.Linq;
using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// Knows which run of the chosen profile did not end normally, and offers its newest good save until the player
/// starts a run or says no. While a run is open it holds the record of it. It knows no engine.
/// </summary>
internal sealed class RunRecovery : IDisposable
{
    /// <summary>Lets go of the record. The file of a run that is still open stays, because nobody ended it.</summary>
    public void Dispose()
    {
        _record?.Dispose();
    }

    /// <summary><paramref name="list"/> reads the whole save folder and answers later on the same thread.</summary>
    internal RunRecovery(Action<Action<RunListing>> list)
    {
        _list = list;
    }

    /// <summary>Gets what the main menu offers, or null.</summary>
    internal RecoveryOffer? Offer { get; private set; }

    /// <summary>
    /// Takes the folder of the chosen profile, or null without one. It runs once per frame and is true when it is
    /// another folder than before. Each profile has its own record. An open run keeps its folder to its end.
    /// </summary>
    internal bool Select(string? folder)
    {
        if (StringComparer.Ordinal.Equals(x: folder, y: _folder) || _record?.Held == true)
        {
            return false;
        }

        _folder = folder;
        _record = folder is null ? null : new OpenRunRecord(directory: folder);
        Offer = null;
        Look();
        return true;
    }

    /// <summary>
    /// Looks again, because the main menu shows again and a save may be gone by now. The present offer stays until the
    /// answer. A run whose record is still held here has no session any more, but nobody ended it: it is offered too.
    /// </summary>
    internal void Refresh()
    {
        _record?.Dispose();
        Look();
    }

    /// <summary>Remembers the run that this player has just opened. Every older offer ends with it.</summary>
    internal void Opened(OpenRun run)
    {
        _number++;
        Offer = null;
        _record?.Open(run: run);
    }

    /// <summary>
    /// Forgets the open run, because the player left it or it was lost. Without an open run nothing happens, so an
    /// offer outlives a Quit in the main menu.
    /// </summary>
    internal void Ended()
    {
        if (_record is { Held: true } record)
        {
            record.Close();
        }
    }

    /// <summary>Takes the offer away for good.</summary>
    internal void Dismiss()
    {
        _number++;
        Offer = null;
        _record?.Close();
    }

    private readonly Action<Action<RunListing>> _list;
    private string? _folder;
    private OpenRunRecord? _record;

    /// <summary>The number of the last look. The answer to an older one is dropped.</summary>
    private long _number;

    private void Look()
    {
        long number = ++_number;
        if (_record?.Left() is not { } left)
        {
            Offer = null;
            return;
        }

        _list(obj: listing =>
        {
            if (number == _number)
            {
                Take(listing: listing, left: left);
            }
        });
    }

    /// <summary>
    /// Offers the newest save that can be loaded. A run without any save leaves nothing behind, so its record goes. The
    /// record stays when the folder could not be read, and when no save of the run is good now.
    /// </summary>
    private void Take(RunListing listing, (string runId, bool hosted) left)
    {
        RunEntry? run = listing.Runs.FirstOrDefault(predicate: entry => StringComparer.Ordinal.Equals(
                x: entry.RunId, y: left.runId));
        SaveEntry? save = run?.Saves.FirstOrDefault(predicate: entry => entry is { Loadable: true, Header: not null });
        Offer = save is not { Header: { } header } ? null : new RecoveryOffer
        {
            Run = header.RunName,
            Day = header.Day,
            Entry = save,
            Hosted = left.hosted,
        };
        if (run is null && listing.Reason is SaveReason.None)
        {
            _record?.Close();
        }
    }
}
