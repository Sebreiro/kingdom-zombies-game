namespace KingdomZombies.Core.Combat;

/// <summary>
/// A hand of a survivor that a player uses on its own. A request names the left or the right hand; no request names
/// both.
/// </summary>
internal enum CombatHand
{
    Left,
    Right,

    /// <summary>
    /// Both hands struck one after the other so closely that their blows count as one for the picture.
    /// </summary>
    Both,
}
