namespace KingdomZombies.Foundation.Fight;

/// <summary>The sparks of metal, or the fibres that fly out of cloth.</summary>
internal sealed record SparkNumbers
{
    /// <summary>Gets how many of them one impact gives.</summary>
    internal required int Amount { get; init; }

    /// <summary>Gets how long the longest one shows.</summary>
    internal required double Length { get; init; }

    /// <summary>Gets the speed of the fastest one in units in a second.</summary>
    internal required double Fastest { get; init; }
    internal required FightColour Colour { get; init; }
}
