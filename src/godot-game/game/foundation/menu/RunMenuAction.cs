namespace KingdomZombies.Foundation.Menu;

/// <summary>What the scene root must do after the player used the in-run menu.</summary>
internal enum RunMenuAction
{
    None,
    SaveRun,
    LeaveRun,
    QuitGame,

    /// <summary>Tries the exit save once more.</summary>
    RetrySave,

    /// <summary>Goes on with the run after an exit save that failed.</summary>
    StayInRun,

    /// <summary>Leaves the run without an exit save.</summary>
    LeaveUnsaved,
}
