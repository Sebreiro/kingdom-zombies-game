namespace KingdomZombies.Foundation.Saves;

/// <summary>Says what happens to a save that somebody asked for.</summary>
internal enum SaveAnswer
{
    /// <summary>The save has the present moment of the run and is on its way.</summary>
    Started,

    /// <summary>The save is written after the one that runs.</summary>
    Waiting,

    /// <summary>Another save runs, so this one is not made.</summary>
    Busy,

    /// <summary>The run is closed or lost, so it cannot be saved.</summary>
    Refused,
}
