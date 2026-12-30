using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Decides the Load screen without the engine: its rows, its selection, its focus, its question and what each press
/// does. After a press that loads or deletes, it takes no other one until the answer is there. While a save is read,
/// Escape and Back still leave, because a large save takes a while.
/// </summary>
internal sealed class LoadModel
{
    internal LoadModel(FoundationCampCopy copy, SaveText text)
    {
        _copy = copy;
        _text = text;
    }

    /// <summary>Gets what has the focus.</summary>
    internal LoadFocus Focus { get; private set; }

    /// <summary>Gets the selected run, or null when there is none.</summary>
    internal RunEntry? Run => _selection.Run;

    /// <summary>Gets the selected save, or null when there is none.</summary>
    internal SaveEntry? Save => _selection.Save;

    /// <summary>Gets the delete that waits for the answer of the player, or null.</summary>
    internal LoadAction? Question { get; private set; }

    /// <summary>Gets whether the list of the saves has come in this visit.</summary>
    internal bool Listed { get; private set; }

    /// <summary>Gets the rows of the runs.</summary>
    internal ImmutableArray<LoadRow> Runs => [.. _selection.Runs.Select(selector: run => new LoadRow
    {
        First = _text.Name(run: run),
        Second = _text.Facts(run: run),
        Selected = run == Run,
    })];

    /// <summary>Gets the rows of the saves of the selected run.</summary>
    internal ImmutableArray<LoadRow> Saves => Run is not { } run ? [] : [.. run.Saves.Select(
            selector: save => new LoadRow
            {
                First = _text.Label(entry: save),
                Right = _text.Time(seconds: save.SavedAt),
                Second = _text.Row(run: run, entry: save),
                Bad = !save.Loadable,
                Selected = save == Save,
            })];

    /// <summary>Gets the line above the saves, or an empty one.</summary>
    internal string Heading => Run is { } run ? _copy.Format(id: "load.saves", arguments:
            [CampCopyArgument.Label(name: "run", value: _text.Name(run: run))]) : "";

    /// <summary>Gets the text of the reason area, or an empty one.</summary>
    internal string Message => Note.text;

    /// <summary>Gets the reason behind the text of the reason area or of the empty lists, or none.</summary>
    internal SaveReason Reason => Save is null ? _folder : Note.reason;

    /// <summary>Gets the title and the text of the open question, or two empty texts.</summary>
    internal (string title, string text) Card => (Question, Run, Save) switch
    {
        (LoadAction.DeleteSave, { } run, { } save) => (_copy.Text(id: "load.delete-save.title"),
                _text.DeleteSave(run: run, entry: save)),
        (LoadAction.DeleteRun, { } run, _) => (_copy.Text(id: "load.delete-run.title"), _text.DeleteRun(run: run)),
        _ => ("", ""),
    };

    /// <summary>Gets the text in the place of the lists, or null. A list that comes quickly shows none.</summary>
    internal (string title, string note)? Notice(long now)
    {
        if (!Listed)
        {
            return now - _openedAt >= QuietMilliseconds ? (_copy.Text(id: "load.reading"), "") : null;
        }

        if (Save is not null)
        {
            return null;
        }

        return _folder is SaveReason.None ? (_copy.Text(id: "load.empty"), _copy.Text(id: "load.empty-note"))
                : (_text.Because(id: "load.unreadable", reason: _folder), "");
    }

    /// <summary>Gets whether a control works for the selected save.</summary>
    internal bool Enabled(LoadFocus target)
    {
        return target switch
        {
            LoadFocus.Back => true,
            LoadFocus.Solo or LoadFocus.Hosted => Save?.Loadable == true,
            LoadFocus.Keep or LoadFocus.Delete => Question is not null,
            _ => Save is not null,
        };
    }

    /// <summary>Starts a visit. The list of the saves is still being read.</summary>
    internal void Open(long now)
    {
        _selection.Clear();
        _openedAt = now;
        _folder = SaveReason.None;
        _failure = null;
        _rest = null;
        _waits = false;
        Question = null;
        Listed = false;
        Focus = LoadFocus.Back;
    }

