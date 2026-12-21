using KingdomZombies.Core.Camp.Definitions;

namespace KingdomZombies.Core.Camp.Guards;

/// <summary>
/// One guard post in world subunits: the post x on the ground, the body offset of the archer from the post, the height
/// of the archer's feet above the ground and the profile.
/// </summary>
internal sealed record GuardMount
{
    internal GuardMount(string slotId, string structureId, decimal postX, decimal bodyX, decimal feetY,
            GuardProfile profile)
    {
        SlotId = slotId;
        StructureId = structureId;
        PostX = postX;
        BodyX = bodyX;
        FeetY = feetY;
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

    /// <summary>Gets the height of the archer's feet above the ground in subunits.</summary>
    internal decimal FeetY { get; }

    /// <summary>Gets the DT-11 range, damage and interval of the slot.</summary>
    internal GuardProfile Profile { get; }
}
