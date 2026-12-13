using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the AI-readable camp window state that frames.ndjson records whole as campWindow: the in-flight request
/// kind, the selected survivor and food IDs, the quantity, a feedback copy ID, and the open site, its list flag
/// and the public site IDs in reach (written only when set). It never holds stash money, stock or carried money
/// (T-07-88, T-07-120).
/// </summary>
internal sealed record CampWindowObservation
{
    internal CampWindowObservation(bool open, string tab, bool pending, bool? atMainBuilding, long requestedEpoch,
            string? inFlight = null, string? selected = null, string? food = null, int? quantity = null,
            string? feedback = null, string? site = null, bool? siteList = null,
            ImmutableArray<string>? reach = null)
    {
        Open = open;
        Tab = tab;
        Pending = pending;
        AtMainBuilding = atMainBuilding;
        RequestedEpoch = requestedEpoch;
        InFlight = inFlight;
        Selected = selected;
        Food = food;
        Quantity = quantity;
        Feedback = feedback;
        Site = site;
        SiteList = siteList;
        Reach = reach;
    }

    [JsonInclude]
    internal bool Open { get; init; }
    [JsonInclude]
    internal string Tab { get; init; }
    [JsonInclude]
    internal bool Pending { get; init; }
    [JsonInclude]
    internal bool? AtMainBuilding { get; init; }
    [JsonInclude]
    internal long RequestedEpoch { get; init; }
    [JsonInclude]
    internal string? InFlight { get; init; }
    [JsonInclude]
    internal string? Selected { get; init; }
    [JsonInclude]
    internal string? Food { get; init; }
    [JsonInclude]
    internal int? Quantity { get; init; }
    [JsonInclude]
    internal string? Feedback { get; init; }
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal string? Site { get; init; }
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal bool? SiteList { get; init; }
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal ImmutableArray<string>? Reach { get; init; }
}
