namespace KingdomZombies.Foundation.Saves;

/// <summary>Says how far the newest save of a run is.</summary>
internal enum SaveStage
{
    /// <summary>Nothing was saved yet.</summary>
    Idle,

    /// <summary>A save runs.</summary>
    Saving,

    /// <summary>The file is complete.</summary>
    Done,

    /// <summary>No file was made.</summary>
    Failed,
}
