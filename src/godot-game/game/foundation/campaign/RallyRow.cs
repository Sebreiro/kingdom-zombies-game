namespace KingdomZombies.Foundation.Campaign;

/// <summary>What everybody may know about the rally of one side.</summary>
internal sealed record RallyRow
{
    /// <summary>Gets <c>left.rally</c> or <c>right.rally</c>, which is also the target of the two commands.</summary>
    internal string Id { get; init; } = "";

    /// <summary>Gets Left or Right.</summary>
    internal string Side { get; init; } = "";

    internal double X { get; init; }

    /// <summary>
    /// Gets the number of living warriors of this side that are at home: on no order, or back from a returning one.
    /// </summary>
    internal int Stationed { get; init; }

    /// <summary>Gets the number of stationed warriors that could go now. One that a player controls cannot.</summary>
    internal int Ready { get; init; }

    /// <summary>Gets the number of warriors that a squad needs.</summary>
    internal int Needed { get; init; }

    /// <summary>Gets the number of members of the next squad with the gear of a melee warrior.</summary>
    internal int Melee { get; init; }

    /// <summary>Gets the number of members of the next squad with the gear of an archer.</summary>
    internal int Archers { get; init; }

    /// <summary>Gets the number of members of the next squad without the gear of their role.</summary>
    internal int Unarmed { get; init; }

    /// <summary>Gets the next living portal, or null when it is unexplored or when none is left.</summary>
    internal string? Next { get; init; }

    /// <summary>Gets None, Out or Returning.</summary>
    internal string State { get; init; } = "";

    /// <summary>Gets the ID of the squad order, or null without one.</summary>
    internal string? Order { get; init; }

    /// <summary>Gets the portal of the squad order, or null without one.</summary>
    internal string? Target { get; init; }

    /// <summary>Gets the number of members that are out or fight.</summary>
    internal int Out { get; init; }

    /// <summary>Gets the number of members of a returning order that are not back yet.</summary>
    internal int OnTheWay { get; init; }
}
