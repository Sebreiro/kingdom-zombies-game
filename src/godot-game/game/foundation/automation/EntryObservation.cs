using System.Text.Json.Serialization;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// What this player got at the entry into the run, for the frame record: the kind of the entry, and the sentence about
/// the control that stands on the screen now. Both are empty when there is none.
/// </summary>
internal sealed record EntryObservation
{
    internal EntryObservation(EntryKind? entry, string text)
    {
        Type = entry?.ToString() ?? "";
        Text = text;
    }

    [JsonInclude]
    internal string Type { get; init; }
    [JsonInclude]
    internal string Text { get; init; }
}
