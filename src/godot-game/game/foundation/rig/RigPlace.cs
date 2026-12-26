namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The item that fell out of a hand, and where the zero point of its picture lies and how it is turned.
/// </summary>
internal sealed record RigPlace
{
    internal required string Item { get; init; }
    internal required double X { get; init; }
    internal required double Y { get; init; }
    internal required double Angle { get; init; }
}
