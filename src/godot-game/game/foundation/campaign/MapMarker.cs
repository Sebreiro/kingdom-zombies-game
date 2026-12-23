namespace KingdomZombies.Foundation.Campaign;

/// <summary>One marker of the maps.</summary>
internal sealed record MapMarker
{
    /// <summary>Gets one of the kinds of <see cref="MapModel"/>, for example <c>portal</c>.</summary>
    internal string Kind { get; init; } = "";

    /// <summary>Gets the ID of the row, or a fixed one. It never holds the name of a player.</summary>
    internal string Id { get; init; } = "";

    /// <summary>Gets the true place in subunits.</summary>
    internal double X { get; init; }

    /// <summary>Gets the player number 1 to 4, or 0 for every other kind.</summary>
    internal int Slot { get; init; }

    /// <summary>Gets the name of a player. It is only the text of a label.</summary>
    internal string Name { get; init; } = "";

    /// <summary>Gets whether this is the player of this computer.</summary>
    internal bool Own { get; init; }
}
