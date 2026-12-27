using System;
using System.Collections.Immutable;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>What surrounds a cloth in one short step of time.</summary>
internal sealed record ClothStep
{
    /// <summary>Gets the length of the step.</summary>
    internal required float Seconds { get; init; }

    /// <summary>Gets the time of the world, which the wind follows.</summary>
    internal required double Time { get; init; }

    /// <summary>Gets the place of the cloth's origin in the world, in units.</summary>
    internal Vector2 Origin { get; init; }

    /// <summary>Gets the side the cloth is drawn to: with -1 its x runs to the left of the world.</summary>
    internal int Facing { get; init; } = 1;

    /// <summary>Gets who brushes against the cloth.</summary>
    internal ImmutableArray<ClothBody> Bodies { get; init; } = [];

    /// <summary>Gets how fast the cloth is pulled through the air, in units per second; it then beats harder.</summary>
    internal float Rush { get; init; }

    /// <summary>Gets the lowest place a point can fall to.</summary>
    internal float Floor { get; init; } = float.PositiveInfinity;

    /// <summary>Gets how far to the front of its place in the uppermost row a point can swing.</summary>
    internal float Front { get; init; } = float.PositiveInfinity;

    /// <summary>
    /// Divides the time of a frame into short steps. The time beyond <see cref="LongestFrame"/> is left out: after a
    /// long stop a cloth goes on from where it was instead of catching up.
    /// </summary>
    internal static (int Count, float Seconds) Divide(double seconds)
    {
        double time = Math.Clamp(value: seconds, min: 0, max: LongestFrame);
        int count = (int)Math.Ceiling(a: (time / LongestStep) - 0.001);
        return count <= 0 ? (0, 0) : (count, (float)(time / count));
    }

    private const double LongestStep = 1 / 120.0;
    private const double LongestFrame = 0.1;
}
