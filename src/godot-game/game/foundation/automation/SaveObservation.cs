using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Automation;

/// <summary>The newest save of the run in the frame record. The number rises with each save that ended.</summary>
internal sealed record SaveObservation
{
    internal SaveObservation(SaveReport report)
    {
        Progress = report.Stage.ToString();
        Type = report.Kind?.ToString();
        Reason = report.Reason.ToString();
        Number = report.Number;
    }

    [JsonInclude]
    internal string Progress { get; init; }
    [JsonInclude]
    internal string? Type { get; init; }
    [JsonInclude]
    internal string Reason { get; init; }
    [JsonInclude]
    internal long Number { get; init; }
}
