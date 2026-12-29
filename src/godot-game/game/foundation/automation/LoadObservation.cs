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
}