    /// <summary>Takes what the save folder has. A failed delete stays named while something of it is left.</summary>
    internal void Take(RunListing listing)
    {
        _folder = listing.Reason;
        _selection.Take(runs: listing.Runs);
        _waits = false;
        if (_rest is not null && listing.Runs.All(predicate: run => !string.Equals(a: run.RunId, b: _rest,
                comparisonType: StringComparison.Ordinal)))
        {
            _failure = null;
        }

        _rest = null;
        Focus = Listed ? Focus : LoadFocus.Saves;
        Listed = true;
        KeepFocus();
    }

    /// <summary>Takes presses again after a load that opened no run. The focus stays on the pressed button.</summary>
    internal void Release()
    {
        _waits = false;
        KeepFocus();
    }

    /// <summary>
    /// Shows why the selected save was not loaded. The same save can fail again, so the list gets the focus. A file
    /// that is gone only leaves the list.
    /// </summary>
    internal void Refuse(SaveReason reason)
    {
        if (Save is not { } save)
        {
            return;
        }

        Focus = LoadFocus.Saves;
        if (reason is SaveReason.Gone)
        {
            Deleted(entry: save, reason: reason);
            return;
        }

        _waits = false;
        _failure = (reason, _text.Failed(entry: save, reason: reason));
    }

    /// <summary>Takes the answer for a deleted save.</summary>
    internal void Deleted(SaveEntry entry, SaveReason reason)
    {
        _waits = false;
        _failure = null;
        if (reason is SaveReason.None or SaveReason.Gone)
        {
            _selection.Remove(entry: entry);
        }
        else
        {
            _failure = (reason, _text.Because(id: "load.delete.failed", reason: reason));
        }

        KeepFocus();
    }

    /// <summary>
    /// Takes the answer for a deleted run. After a failure only a new list tells which saves are left, and the screen
    /// waits for it.
    /// </summary>
    internal void Deleted(string runId, SaveReason reason)
    {
        bool gone = reason is SaveReason.None or SaveReason.Gone;
        _waits = !gone;
        _rest = gone ? null : runId;
        _failure = gone ? null : (reason, _text.Because(id: "load.delete.failed", reason: reason));
        if (gone)
        {
            _selection.Remove(runId: runId);
        }

        KeepFocus();
    }

    /// <summary>Uses a key.</summary>
    internal LoadAction Press(RunMenuKey key)
    {
        if (_waits)
        {
            return _reads && key is RunMenuKey.Escape ? LoadAction.Back : LoadAction.None;
        }

        if (Question is not null && key is not RunMenuKey.Accept)
        {
            bool keep = key is RunMenuKey.Escape;
            Focus = Focus is LoadFocus.Keep ? LoadFocus.Delete : LoadFocus.Keep;
            return keep ? Click(target: LoadFocus.Keep, row: 0) : LoadAction.None;
        }

        switch (key)
        {
            case RunMenuKey.Escape:
                return LoadAction.Back;
            case RunMenuKey.Accept when Focus is not (LoadFocus.Runs or LoadFocus.Saves):
                return Click(target: Focus, row: 0);
            case RunMenuKey.Accept:
                Look(target: Focus is LoadFocus.Runs ? LoadFocus.Saves : LoadFocus.Solo);
                break;
            case RunMenuKey.Previous or RunMenuKey.Next when Focus is LoadFocus.Runs or LoadFocus.Saves:
                Select(changed: _selection.Move(runs: Focus is LoadFocus.Runs, step: key is RunMenuKey.Next ? 1 : -1));
                break;
            case RunMenuKey.Lower or RunMenuKey.Raise:
                Look(target: key is RunMenuKey.Lower ? LoadFocus.Runs : LoadFocus.Saves);
                break;
            case RunMenuKey.Forward or RunMenuKey.Backward:
                Tab(step: key is RunMenuKey.Forward ? 1 : _circle.Length - 1);
                break;
            case RunMenuKey.Clear when Focus is LoadFocus.Runs or LoadFocus.Saves:
                return Click(target: Focus is LoadFocus.Runs ? LoadFocus.DeleteRun : LoadFocus.DeleteSave, row: 0);
        }

        return LoadAction.None;
    }

