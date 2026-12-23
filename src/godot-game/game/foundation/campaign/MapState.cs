namespace KingdomZombies.Foundation.Campaign;

/// <summary>Says what a map can show now.</summary>
internal enum MapState
{
    /// <summary>The host has not sent the ground yet.</summary>
    Loading,

    /// <summary>The sent world cannot be drawn.</summary>
    Unavailable,

    Ready,
}
