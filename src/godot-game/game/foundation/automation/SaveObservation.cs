using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Automation;

/// <summary>The newest save of the run in the frame record. The number rises with each save that ended.</summary>
internal sealed record SaveObservation
{
    internal SaveObservation(SaveReport report)
    {
        Stage = report.Stage.ToString();
        Kind = report.Kind?.ToString();
        Reason = report.Reason.ToString();
        Number = report.Number;
    }

    [JsonInclude]
    internal string Stage { get; init; }
    [JsonInclude]
    internal string? Kind { get; init; }
    [JsonInclude]
    internal string Reason { get; init; }
    [JsonInclude]
    internal long Number { get; init; }
}
