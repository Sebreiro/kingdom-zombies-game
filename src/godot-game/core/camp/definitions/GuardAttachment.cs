namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One main-building guard attachment in authored assembly pixels.</summary>
internal sealed record GuardAttachment
{
    internal GuardAttachment(string id, PixelPoint positionPixels, decimal phase)
    {
        Id = id;
        PositionPixels = positionPixels;
        Phase = phase;
    }

    internal string Id { get; }
    internal PixelPoint PositionPixels { get; }
    internal decimal Phase { get; }
}
