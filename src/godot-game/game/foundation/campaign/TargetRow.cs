using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds one row of the list of targets.</summary>
internal sealed record TargetRow
{
    /// <summary>Gets the ID of the row for people and items, which stands for all of them.</summary>
    internal const string NearbyId = "nearby";

    /// <summary>Gets the ID of the row for the main building.</summary>
    internal const string CampId = "main";

    [JsonInclude]
    [JsonConverter(typeof(JsonStringEnumConverter<TargetKind>))]
    internal TargetKind Kind { get; init; }

    [JsonInclude]
    internal string Id { get; init; } = "";

    /// <summary>Gets the shown text. It has only names, offers and numbers.</summary>
    [JsonInclude]
    internal string Text { get; init; } = "";

    /// <summary>Gets whether the row can be chosen. A row that cannot still gets the focus.</summary>
    [JsonInclude]
    internal bool Enabled { get; init; }
}
