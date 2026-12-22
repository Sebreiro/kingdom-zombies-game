using System;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The dots that preview the arrow's path of a drawn bow, in world subunits: evenly spaced along the path, from in
/// front of the bow to the ground. They follow <see cref="ArrowPath"/>, so the preview is the path of the shot. The
/// dots reuse their room, because they change in every frame of a draw.
/// </summary>
internal sealed class ArrowTrail
{
    /// <summary>The distance between two dots along the path.</summary>
    internal const double SpacingSubunits = 550;

    /// <summary>The path in front of the bow without dots, where the nocked arrow is.</summary>
    internal const double GapSubunits = 1300;

    /// <summary>The most dots of one path; they reach farther than the screen.</summary>
    internal const int Capacity = 128;

    /// <summary>
    /// The share of the flight that shows clearly. The rest fades, so where a far arrow comes down stays the archer's
    /// judgement.
    /// </summary>
    internal const double ClearShare = 0.65;

    /// <summary>The strength of the last dots.</summary>
    internal const double FaintStrength = 0.2;

    internal int Count { get; private set; }

    /// <summary>Gets where the arrow meets the ground; null when its life ends in the air and without a draw.</summary>
    internal (double x, double y)? Landing { get; private set; }

    /// <summary>Gets a dot and the share of the flight, from 0 to 1, that has passed there.</summary>
    internal (double x, double y, double share) this[int index] => _dots[index];

    /// <summary>Gets how clearly a dot shows, from 0 to 1.</summary>
    internal static double Strength(double share)
    {
        return share <= ClearShare ? 1
                : 1 - (1 - FaintStrength) * Math.Min(val1: 1, val2: (share - ClearShare) / (1 - ClearShare));
    }

    /// <summary>
    /// Takes the path of the draw as it is now. No dots without a draw, before the string moves and without an aim.
    /// </summary>
    internal void Follow(LocalDraw? draw, double ground)
    {
        Count = 0;
        Landing = null;
        if (draw is not { Fraction: > 0 }
                || ArrowPath.Launch(release: draw.Release, aim: draw.Aim, fraction: draw.Fraction) is not { } velocity)
        {
            return;
        }

        double end = ArrowPath.End(release: draw.Release, velocity: velocity, ground: ground);
        double last = end;
        if (end < ArrowPath.LifetimeMilliseconds)
        {
            Landing = ArrowPath.At(release: draw.Release, velocity: velocity, age: end);
            last -= SpacingSubunits / 2 / Pace(velocity: velocity, age: end);
        }

        for (double age = Later(velocity: velocity, age: 0, distance: GapSubunits); age < last && Count < Capacity;
                age = Later(velocity: velocity, age: age, distance: SpacingSubunits))
        {
            (double x, double y) = ArrowPath.At(release: draw.Release, velocity: velocity, age: age);
            _dots[Count++] = (x, y, age / end);
        }
    }

    /// <summary>The slowest pace that places dots, so the top of a steep path does not swallow them.</summary>
    private const double SlowestPace = 3;

    private readonly (double x, double y, double share)[] _dots = new (double x, double y, double share)[Capacity];

    private static double Pace((double x, double y) velocity, double age)
    {
        double fall = velocity.y - ArrowPath.Gravity * age;
        return Math.Max(val1: SlowestPace, val2: Math.Sqrt(d: velocity.x * velocity.x + fall * fall));
    }

    /// <summary>Gets the age one distance further along the path, from the pace in the middle of that step.</summary>
    private static double Later((double x, double y) velocity, double age, double distance)
    {
        double half = distance / Pace(velocity: velocity, age: age) / 2;
        return age + distance / Pace(velocity: velocity, age: age + half);
    }
}
