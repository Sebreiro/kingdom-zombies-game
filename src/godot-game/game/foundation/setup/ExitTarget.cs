namespace KingdomZombies.Foundation.Setup;

/// <summary>Where the player goes after a run.</summary>
internal enum ExitTarget
{
    /// <summary>The main menu.</summary>
    Menu,

    /// <summary>Out of the game.</summary>
    Quit,

    /// <summary>A new run in the same mode.</summary>
    NewRun,

    /// <summary>The list of the saves.</summary>
    Load,
}
