using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation.Setup;

/// <summary>What one row of the run settings screen shows.</summary>
internal sealed record SetupRow
{
    /// <summary>Gets the value that the row holds.</summary>
    internal required RunSetting Setting { get; init; }

    /// <summary>Gets the content of the field, as the player typed it.</summary>
    internal required string Text { get; init; }
}
