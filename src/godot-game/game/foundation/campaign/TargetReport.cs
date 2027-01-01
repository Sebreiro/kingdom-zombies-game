using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports the targets in reach and the list that lets the player choose one of them.</summary>
internal sealed record TargetReport
{
    [JsonInclude]
    internal bool Open { get; init; }

    /// <summary>Gets the index of the row with the focus.</summary>
    [JsonInclude]
    internal int Focus { get; init; }

    /// <summary>Gets the rows of the open list; a closed one has none.</summary>
    [JsonInclude]
    internal ImmutableArray<TargetRow> Rows { get; init; } = [];

    /// <summary>Gets how many targets an interaction finds now, also while the list is closed.</summary>
    [JsonInclude]
    internal int Count { get; init; }

    /// <summary>Gets whether the open list stood still so long that a press of the mouse means something everywhere.
    /// </summary>
    [JsonInclude]
    internal bool Still { get; init; }

    /// <summary>
    /// Gets how many presses of the mouse the open list did not take, because something had just moved there.
    /// </summary>
    [JsonInclude]
    internal int Refused { get; init; }

    /// <summary>
    /// Gets whether a key chooses the focused row. It does not for a moment after the focused target went and the
    /// focus passed on by itself.
    /// </summary>
    [JsonInclude]
    internal bool Steady { get; init; }

    /// <summary>Gets how many keys chose nothing in the open list for that reason.</summary>
    [JsonInclude]
    internal int RefusedKeys { get; init; }
}
