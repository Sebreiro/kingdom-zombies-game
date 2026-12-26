namespace KingdomZombies.Foundation.Campaign;

/// <summary>What a portal shows at one moment.</summary>
internal sealed record PortalLook
{
    /// <summary>Gets Intact, Damaged, BadlyDamaged, Destroying or Ruin.</summary>
    internal string Stage { get; init; } = "";

    /// <summary>Gets the name of the clip that plays, or null for a ruin.</summary>
    internal string? Clip { get; init; }

    /// <summary>Gets the place in the clip.</summary>
    internal double Seconds { get; init; }

    /// <summary>Gets how many pieces of debris lie at the foot.</summary>
    internal int Debris { get; init; }

    /// <summary>
    /// Gets how opaque the standing rocks still are while the portal breaks down, from 0 to 1. It is 0 for a living
    /// portal, whose rocks the camp layer draws.
    /// </summary>
    internal double Rocks { get; init; }

    /// <summary>Gets how bright the loop is, from 0 to 1, without the flicker.</summary>
    internal double Brightness { get; init; } = 1;
}
