using System;
using System.Runtime.InteropServices;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// What a zombie goes for: a building between its two sides or a person at one place, in world coordinates.
/// </summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct ZombieGoal
{
    internal ZombieGoal(string id, decimal left, decimal right)
    {
        Id = id;
        Left = left;
        Right = right;
    }

    internal string Id { get; }
    internal decimal Left { get; }
    internal decimal Right { get; }

    /// <summary>Gets the way from the place to the goal, or 0 for a place inside it.</summary>
    internal int DirectionFrom(decimal x)
    {
        return x > Right ? -1 : x < Left ? 1 : 0;
    }

    /// <summary>Gets the point of the goal that is nearest to the place.</summary>
    internal decimal FaceFrom(decimal x)
    {
        return Math.Clamp(value: x, min: Left, max: Right);
    }
}
