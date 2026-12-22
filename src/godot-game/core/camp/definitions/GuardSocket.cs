namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One tower guard socket in authored assembly pixels.</summary>
internal sealed record GuardSocket
{
    internal GuardSocket(string id, PixelPoint positionPixels, decimal phase, int facing,
            PixelPoint projectileOriginPixels)
    {
        Id = id;
        PositionPixels = positionPixels;
        Phase = phase;
        Facing = facing;
        ProjectileOriginPixels = projectileOriginPixels;
    }

    internal string Id { get; }
    internal PixelPoint PositionPixels { get; }
    internal decimal Phase { get; }

    /// <summary>Gets the way the archer looks without a target. Only the presentation reads it.</summary>
    internal int Facing { get; }

    /// <summary>
    /// Gets the authored bow offset of the DT-11 guard sprite. It no longer moves the release: a camp archer releases
    /// at the height of every character (specification 17.4).
    /// </summary>
    internal PixelPoint ProjectileOriginPixels { get; }
}
