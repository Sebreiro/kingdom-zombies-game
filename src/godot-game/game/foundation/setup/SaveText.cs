using System;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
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

    /// <summary>Gets the kind and the day of a save.</summary>
    internal string Label(SaveEntry entry)
    {
        bool night = entry.Header?.Night == true;
        string id = entry.Kind switch
        {
            SaveKind.Dawn => "save.label.autosave",
            SaveKind.Exit => night ? "save.label.exit-night" : "save.label.exit",
            _ => night ? "save.label.manual-night" : "save.label.manual",
        };
        return _copy.Format(id: id, arguments: [CampCopyArgument.Integer(name: "day",
                value: entry.Header?.Day ?? 0)]);
    }

    /// <summary>Gets the name of a run.</summary>
    internal string Name(RunEntry run)
    {
        return run.Name ?? _copy.Text(id: "load.run.unknown");
    }

    /// <summary>Gets the line below the name of a run: its day, the number of its saves and its time.</summary>
    internal string Facts(RunEntry run)
    {
        return _copy.Format(id: "load.run.facts", arguments:
        [
            CampCopyArgument.Integer(name: "day", value: run.Saves[0].Header?.Day ?? 0),
            CampCopyArgument.Integer(name: "count", value: run.Saves.Length),
            CampCopyArgument.Label(name: "value", value: Time(seconds: run.Saves[0].SavedAt)),
        ]);
    }

    /// <summary>Gets the second line of a save: its run, its result and whether it can be loaded.</summary>
    internal string Row(RunEntry run, SaveEntry entry)
    {
        return _copy.Format(id: "load.row.facts", arguments:
        [
            CampCopyArgument.Label(name: "run", value: Name(run: run)),
            CampCopyArgument.Label(name: "outcome", value: _copy.Text(id: entry.Header?.Victory == true
                    ? "save.outcome.victory" : "save.outcome.progress")),
            CampCopyArgument.Label(name: "status", value: _copy.Text(id: "load.status.ok")),
        ]);
    }

    /// <summary>Gets the local time as year, month, day, hour and minute.</summary>
    internal string Time(long seconds)
    {
        return _time(arg: seconds);
    }

    private readonly FoundationCampCopy _copy;
    private readonly Func<long, string> _time;
}
