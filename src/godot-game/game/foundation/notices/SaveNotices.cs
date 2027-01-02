using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Turns what happens to the saves of a run into notices, and tells the run menu which result its line shows, so the
/// notice and the line always speak of the same failure. Only the owner of a run feeds it, so a guest never reads
/// about saves.
/// </summary>
internal sealed class SaveNotices
{
    internal SaveNotices(NoticeLedger ledger, FoundationCampCopy copy)
    {
        _ledger = ledger;
        _copy = copy;
    }

    /// <summary>
    /// Gets the number of the last save whose result is old for a menu that opens now. A failure is not old while it
    /// is open.
    /// </summary>
    internal long Seen => Open is { } failure ? failure.Number - 1 : _last;

    /// <summary>
    /// Follows the saves once per frame, right after the service moved on. <paramref name="ended"/> has every result,
    /// also when the next save already runs, so it comes first. <paramref name="report"/> tells only that a save runs.
    /// The page of an exit save tells its own result, so no older good result stands beside it.
    /// <paramref name="menu"/> is the shown page of the run menu, or null while it is closed: a failure that its line
    /// showed goes away with the menu.
    /// </summary>
    internal void Follow(SaveReport report, SaveReport? ended, RunMenuPage? menu, long now)
    {
        _last = report.Number;
        if (ended is { Kind: not SaveKind.Exit })
        {
            Begin(now: now);
            End(ended: ended, now: now);
            _running = false;
        }

        if (report is { Stage: SaveStage.Saving, Kind: not SaveKind.Exit })
        {
            Begin(now: now);
        }
        else
        {
            _running = false;
        }

        if (report is { Kind: SaveKind.Exit, Stage: not SaveStage.Idle })
        {
            _ledger.Forget();
        }

        if (menu is null)
        {
            Close();
        }
        else
        {
            _told |= menu is RunMenuPage.Main && Open is { } failure && Line(report: report) == failure;
        }
    }

    /// <summary>
    /// Gets the result for the line of the run menu: the open failure, except while a save runs and after a manual save
    /// that the player asked for later. A failure that was dismissed is gone from the line too.
    /// </summary>
    internal SaveReport Line(SaveReport report)
    {
        if (Open is { } failure)
        {
            return report.Stage is SaveStage.Saving || _manualAfter ? report : failure;
        }

        return report.Stage is SaveStage.Failed && report.Number == _failure?.Number
                ? report with { Stage = SaveStage.Idle } : report;
    }

    private readonly NoticeLedger _ledger;
    private readonly FoundationCampCopy _copy;

    /// <summary>The last save that failed. It is open as long as its notice is.</summary>
    private SaveReport? _failure;
    private long _last;

    /// <summary>Whether the save that runs has its notice.</summary>
    private bool _running;

    /// <summary>Whether the line of the present menu showed the open failure.</summary>
    private bool _told;

    /// <summary>Whether a manual save was good after the open failure, and the menu did not close since.</summary>
    private bool _manualAfter;

    private SaveReport? Open => _ledger.Failing ? _failure : null;

    /// <summary>
    /// Opens the notice of a save that runs. A short save can end before this ever saw it run, and gets it too.
    /// </summary>
    private void Begin(long now)
    {
        if (!_running)
        {
            _running = true;
            _ledger.Add(kind: NoticeKind.Saving, text: _copy.Text(id: "save.saving"), now: now);
        }
    }

    /// <summary>Tells a result. A good save takes back only a failure of its own kind.</summary>
    private void End(SaveReport ended, long now)
    {
        bool dawn = ended.Kind is SaveKind.Dawn;
        if (ended.Stage is SaveStage.Failed)
        {
            _failure = ended;
            _told = false;
            _manualAfter = false;
            _ledger.Add(kind: NoticeKind.SaveFailed, text: RunMenuCopy.Failure(copy: _copy, report: ended), now: now,
                    brief: _copy.Text(id: dawn ? "save.auto-failed-short" : "save.failed-short"));
            return;
        }

        _ledger.Add(kind: NoticeKind.Saved, text: _copy.Text(id: dawn ? "save.auto-done" : "save.done"), now: now);
        if (Open?.Kind == ended.Kind)
        {
            _ledger.Dismiss();
        }

        _manualAfter |= !dawn;
    }

    private void Close()
    {
        if (_told)
        {
            _ledger.Dismiss();
        }

        _told = false;
        _manualAfter = false;
    }
}
