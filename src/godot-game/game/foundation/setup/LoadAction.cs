namespace KingdomZombies.Foundation.Setup;

/// <summary>What the Load screen asks of its owner. A delete is asked only after the player confirmed it.</summary>
internal enum LoadAction
{
    None,

    /// <summary>Go on with the selected save alone.</summary>
    Solo,

    /// <summary>Go on with the selected save as a host.</summary>
    Hosted,

    DeleteSave,
    DeleteRun,

    /// <summary>Go to the main menu.</summary>
    Back,
}
