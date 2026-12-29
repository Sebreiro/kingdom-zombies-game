using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Automation;

/// <summary>What a player reads and can do on the LAN screen, for the frame record.</summary>
internal sealed record BrowserObservation
{
    /// <summary>Gets the name of the control with the focus, or an empty text.</summary>
    [JsonInclude]
    internal required string Focused { get; init; }

    /// <summary>Gets the line about the search.</summary>
    [JsonInclude]
    internal required string Discovery { get; init; }

    /// <summary>Gets the line about the chosen session, the address or the last attempt.</summary>
    [JsonInclude]
    internal required string Feedback { get; init; }

    /// <summary>Gets whether the button Join session works.</summary>
    [JsonInclude]
    internal required bool CanJoin { get; init; }

    /// <summary>Gets the texts of each row, first those at the left.</summary>
    [JsonInclude]
    internal required string[][] Rows { get; init; }

    /// <summary>Gets whether every text of every row shows whole.</summary>
    [JsonInclude]
    internal required bool Whole { get; init; }
}
