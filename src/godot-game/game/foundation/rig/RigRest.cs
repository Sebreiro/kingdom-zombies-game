using KingdomZombies.Foundation.Cloth;
using KingdomZombies.Foundation.Physics;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// How a body and the things that fell out of its hands lie. The world keeps it as long as the body is there, so the
/// body lies in the same way when the player comes back to it.
/// </summary>
internal sealed record RigRest
{
    internal required RagdollPose Pose { get; init; }

    /// <summary>Gets the pack on which the body may lie, if it has one.</summary>
    internal required string? Pack { get; init; }

    /// <summary>Gets the cloth of the cloak on the body, if it has one. It may still settle.</summary>
    internal required ClothSheet? Cloak { get; init; }
    internal required RigPlace? Left { get; init; }
    internal required RigPlace? Right { get; init; }
}