    /// <summary>Uses a control with the mouse. A click on a row only selects it.</summary>
    internal LoadAction Click(LoadFocus target, int row)
    {
        if (!Reachable(target: target))
        {
            return LoadAction.None;
        }

        Focus = target;
        switch (target)
        {
            case LoadFocus.Runs:
                Select(changed: _selection.SelectRun(at: row));
                return LoadAction.None;
            case LoadFocus.Saves:
                Select(changed: _selection.SelectSave(at: row));
                return LoadAction.None;
            case LoadFocus.DeleteSave or LoadFocus.DeleteRun:
                Question = target is LoadFocus.DeleteSave ? LoadAction.DeleteSave : LoadAction.DeleteRun;
                Focus = LoadFocus.Keep;
                return LoadAction.None;
            case LoadFocus.Keep or LoadFocus.Delete:
                LoadAction asked = Question ?? LoadAction.None;
                Question = null;
                Focus = asked is LoadAction.DeleteRun ? LoadFocus.Runs : LoadFocus.Saves;
                (_waits, _reads) = (target is LoadFocus.Delete, false);
                return _waits ? asked : LoadAction.None;
            case LoadFocus.Back:
                return LoadAction.Back;
            default:
                (_waits, _reads) = (true, true);
                return target is LoadFocus.Solo ? LoadAction.Solo : LoadAction.Hosted;
        }
    }

    /// <summary>Moves the focus to a control when it works now.</summary>
    internal void Look(LoadFocus target)
    {
        Focus = Reachable(target: target) ? target : Focus;
    }

    private const long QuietMilliseconds = 200;
    private static readonly LoadFocus[] _circle =
    [
        LoadFocus.Runs, LoadFocus.Saves, LoadFocus.Solo, LoadFocus.Hosted, LoadFocus.DeleteSave, LoadFocus.DeleteRun,
        LoadFocus.Back,
    ];
    private readonly FoundationCampCopy _copy;
    private readonly SaveText _text;
    private readonly LoadSelection _selection = new();
    private long _openedAt;

    /// <summary>Why runs may be missing in the list.</summary>
    private SaveReason _folder;

    /// <summary>Why the last load or delete failed. It goes when another row is selected.</summary>
    private (SaveReason reason, string text)? _failure;

    /// <summary>The run whose delete failed, until a new list shows what is left of it.</summary>
    private string? _rest;

    /// <summary>Whether a load or a delete has no answer yet.</summary>
    private bool _waits;

    /// <summary>Whether that answer is the one of a load.</summary>
    private bool _reads;

    private (SaveReason reason, string text) Note => _failure ?? (Save switch
    {
        null => (SaveReason.None, ""),
        { Loadable: false } save => (save.Reason, _text.Fault(entry: save)),
        _ when _folder is not SaveReason.None => (_folder, _text.Because(id: "load.unreadable", reason: _folder)),
        _ => (SaveReason.None, ""),
    });

    /// <summary>Tells whether a control can be used now. An open question leaves only its two answers.</summary>
    private bool Reachable(LoadFocus target)
    {
        return (!_waits || _reads && target is LoadFocus.Back) && Enabled(target: target)
                && Question is not null == (target is LoadFocus.Keep or LoadFocus.Delete);
    }

    private void Select(bool changed)
    {
        _failure = changed ? null : _failure;
    }

    private void Tab(int step)
    {
        int at = Array.IndexOf(array: _circle, value: Focus);
        do
        {
            at = (at + step) % _circle.Length;
        }
        while (!Enabled(target: _circle[at]));
        Focus = _circle[at];
    }

    /// <summary>Moves the focus away from a control that no longer works.</summary>
    private void KeepFocus()
    {
        if (!Enabled(target: Focus))
        {
            Focus = Enabled(target: LoadFocus.Saves) ? LoadFocus.Saves : LoadFocus.Back;
        }
    }
}
