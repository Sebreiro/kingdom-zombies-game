using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Turns what happens to the saves of a run into notices. Only the owner of a run feeds it, so a guest never reads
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
    /// Follows the saves once per frame, right after the service moved on. <paramref name="ended"/> has every result,
    /// also when the next save already runs, so it comes first. <paramref name="report"/> tells only that a save runs.
    /// The page of an exit save tells its own result.
    /// </summary>
    internal void Follow(SaveReport report, SaveReport? ended, long now)
    {
        if (ended is { Kind: not SaveKind.Exit })
        {
            Begin(now: now);
            if (ended.Stage is SaveStage.Done)
            {
                _ledger.Add(kind: NoticeKind.Saved, text: _copy.Text(id: ended.Kind is SaveKind.Dawn
                        ? "save.auto-done" : "save.done"), now: now);
            }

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
    }

    private readonly NoticeLedger _ledger;
    private readonly FoundationCampCopy _copy;

    /// <summary>Whether the save that runs has its notice.</summary>
    private bool _running;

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
}
