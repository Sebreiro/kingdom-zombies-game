namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// Ties a part to another one at a point, as an elbow ties the forearm to the upper arm. The bodies are named by their
/// index and the point is given from the centre of each. The part bends against the other one from the least to the
/// most angle. The hold says how strongly the muscles still keep the bend of the first moment, and the stretch how
/// strongly the joint straightens later, so that a body does not stay sitting or on its knees. A child that only
/// follows never pushes back: a limp arm gives way under the body instead of propping it up.
/// </summary>
internal sealed record RigidJoint
{
    internal required int Parent { get; init; }
    internal required int Child { get; init; }
    internal required (double x, double y) OnParent { get; init; }
    internal required (double x, double y) OnChild { get; init; }
    internal required double Least { get; init; }
    internal required double Most { get; init; }
    internal required double Hold { get; init; }
    internal required double Stretch { get; init; }
    internal required bool Follows { get; init; }

    /// <summary>Gets whether the joint straightens only while the body lies on its face.</summary>
    internal required bool Prone { get; init; }
}
