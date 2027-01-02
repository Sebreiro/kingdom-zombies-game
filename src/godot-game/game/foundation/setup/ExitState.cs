namespace KingdomZombies.Foundation.Setup;

/// <summary>How far the way out of a run is.</summary>
internal enum ExitState
{
    /// <summary>Nobody leaves.</summary>
    Idle,

    /// <summary>The exit save runs or waits for its turn.</summary>
    Saving,

    /// <summary>The exit save failed, and the player has three choices.</summary>
    Failed,

    /// <summary>The session closes.</summary>
    Leaving,

    /// <summary>The player arrived.</summary>
    Done,
}
