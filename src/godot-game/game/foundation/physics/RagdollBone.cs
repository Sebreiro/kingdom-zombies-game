using System;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// One bone of a ragdoll: its name in the rig, the index of the bone it hangs on, its share of the weight, how far it
/// bends in degrees, how strongly the muscles hold it at first and how strongly it straightens later, whether it only
/// follows, whether it straightens only in a body on its face, and how well its flesh grips the ground; arms and legs
/// grip less and slide away later. The bends have the signs of the rig, which looks to the right: a trunk that leans
/// forward turns clockwise, and an arm or a leg that swings forward turns the other way.
/// </summary>
internal sealed record RagdollBone
{
    /// <summary>Gets the bones that fall. A bone comes after the one it hangs on.</summary>
    internal static ImmutableArray<RagdollBone> All { get; } =
    [
        new() { Name = "Hips", Parent = -1, Weight = 14, Least = 0, Most = 0, Hold = 0 },
        new() { Name = "Spine", Parent = 0, Weight = 12, Least = -18, Most = 32, Hold = 40 },
        new() { Name = "Chest", Parent = 1, Weight = 19, Least = -14, Most = 26, Hold = 40 },
        new() { Name = "Neck", Parent = 2, Weight = 4, Least = -24, Most = 28, Hold = 10 },
        new() { Name = "Head", Parent = 3, Weight = 7, Least = -30, Most = 34, Hold = 10 },
        new() { Name = "ArmFrontUpper", Parent = 2, Weight = 4, Least = -175, Most = 65, Hold = 4, Follows = true,
            Grip = 0.4 },
        new() { Name = "ArmFrontLower", Parent = 5, Weight = 3, Least = -140, Most = -8, Hold = 4, Grip = 0.4 },
        new() { Name = "HandFront", Parent = 6, Weight = 1.5, Least = -45, Most = 45, Hold = 8, Grip = 0.4 },
        new() { Name = "ArmBackUpper", Parent = 2, Weight = 4, Least = -175, Most = 65, Hold = 4, Follows = true,
            Grip = 0.4 },
        new() { Name = "ArmBackLower", Parent = 8, Weight = 3, Least = -140, Most = -8, Hold = 4, Grip = 0.4 },
        new() { Name = "HandBack", Parent = 9, Weight = 1.5, Least = -45, Most = 45, Hold = 8, Grip = 0.4 },
        new() { Name = "LegFrontUpper", Parent = 0, Weight = 9, Least = -140, Most = 22, Hold = 25, Stretch = 2.4e6,
            Prone = true, Grip = 0.3 },
        new() { Name = "LegFrontLower", Parent = 11, Weight = 5, Least = 2, Most = 130, Hold = 25, Stretch = 1e6,
            Grip = 0.3 },
        new() { Name = "FootFront", Parent = 12, Weight = 2, Least = -20, Most = 55, Hold = 15, Grip = 0.3 },
        new() { Name = "LegBackUpper", Parent = 0, Weight = 9, Least = -140, Most = 22, Hold = 25, Stretch = 2.4e6,
            Prone = true, Grip = 0.3 },
        new() { Name = "LegBackLower", Parent = 14, Weight = 5, Least = 2, Most = 130, Hold = 25, Stretch = 1e6,
            Grip = 0.3 },
        new() { Name = "FootBack", Parent = 15, Weight = 2, Least = -20, Most = 55, Hold = 15, Grip = 0.3 },
    ];

    internal required string Name { get; init; }
    internal required int Parent { get; init; }
    internal required double Weight { get; init; }
    internal required double Least { get; init; }
    internal required double Most { get; init; }
    internal required double Hold { get; init; }
    internal double Stretch { get; init; }
    internal bool Follows { get; init; }
    internal bool Prone { get; init; }
    internal double Grip { get; init; } = 1;

    /// <summary>Gets the least bend in radians.</summary>
    internal double From => double.DegreesToRadians(degrees: Least);

    /// <summary>Gets the most bend in radians.</summary>
    internal double To => double.DegreesToRadians(degrees: Most);

    /// <summary>
    /// Gets a bend as the one of its whole turns that is nearest to the middle of the limits: a rig may store an arm
    /// that points up as half a turn to either side.
    /// </summary>
    internal double Nearest(double bend)
    {
        double middle = (From + To) / 2;
        return middle + Math.IEEERemainder(x: bend - middle, y: 2 * Math.PI);
    }
}
