namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// What the player can give a button to. The names are the names in the file of the bindings, and the order decides
/// which action keeps a button that a damaged file names twice.
/// </summary>
internal enum ControlAction
{
    MoveLeft,
    MoveRight,
    Sprint,
    Jump,

    /// <summary>Uses what the right hand holds: strikes, or draws and shoots the bow.</summary>
    RightHand,

    /// <summary>Uses what the left hand holds.</summary>
    LeftHand,

    /// <summary>
    /// Is held while the button of a hand is pressed: that hand then winds up a heavy blow. Alone it does nothing.
    /// </summary>
    HeavyBlow,

    /// <summary>Kicks the nearest enemies in front away. It needs no free hand.</summary>
    Shove,

    /// <summary>Lets the string of a drawn bow down without a shot.</summary>
    CancelShot,
    Interact,
    Inventory,
    Rotate,
    QuickMove,
    Split,
    Food1,
    Food2,
    Food3,
    Food4,
    Map,
}
