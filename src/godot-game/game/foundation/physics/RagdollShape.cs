using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// The measures of one body for its fall: where each bone of <see cref="RagdollBone.All"/> hangs on the one before it,
/// and the round spots of the flesh around the bones. A spot is given from the joint of its bone.
/// </summary>
internal sealed class RagdollShape
{
    internal RagdollShape(ImmutableArray<(double x, double y)> joints, ImmutableArray<GroundContact> spots)
    {
        Joints = joints;
        Spots = spots;
        Centres = [.. RagdollBone.All.Select(selector: (_, index) => Centre(index: index))];
    }

    /// <summary>Gets where each bone hangs, from the joint of the bone that carries it.</summary>
    internal ImmutableArray<(double x, double y)> Joints { get; }

    internal ImmutableArray<GroundContact> Spots { get; }

    /// <summary>Gets the centre of the weight of each bone from its joint.</summary>
    internal ImmutableArray<(double x, double y)> Centres { get; }

    /// <summary>Gets how hard it is to turn a bone around its centre.</summary>
    internal double Inertia(int index)
    {
        (double x, double y) half = Centres[index];
        double thick = Spots.Where(predicate: spot => spot.Body == index).Select(selector: spot => spot.Radius)
                .DefaultIfEmpty(defaultValue: Thin).Max();
        double length = 4 * ((half.x * half.x) + (half.y * half.y));
        return RagdollBone.All[index].Weight * ((length / 12) + (Math.Max(val1: Thin, val2: thick)
                * Math.Max(val1: Thin, val2: thick) / 2));
    }

    private const double Thin = 16;

    /// <summary>
    /// Finds the middle of a bone: half the way to the bone that goes on from it, or between the spots of a head, a
    /// hand and a foot.
    /// </summary>
    private (double x, double y) Centre(int index)
    {
        int next = index switch
        {
            <= 3 => index + 1,
            5 or 6 or 8 or 9 or 11 or 12 or 14 or 15 => index + 1,
            _ => -1,
        };
        if (next >= 0)
        {
            return (Joints[next].x / 2, Joints[next].y / 2);
        }

        GroundContact[] spots = [.. Spots.Where(predicate: spot => spot.Body == index)];
        return spots.Length == 0 ? (0, 0) : (spots.Average(selector: spot => spot.X),
                spots.Average(selector: spot => spot.Y));
    }
}
