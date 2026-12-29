namespace KingdomZombies.Foundation.Setup;

/// <summary>Holds what one row of a list on the Load screen shows.</summary>
internal sealed record LoadRow
{
    /// <summary>Gets the first line at the left: the name of a run, or the kind and the day of a save.</summary>
    internal required string First { get; init; }

    /// <summary>Gets the text at the right of the first line, or an empty one.</summary>
    internal string Right { get; init; } = "";

    /// <summary>Gets the line with the other facts.</summary>
    internal required string Second { get; init; }

    /// <summary>Gets whether the save of this row cannot be loaded.</summary>
    internal bool Bad { get; init; }

    /// <summary>Gets whether this row is the selected one of its list.</summary>
    internal required bool Selected { get; init; }
}
