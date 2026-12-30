namespace KingdomZombies.Foundation.Fight;

/// <summary>The puffs of dust, or the mist of blood at the place of the hit.</summary>
internal sealed record PuffNumbers
{
    /// <summary>Gets how many puffs one impact gives.</summary>
    internal required int Amount { get; init; }

    /// <summary>Gets how long the longest puff shows.</summary>
    internal required double Length { get; init; }

    /// <summary>Gets the radius to which a puff grows.</summary>
    internal required double Radius { get; init; }
    internal required double Opacity { get; init; }

    /// <summary>Gets the colour, or null when it is the colour of the blood.</summary>
    internal FightColour? Colour { get; init; }
}
