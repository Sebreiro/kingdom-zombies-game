using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Notices;

namespace KingdomZombies.Foundation.Automation;

/// <summary>One notice on the screen in the frame record, with the text that a player reads.</summary>
internal sealed record NoticeObservation
{
    internal NoticeObservation(NoticeRow row, NoticePlace place)
    {
        Kind = row.Kind.ToString();
        Text = row.Text;
        Place = place.ToString();
    }

    [JsonInclude]
    internal string Kind { get; init; }
    [JsonInclude]
    internal string Text { get; init; }
    [JsonInclude]
    internal string Place { get; init; }
}
