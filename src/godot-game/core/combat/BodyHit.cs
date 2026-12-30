namespace KingdomZombies.Core.Combat;

/// <summary>One hit that a body took: when, with what, from which side and what it did to its stance.</summary>
internal sealed record BodyHit
{
    internal BodyHit(decimal at, string by, int side, HitEffect effect, decimal push, bool heavy = false)
    {
        At = at;
        By = by;
        Side = side;
        Effect = effect;
        Push = push;
        Heavy = heavy;
    }

    internal decimal At { get; }

    /// <summary>
    /// Gets what hit: the item definition of a weapon, or <see cref="RunImpact.Fists"/>, <see cref="RunImpact.Kick"/>,
    /// <see cref="RunImpact.Arrow"/> or <see cref="RunImpact.Spit"/>.
    /// </summary>
    internal string By { get; }

    /// <summary>Gets the side from which the hit came: -1 for the left and 1 for the right.</summary>
    internal int Side { get; }
    internal HitEffect Effect { get; }

    /// <summary>
    /// Gets how many subunits the hit really moved the body away from <see cref="Side"/>. An obstacle can make it less
    /// than the force would.
    /// </summary>
    internal decimal Push { get; }

    /// <summary>Gets whether the heavy blow of a player hit.</summary>
    internal bool Heavy { get; }
}
