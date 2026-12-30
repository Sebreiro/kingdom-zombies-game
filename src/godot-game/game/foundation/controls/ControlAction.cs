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
