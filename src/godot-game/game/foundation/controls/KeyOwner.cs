namespace KingdomZombies.Foundation.Controls;

/// <summary>Who gets a pressed key.</summary>
internal enum KeyOwner
{
    /// <summary>The world, where the key does its action.</summary>
    World,

    /// <summary>The control with the focus on the open screen or card.</summary>
    Screen,

    /// <summary>Nobody: the key was already down when the screen opened or closed.</summary>
    Nobody,
}
