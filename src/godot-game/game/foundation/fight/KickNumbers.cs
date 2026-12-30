namespace KingdomZombies.Foundation.Fight;

/// <summary>How a hit moves the drawn world for a moment.</summary>
internal sealed record KickNumbers
{
    /// <summary>Gets how far the strongest kick moves the picture, in pixels of the screen.</summary>
    internal required double Pixels { get; init; }

    /// <summary>Gets how long a kick lasts.</summary>
    internal required double Length { get; init; }

    /// <summary>Gets up to which distance from the own survivor a kick has its full strength, in units.</summary>
    internal required double FullRange { get; init; }

    /// <summary>Gets the distance from which on there is no kick.</summary>
    internal required double Range { get; init; }
}
