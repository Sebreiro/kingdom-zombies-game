namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Why a wave exists. A lower value goes first at its source.</summary>
internal enum WaveKind
{
    /// <summary>The portal was hit.</summary>
    Defense,

    /// <summary>Another portal was destroyed.</summary>
    Retaliation,

    /// <summary>The night began.</summary>
    Regular,
}
