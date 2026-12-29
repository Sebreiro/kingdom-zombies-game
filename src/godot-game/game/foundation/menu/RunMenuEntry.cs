namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Everything the player can focus in the in-run menu. Each member's name is its control's name, except Binding, which
/// stands for every field of the controls page; <see cref="ControlsPageSpot"/> tells which one.
/// </summary>
internal enum RunMenuEntry
{
    Resume,
    Save,
    Sound,
    Controls,
    Leave,
    Quit,
    Master,
    Effects,
    Ambience,
    Music,
    Mute,
    Binding,
    Reset,
    Back,
    Stay,
    Confirm,
    Retry,
    ReturnToPlay,
    LeaveUnsaved,
}
