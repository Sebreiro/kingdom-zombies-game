namespace KingdomZombies.Foundation.Campaign;

/// <summary>Which picture an effect of the campaign has.</summary>
internal enum EffectKind
{
    /// <summary>A spit in flight, a real projectile.</summary>
    Spit,

    /// <summary>The short splash where a spit ended.</summary>
    Splash,

    /// <summary>The burst of a bloater that has just died.</summary>
    Burst,

    /// <summary>The acid on the ground under a dead bloater.</summary>
    Stain,
}
