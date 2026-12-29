namespace KingdomZombies.Foundation.Hud;

/// <summary>A part of the spectator card that can get the focus when the card opens.</summary>
internal enum SpectatorChoice
{
    /// <summary>The card itself, when none of its buttons can be used.</summary>
    Card,

    /// <summary>Previous teammate.</summary>
    Previous,

    /// <summary>Next teammate.</summary>
    Next,
}
