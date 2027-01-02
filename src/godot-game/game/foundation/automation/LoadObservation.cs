using System.Linq;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Foundation.Automation;

/// <summary>The state of the Load screen in the frame record, with the text that a player reads there.</summary>
internal sealed record LoadObservation
{
    internal LoadObservation(LoadModel model)
    {
        Reading = !model.Listed;
        Runs = model.Runs.Length;
        Saves = model.Saves.Length;
        Selected = model.Save is { } save ? new LoadedObservation(entry: save) : null;
        Focused = model.Focus.ToString();
        Message = model.Message;
        Reason = model.Reason.ToString();
        Question = model.Question switch
        {
            LoadAction.DeleteSave => "Save",
            LoadAction.DeleteRun => "Run",
            _ => "None",
        };
        Heading = model.Heading;
        Run = Text(row: model.Runs.FirstOrDefault(predicate: row => row.Selected));
        Row = Text(row: model.Saves.FirstOrDefault(predicate: row => row.Selected));
    }

    /// <summary>Gets whether the list of the saves has not come yet.</summary>
    [JsonInclude]
    internal bool Reading { get; init; }

    /// <summary>Gets the number of the runs.</summary>
    [JsonInclude]
    internal int Runs { get; init; }

    /// <summary>Gets the number of the saves of the selected run.</summary>
    [JsonInclude]
    internal int Saves { get; init; }
    [JsonInclude]
    internal LoadedObservation? Selected { get; init; }
    [JsonInclude]
    internal string Focused { get; init; }

    /// <summary>Gets the text of the reason area.</summary>
    [JsonInclude]
    internal string Message { get; init; }

    /// <summary>Gets the reason behind the message, or None.</summary>
    [JsonInclude]
    internal string Reason { get; init; }

    /// <summary>Gets what an open question would delete: Save, Run or None.</summary>
    [JsonInclude]
    internal string Question { get; init; }

    /// <summary>Gets the line above the saves.</summary>
    [JsonInclude]
    internal string Heading { get; init; }

    /// <summary>Gets the texts of the selected run, or null.</summary>
    [JsonInclude]
    internal string? Run { get; init; }

    /// <summary>Gets the texts of the selected save, or null.</summary>
    [JsonInclude]
    internal string? Row { get; init; }

    private static string? Text(LoadRow? row)
    {
        return row is null ? null : row.First + " | " + row.Right + " | " + row.Second;
    }
}
