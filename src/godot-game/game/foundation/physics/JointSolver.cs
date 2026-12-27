using System;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// Keeps two bodies together at their joint and its bend within the limits. A joint that starts outside its limits is
/// led back in over a moment instead of being snapped, and the muscles let go of the first pose in about the same
/// time.
/// </summary>
internal sealed class JointSolver
{
    internal JointSolver(RigidJoint joint, RigidBody parent, RigidBody child)
    {
        _joint = joint;
        _parent = parent;
        _child = child;
        _start = child.Angle - parent.Angle;
        _parentEase = joint.Follows ? 0 : parent.Ease;
    }

    /// <summary>Brings the ends of the joint together and turns the bend back into its limits.</summary>
    internal void Solve(double seconds, double step)
    {
        Bend(seconds: seconds, step: step);
        (double x, double y) one = _parent.At(x: _joint.OnParent.x, y: _joint.OnParent.y);
        (double x, double y) other = _child.At(x: _joint.OnChild.x, y: _joint.OnChild.y);
        (double x, double y) apart = (one.x - other.x, one.y - other.y);
        double distance = Math.Sqrt(d: (apart.x * apart.x) + (apart.y * apart.y));
        if (distance < 1e-9)
        {
            return;
        }

        (double x, double y) along = (apart.x / distance, apart.y / distance);
        (double x, double y) armOne = (one.x - _parent.X, one.y - _parent.Y);
        (double x, double y) armOther = (other.x - _child.X, other.y - _child.Y);
        double push = distance / ((_joint.Follows ? 0 : Yield(body: _parent, arm: armOne, along: along))
                + Yield(body: _child, arm: armOther, along: along));
        if (!_joint.Follows)
        {
            _parent.Push(x: -along.x * push, y: -along.y * push, armX: armOne.x, armY: armOne.y);
        }

        _child.Push(x: along.x * push, y: along.y * push, armX: armOther.x, armY: armOther.y);
    }

    /// <summary>
    /// Takes a share out of the speed of the bend, as flesh does. Later on it takes more, and it straightens the knees
    /// and the hips: a real leg would tip over to the side, which a view from the side cannot show. The hips straighten
    /// only while the body lies on its face, because on its back they would rise instead.
    /// </summary>
    internal void Slow(double seconds, double step)
    {
        double late = Math.Clamp(value: (seconds - StretchFrom) / StretchOver, min: 0, max: 1);
        double spin = (_child.Spin - _parent.Spin)
                * Math.Min(val1: 1, val2: Stiffness * (1 + (Weariness * late)) * step) / (_parentEase + _child.Ease);
        double prone = _joint.Prone ? Math.Clamp(value: 2 * Math.Sin(a: _parent.Angle), min: 0, max: 1) : 1;
        spin += (_child.Angle - _parent.Angle) * _joint.Stretch * prone * late * step;
        _parent.Twist(spin: spin * _parentEase);
        _child.Twist(spin: -spin * _child.Ease);
    }

    /// <summary>The share of the speed of a bend that is lost in a second, and how much more of it later.</summary>
    private const double Stiffness = 9;
    private const double Weariness = 3;

    /// <summary>
    /// The second from which the joints straighten, and the time until they do it with all their force.
    /// </summary>
    private const double StretchFrom = 0.5;
    private const double StretchOver = 0.5;

    /// <summary>The seconds in which the muscles let go and a bend outside the limits comes back into them.</summary>
    private const double LetGo = 0.3;

    private readonly RigidJoint _joint;
    private readonly RigidBody _parent;
    private readonly RigidBody _child;
    private readonly double _start;
    private readonly double _parentEase;

    private static double Yield(RigidBody body, (double x, double y) arm, (double x, double y) along)
    {
        double lever = (arm.x * along.y) - (arm.y * along.x);
        return body.Lightness + (lever * lever * body.Ease);
    }

    private void Bend(double seconds, double step)
    {
        double gone = Math.Min(val1: 1, val2: seconds / LetGo);
        double least = _joint.Least + (Math.Min(val1: 0, val2: _start - _joint.Least) * (1 - gone));
        double most = _joint.Most + (Math.Max(val1: 0, val2: _start - _joint.Most) * (1 - gone));
        double bend = _child.Angle - _parent.Angle;
        double back = bend < least ? least - bend : bend > most ? most - bend : 0;
        double hold = _joint.Hold * (1 - gone) * step;
        if (back == 0 && hold > 0)
        {
            back = (_start - bend) * Math.Min(val1: 1, val2: hold);
        }

        double turn = back / (_parentEase + _child.Ease);
        _parent.Turn(angle: -turn * _parentEase);
        _child.Turn(angle: turn * _child.Ease);
    }
}
