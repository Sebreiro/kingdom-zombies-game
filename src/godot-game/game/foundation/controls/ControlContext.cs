namespace KingdomZombies.Foundation.Controls;

/// <summary>Where an action listens to its buttons. One button can serve the world and the panels.</summary>
internal enum ControlContext
{
    World,
    Panel,

    /// <summary>The action works in the world and in the panels, so it shares its button with no other.</summary>
    Both,
}
