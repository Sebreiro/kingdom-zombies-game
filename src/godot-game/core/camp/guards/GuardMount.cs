using KingdomZombies.Core.Camp.Definitions;

namespace KingdomZombies.Core.Camp.Guards;

/// <summary>
/// One guard post in world subunits: the post x on the ground, the body offset of the archer from the post, the
/// release height above the ground, the release reach toward the target, the socket facing and the profile.
/// </summary>
internal sealed record GuardMount
{
    internal GuardMount(string slotId, string structureId, decimal postX, decimal bodyX, decimal releaseY,
            decimal releaseReach, int facing, GuardProfile profile)
    {
        SlotId = slotId;
        StructureId = structureId;
        PostX = postX;
        BodyX = bodyX;
        ReleaseY = releaseY;
        ReleaseReach = releaseReach;
        Facing = facing;
        Profile = profile;
    }

    /// <summary>Gets the slot ID, the structure ID and the socket ID joined by a dot.</summary>
    internal string SlotId { get; }

    /// <summary>Gets the defended structure that hosts the slot.</summary>
    internal string StructureId { get; }

    /// <summary>Gets the world x from which range and target side are measured.</summary>
    internal decimal PostX { get; }

    /// <summary>Gets the archer's horizontal offset from the post in subunits.</summary>
    internal decimal BodyX { get; }

    /// <summary>Gets the release height above the ground in subunits.</summary>
    internal decimal ReleaseY { get; }

    /// <summary>Gets how far toward the target the arrow leaves the archer, in subunits.</summary>
    internal decimal ReleaseReach { get; }

    /// <summary>Gets the socket facing used when a target is level with the post.</summary>
    internal int Facing { get; }

    /// <summary>Gets the DT-11 range, damage and interval of the slot.</summary>
    internal GuardProfile Profile { get; }
}
