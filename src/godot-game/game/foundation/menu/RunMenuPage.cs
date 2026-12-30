namespace KingdomZombies.Foundation.Menu;

/// <summary>The pages of the in-run menu. Leave and Quit ask for a confirmation.</summary>
internal enum RunMenuPage
{
    Main,

    /// <summary>The way to the sound and to the controls from the start menu.</summary>
    Settings,
    Sound,
    Picture,
    Controls,
    Leave,
    Quit,

    /// <summary>The exit save runs. The page has no entries and no key does anything.</summary>
    Saving,

    /// <summary>The exit save failed, and the player chooses.</summary>
    ExitFailed,
}
