using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// How far the join of this player is, as the loading screen shows it. The step is called progress and not stage,
/// because the campaign has a hidden fact with that name.
/// </summary>
internal sealed record JoinObservation
{
    internal JoinObservation(JoinStage stage = JoinStage.None, string name = "")
    {
        Progress = stage.ToString();
        Name = name;
    }

    /// <summary>Gets None, Connecting, Receiving or Ready.</summary>
    [JsonInclude]
    internal string Progress { get; init; }

    /// <summary>Gets the shown name of the run or the typed address, or an empty text without a join.</summary>
    [JsonInclude]
    internal string Name { get; init; }
}
