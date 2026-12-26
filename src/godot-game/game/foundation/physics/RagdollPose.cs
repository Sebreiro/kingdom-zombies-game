using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// How a body lies or stands: the place of the hips from the feet of the figure, and the turn of each bone of
/// <see cref="RagdollBone.All"/> against the bone it hangs on, in radians.
/// </summary>
internal sealed record RagdollPose
{
    internal RagdollPose(double x, double y, ImmutableArray<double> turns)
    {
        (X, Y, Turns) = (x, y, turns);
    }

    internal double X { get; }
    internal double Y { get; init; }
    internal ImmutableArray<double> Turns { get; }
}
