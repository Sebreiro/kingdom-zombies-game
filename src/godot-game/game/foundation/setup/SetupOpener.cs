namespace KingdomZombies.Foundation.Setup;

/// <summary>Says who opened the settings of a run, so where Back and a failed load lead.</summary>
internal enum SetupOpener
{
    /// <summary>The main menu, also after a defeat. The run is new.</summary>
    Menu,

    /// <summary>The Load screen.</summary>
    Load,

    /// <summary>The line of the main menu about a run that did not end normally.</summary>
    Recovery,
}
