using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Foundation.Automation;

/// <summary>The way out of the run in the frame record.</summary>
internal sealed record ExitObservation
{
    internal ExitObservation(RunExit exit)
    {
        State = exit.State.ToString();
        Target = exit.Target.ToString();
        Reason = exit.Reason.ToString();
    }

    [JsonInclude]
    internal string State { get; init; }
    [JsonInclude]
    internal string Target { get; init; }

    /// <summary>Gets why the last exit save failed, or None.</summary>
    [JsonInclude]
    internal string Reason { get; init; }
}
