namespace KingdomZombies.Foundation.Menu;

/// <summary>What a key press asks of the in-run menu and of the start screens that share its keys.</summary>
internal enum RunMenuKey
{
    /// <summary>The arrow up.</summary>
    Previous,

    /// <summary>The arrow down.</summary>
    Next,

    /// <summary>Tab. A page with one column takes it like the arrow down.</summary>
    Forward,

    /// <summary>Tab with Shift. A page with one column takes it like the arrow up.</summary>
    Backward,

    Lower,
    Raise,
    Clear,
    Accept,
    Escape,
}
