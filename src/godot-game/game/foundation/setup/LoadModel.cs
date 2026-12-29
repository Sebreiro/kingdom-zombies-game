using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Decides the Load screen without the engine: its rows, its selection, its focus and what each press does.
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
    internal RunEntry? Run => _runs.FirstOrDefault();

    /// <summary>Gets the selected save, or null when there is none.</summary>
    internal SaveEntry? Save => Run?.Saves[0];

    /// <summary>Gets the rows of the runs.</summary>
    internal ImmutableArray<LoadRow> Runs => [.. _runs.Select(selector: (run, at) => new LoadRow
    {
        First = _text.Name(run: run),
        Second = _text.Facts(run: run),
        Selected = at == 0,
    })];

    /// <summary>Gets the rows of the saves of the selected run.</summary>
    internal ImmutableArray<LoadRow> Saves => Run is not { } run ? [] : [.. run.Saves.Select(
            selector: (save, at) => new LoadRow
            {
                First = _text.Label(entry: save),
                Right = _text.Time(seconds: save.SavedAt),
                Second = _text.Row(run: run, entry: save),
                Selected = at == 0,
            })];

    /// <summary>Gets whether the list of the saves has come in this visit.</summary>
    internal bool Listed { get; private set; }

    /// <summary>Gets the text of the reason area, or an empty one.</summary>
    internal string Message { get; private set; } = "";

    /// <summary>Starts a visit. The list of the saves is still being read.</summary>
    internal void Open()
    {
        _runs = [];
        Listed = false;
        Message = "";
        Focus = LoadFocus.Back;
    }

    /// <summary>Takes what the save folder has.</summary>
    internal void Take(RunListing listing)
    {
        _runs = listing.Runs;
        Listed = true;
        Focus = _runs.IsEmpty ? LoadFocus.Back : LoadFocus.Saves;
    }

    /// <summary>Shows why the selected save was not loaded.</summary>
    internal void Refuse(SaveReason reason)
    {
        if (Save is { } save)
        {
            Message = _copy.Format(id: "load.failed", arguments:
            [
                CampCopyArgument.Label(name: "save", value: _text.Label(entry: save)),
                CampCopyArgument.Label(name: "reason", value: _copy.Text(id: RunMenuCopy.ReasonId(reason: reason))),
            ]);
        }
    }

    /// <summary>Uses a key.</summary>
    internal LoadAction Press(RunMenuKey key)
    {
        return key switch
        {
            RunMenuKey.Escape => LoadAction.Back,
            RunMenuKey.Accept => Click(target: Focus, row: 0),
            _ => LoadAction.None,
        };
    }

    /// <summary>Uses a control with the mouse.</summary>
    internal LoadAction Click(LoadFocus target, int row)
    {
        Focus = target;
        return target switch
        {
            LoadFocus.Solo when Save?.Loadable == true => LoadAction.Solo,
            LoadFocus.Back => LoadAction.Back,
            _ => LoadAction.None,
        };
    }

    /// <summary>Moves the focus to a control.</summary>
    internal void Look(LoadFocus target)
    {
        Focus = target;
    }

    private readonly FoundationCampCopy _copy;
    private readonly SaveText _text;
    private ImmutableArray<RunEntry> _runs = [];
}
