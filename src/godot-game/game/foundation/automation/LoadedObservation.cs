using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Automation;

/// <summary>The selected save of the Load screen in the frame record, by its run and its number.</summary>
internal sealed record LoadedObservation
{
    internal LoadedObservation(SaveEntry entry)
    {
        RunId = entry.RunId;
        Sequence = entry.Sequence;
        Kind = entry.Kind.ToString();
        Loadable = entry.Loadable;
    }

    [JsonInclude]
    internal string RunId { get; init; }
    [JsonInclude]
    internal long Sequence { get; init; }
    [JsonInclude]
    internal string Kind { get; init; }
    [JsonInclude]
    internal bool Loadable { get; init; }
}
