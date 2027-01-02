using System;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Turns saves and their runs into the texts that a player reads.</summary>
internal sealed class SaveText
{
    /// <summary>Takes the texts of the game and what writes Unix seconds as the local time.</summary>
    internal SaveText(FoundationCampCopy copy, Func<long, string> time)
    {
        _copy = copy;
        _time = time;
    }

    /// <summary>Gets the kind and the day of a save. A file that shows no day has a text of its own.</summary>
    internal string Label(SaveEntry entry)
    {
        if (entry.Header is not { Day: > 0 } header)
        {
            return _copy.Text(id: "save.label.unknown");
        }

        string id = (entry.Kind, header.Night) switch
        {
            (SaveKind.Dawn, _) => "save.label.autosave",
            (SaveKind.Exit, true) => "save.label.exit-night",
            (SaveKind.Exit, false) => "save.label.exit",
            (_, true) => "save.label.manual-night",
            _ => "save.label.manual",
        };
        return _copy.Format(id: id, arguments: [CampCopyArgument.Integer(name: "day", value: header.Day)]);
    }

    /// <summary>Gets the name of a run.</summary>
    internal string Name(RunEntry run)
    {
        return run.Name ?? _copy.Text(id: "load.run.unknown");
    }

    /// <summary>
    /// Gets the line below the name of a run: its day, the number of its saves and its time. Day and time come from the
    /// newest save that shows a day.
    /// </summary>
    internal string Facts(RunEntry run)
    {
        SaveEntry? known = run.Saves.FirstOrDefault(predicate: save => save.Header is { Day: > 0 });
        var count = CampCopyArgument.Integer(name: "count", value: run.Saves.Length);
        var time = CampCopyArgument.Label(name: "value",
                value: Time(seconds: (known ?? run.Saves[0]).SavedAt));
        return known?.Header is not { } header
                ? _copy.Format(id: "load.run.facts-unknown", arguments: [count, time])
                : _copy.Format(id: "load.run.facts", arguments:
                        [CampCopyArgument.Integer(name: "day", value: header.Day), count, time]);
    }

    /// <summary>Gets the second line of a save: its run, its result and whether it can be loaded.</summary>
    internal string Row(RunEntry run, SaveEntry entry)
    {
        string outcome = entry.Header switch
        {
            null => "save.outcome.unknown",
            { Day: <= 0 } when !entry.Loadable => "save.outcome.unknown",
            { Victory: true } => "save.outcome.victory",
            _ => "save.outcome.progress",
        };
        string status = entry.Reason switch
        {
            SaveReason.None => "load.status.ok",
            SaveReason.Release => "load.status.incompatible",
            _ => "load.status.damaged",
        };
        return _copy.Format(id: "load.row.facts", arguments:
        [
            CampCopyArgument.Label(name: "run", value: entry.Header?.RunName is { Length: > 0 } name ? name
                    : Name(run: run)),
            CampCopyArgument.Label(name: "outcome", value: _copy.Text(id: outcome)),
            CampCopyArgument.Label(name: "status", value: _copy.Text(id: status)),
        ]);
    }

    /// <summary>Gets why a save of the list cannot be loaded.</summary>
    internal string Fault(SaveEntry entry)
    {
        if (entry is not { Reason: SaveReason.Release, Header: { } header })
        {
            return Because(id: "load.reason.damaged", reason: entry.Reason);
        }

        string release = header.Release.Length > 0 ? header.Release
                : header.Compatibility.ToString(provider: CultureInfo.InvariantCulture);
        return _copy.Format(id: "load.reason.release", arguments:
                [CampCopyArgument.Label(name: "release", value: release)]);
    }

    /// <summary>Gets why a save that looked good was not loaded.</summary>
    internal string Failed(SaveEntry entry, SaveReason reason)
    {
        return _copy.Format(id: "load.failed", arguments:
        [
            CampCopyArgument.Label(name: "save", value: Label(entry: entry)),
            CampCopyArgument.Label(name: "reason", value: Reason(reason: reason)),
        ]);
    }

    /// <summary>Gets a text whose only part is the reason.</summary>
    internal string Because(string id, SaveReason reason)
    {
        return _copy.Format(id: id, arguments:
                [CampCopyArgument.Label(name: "reason", value: Reason(reason: reason))]);
    }

    /// <summary>Gets what the question before the delete of a save says.</summary>
    internal string DeleteSave(RunEntry run, SaveEntry entry)
    {
        return _copy.Format(id: "load.delete-save.text", arguments:
        [
            CampCopyArgument.Label(name: "save", value: Label(entry: entry)),
            CampCopyArgument.Label(name: "run", value: Name(run: run)),
        ]);
    }

    /// <summary>Gets what the question before the delete of a run says.</summary>
    internal string DeleteRun(RunEntry run)
    {
        return _copy.Format(id: "load.delete-run.text", arguments:
        [
            CampCopyArgument.Label(name: "run", value: Name(run: run)),
            CampCopyArgument.Integer(name: "count", value: run.Saves.Length),
        ]);
    }

    /// <summary>Gets the local time as year, month, day, hour and minute.</summary>
    internal string Time(long seconds)
    {
        return _time(arg: seconds);
    }

    private readonly FoundationCampCopy _copy;
    private readonly Func<long, string> _time;

    /// <summary>
    /// Gets the text of a reason. A file that turns out to be from another release needs content that is not here.
    /// </summary>
    private string Reason(SaveReason reason)
    {
        return _copy.Text(id: RunMenuCopy.ReasonId(reason: reason is SaveReason.Release ? SaveReason.UnknownContent
                : reason));
    }
}
