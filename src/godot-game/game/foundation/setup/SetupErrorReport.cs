using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Setup;

/// <summary>A wrong value of the run settings screen in the frame record.</summary>
internal sealed record SetupErrorReport
{
    /// <summary>Gets the control with the value, or an empty text for a value that stands only in a file.</summary>
    [JsonInclude]
    internal required string Row { get; init; }

    /// <summary>Gets the name of the file without a folder.</summary>
    [JsonInclude]
    internal required string File { get; init; }
    [JsonInclude]
    internal required string Field { get; init; }
    [JsonInclude]
    internal required string? Value { get; init; }

    /// <summary>Gets the key of the text of the reason.</summary>
    [JsonInclude]
    internal required string Reason { get; init; }
}
