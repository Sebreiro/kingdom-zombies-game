using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports the prompt of the rally point that shows now, with text IDs in place of texts.</summary>
internal sealed record RallyReport
{
    /// <summary>Gets the rally point.</summary>
    [JsonInclude]
    internal string Id { get; init; } = "";

    /// <summary>Gets what E would ask for: Send or Recall.</summary>
    [JsonInclude]
    internal string Action { get; init; } = "";

    /// <summary>Gets the state of the side: None, Out or Returning.</summary>
    [JsonInclude]
    internal string State { get; init; } = "";

    [JsonInclude]
    internal int Stationed { get; init; }

    [JsonInclude]
    internal int Ready { get; init; }

    [JsonInclude]
    internal int Needed { get; init; }

    [JsonInclude]
    internal int Melee { get; init; }

    [JsonInclude]
    internal int Archers { get; init; }

    [JsonInclude]
    internal int Unarmed { get; init; }

    /// <summary>Gets how many warriors are out with the squad.</summary>
    [JsonInclude]
    internal int Out { get; init; }

    /// <summary>Gets how many warriors are on their way back.</summary>
    [JsonInclude]
    internal int OnTheWay { get; init; }

    [JsonInclude]
    internal int Price { get; init; }

    /// <summary>Gets the next known portal of the side, or null.</summary>
    [JsonInclude]
    internal string? Next { get; init; }

    /// <summary>Gets the running order, or null.</summary>
    [JsonInclude]
    internal string? Order { get; init; }

    /// <summary>Gets the portal of the running order, or null.</summary>
    [JsonInclude]
    internal string? Target { get; init; }

    /// <summary>Gets the text ID of the reason that blocks the action, or null.</summary>
    [JsonInclude]
    internal string? Reason { get; init; }

    /// <summary>Gets the text ID of the result that shows for a moment, or null.</summary>
    [JsonInclude]
    internal string? Message { get; init; }
}
