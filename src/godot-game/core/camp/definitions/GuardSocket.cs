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
    internal int Facing { get; }
    internal PixelPoint ProjectileOriginPixels { get; }
}
