using System.Collections.Immutable;

namespace KingdomZombies.Inspection.Fight;

/// <summary>One figure of a situation of the fight page.</summary>
internal sealed record FightFighter
{
    /// <summary>Gets the kind of a zombie, or null for a survivor.</summary>
    internal string? Archetype { get; init; }

    /// <summary>Gets the place at the start in subunits; 0 is the middle of the stage.</summary>
    internal required int X { get; init; }

    /// <summary>Gets the side to which the figure looks: 1 is right.</summary>
    internal required int Facing { get; init; }

    /// <summary>Gets the item in the right hand, or null for a fist.</summary>
    internal string? Weapon { get; init; }

    /// <summary>Gets the armor on the body or the head, by drawn slot.</summary>
    internal ImmutableArray<(string Slot, string Item)> Armor { get; init; } = [];

    /// <summary>Gets whether little health is left.</summary>
    internal bool Hurt { get; init; }

    /// <summary>Gets how far the figure walks in a second, in subunits.</summary>
    internal int Pace { get; init; }
}
