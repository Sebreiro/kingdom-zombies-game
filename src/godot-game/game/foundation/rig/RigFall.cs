using KingdomZombies.Foundation.Physics;

namespace KingdomZombies.Foundation.Rig;

/// <summary>How the body of a character begins to lie.</summary>
internal sealed record RigFall
{
    /// <summary>Gets what moves the body at the moment of death.</summary>
    internal FallPush Push { get; init; }

    /// <summary>Gets how far the ground is below the feet, in pixels of the rig.</summary>
    internal double Ground { get; init; }

    /// <summary>Gets the character's own number from 0 to below 1; it makes the fall of its things its own.</summary>
    internal double Offset { get; init; }

    /// <summary>Gets whether the body lies there at once, because nobody saw it fall.</summary>
    internal bool Late { get; init; }

    /// <summary>Gets the pack on the back with which the body falls, if it has one.</summary>
    internal string? Pack { get; init; }

    /// <summary>Gets how the body and its things lay when a figure last showed them, if one did.</summary>
    internal RigRest? Rest { get; init; }
}
