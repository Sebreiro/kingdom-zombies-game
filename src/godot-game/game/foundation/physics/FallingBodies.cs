using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// Computes how tied or single bodies fall on level ground, in fixed steps of the time it is given. The same start
/// gives the same fall on every machine. The bodies meet only the ground and never each other, so nothing comes to
/// rest on top of something that later goes away. When all of them lie still, or have been on the ground for
/// <see cref="LongestOnGround"/>, the physics stops for good: from then on nothing moves any more, and the lowest spot
/// is exactly on the ground.
/// </summary>
internal sealed class FallingBodies
{
    /// <summary>The seconds on the ground after which the physics stops, whatever still moves.</summary>
    internal const double LongestOnGround = 4;

    /// <summary>The ground is a height, and heights grow downward.</summary>
    internal FallingBodies(ImmutableArray<RigidBody> bodies, ImmutableArray<RigidJoint> joints,
            ImmutableArray<GroundContact> contacts, FallRules rules, double ground)
    {
        Bodies = bodies;
        _contacts = contacts;
        _rules = rules;
        _ground = ground;
        _joints = [.. joints.Select(selector: joint => new JointSolver(joint: joint, parent: bodies[joint.Parent],
                child: bodies[joint.Child]))];
        _sunk = [.. contacts.Select(selector: contact => Math.Max(val1: 0, val2: Depth(contact: contact)))];
        _pressed = new double[contacts.Length];
        _speeds = new double[contacts.Length];
    }

    internal ImmutableArray<RigidBody> Bodies { get; }

    /// <summary>Gets whether the physics has stopped for good.</summary>
    internal bool Stopped { get; private set; }

    /// <summary>Gets the seconds since the start.</summary>
    internal double Seconds { get; private set; }

    /// <summary>Moves on by some seconds. What is left of the last step is added to the next time.</summary>
    internal void Advance(double seconds)
    {
        _left += Math.Max(val1: 0, val2: seconds);
        while (!Stopped && _left >= Step)
        {
            _left -= Step;
            Move();
        }
    }

    /// <summary>Lets everything fall and come to rest at once.</summary>
    internal void Settle()
    {
        while (!Stopped)
        {
            Move();
        }
    }

    /// <summary>Gets how far the lowest spot is above the ground; less than zero when it is in it.</summary>
    internal double Gap()
    {
        return -_contacts.Max(selector: Depth);
    }

    private const double Step = 1 / 480.0;

    /// <summary>
    /// The pull of the earth. A character is 256 pixels tall, so this is about twice the real one: a fall takes half a
    /// second, as long as the fall that the sound of a body was made for.
    /// </summary>
    private const double Gravity = 2600;

    /// <summary>The speed of a hit below which nothing bounces, so that a thing at rest does not tremble.</summary>
    private const double SoftHit = 90;

    /// <summary>How fast a spot comes out of the ground that was in it at the start, in pixels in a second.</summary>
    private const double RiseRate = 60;

    /// <summary>
    /// Everything lies still when no body has left its place by more than this, or turned by more than the rules allow,
    /// for that many seconds: a movement too small to see, or a part that trembles between two others, does not keep
    /// the physics awake.
    /// </summary>
    private const double StillPixels = 2;
    private const double StillSeconds = 0.25;

    /// <summary>How near the ground a corner counts as lying on it, in pixels.</summary>
    private const double Near = 1;

    /// <summary>The seconds on the ground after which the last movement is taken out more and more.</summary>
    private const double CalmAfter = 2;

    /// <summary>The second from which some spots lose their grip, and the time until it is gone.</summary>
    private const double SlipFrom = 0.4;
    private const double SlipOver = 0.5;

    /// <summary>No fall is longer; it only guards against a start without end.</summary>
    private const double LongestFall = 20;

    private readonly ImmutableArray<GroundContact> _contacts;
    private readonly ImmutableArray<JointSolver> _joints;
    private readonly FallRules _rules;
    private readonly double _ground;

    /// <summary>How deep each spot may still be in the ground because it started there.</summary>
    private readonly double[] _sunk;

    /// <summary>How strongly the ground pressed against each spot in this step, and its speed before.</summary>
    private readonly double[] _pressed;
    private readonly double[] _speeds;
    private double _left;
    private double _grounded;
    private double _still;

    private void Move()
    {
        Seconds += Step;
        for (int index = 0; index < _contacts.Length; index++)
        {
            GroundContact contact = _contacts[index];
            RigidBody body = Bodies[contact.Body];
            _speeds[index] = body.SpeedY + (body.Spin * (body.At(x: contact.X, y: contact.Y).x - body.X));
            _sunk[index] = Math.Max(val1: 0, val2: _sunk[index] - (RiseRate * Step));
        }

        foreach (RigidBody body in Bodies)
        {
            body.Fly(seconds: Step, gravity: Gravity);
        }

        foreach (JointSolver joint in _joints)
        {
            joint.Solve(seconds: Seconds, step: Step);
        }

        bool touches = false;
        for (int index = 0; index < _contacts.Length; index++)
        {
            touches |= Press(index: index);
        }

        foreach (RigidBody body in Bodies)
        {
            body.Measure(seconds: Step);
        }

        Bounce();
        Calm(touches: touches);
    }

    private double Depth(GroundContact contact)
    {
        return Bodies[contact.Body].At(x: contact.X, y: contact.Y).y + contact.Radius - _ground;
    }

    /// <summary>
    /// Lifts a spot out of the ground and holds it against sliding as well as that pressure allows. Gets whether it
    /// touched.
    /// </summary>
    private bool Press(int index)
    {
        GroundContact contact = _contacts[index];
        RigidBody body = Bodies[contact.Body];
        double depth = Depth(contact: contact) - _sunk[index];
        _pressed[index] = 0;
        if (depth <= 0)
        {
            return false;
        }

        (double x, double y) spot = body.At(x: contact.X, y: contact.Y);
        double armX = spot.x - body.X;
        double armY = spot.y + contact.Radius - body.Y;
        double up = depth / (body.Lightness + (armX * armX * body.Ease));
        body.Push(x: 0, y: -up, armX: armX, armY: armY);
        _pressed[index] = up;
        double slip = contact.Slips ? Math.Clamp(value: (Seconds - SlipFrom) / SlipOver, min: 0, max: 1) : 0;
        double most = _rules.Grip * contact.Grip * (1 - slip) * up;
        double hold = Math.Clamp(value: body.Slid(x: contact.X, y: contact.Y)
                / (body.Lightness + (armY * armY * body.Ease)), min: -most, max: most);
        body.Push(x: -hold, y: 0, armX: armX, armY: armY);
        return true;
    }

    /// <summary>Gives back a share of the speed to every spot that hit the ground hard.</summary>
    private void Bounce()
    {
        for (int index = 0; index < _contacts.Length; index++)
        {
            if (_pressed[index] <= 0 || _speeds[index] < SoftHit)
            {
                continue;
            }

            GroundContact contact = _contacts[index];
            RigidBody body = Bodies[contact.Body];
            double arm = body.At(x: contact.X, y: contact.Y).x - body.X;
            double now = body.SpeedY + (body.Spin * arm);
            double wanted = -_rules.Bounce * _speeds[index];
            if (now > wanted)
            {
                body.Kick(up: (now - wanted) / (body.Lightness + (arm * arm * body.Ease)), armX: arm);
            }
        }
    }

    /// <summary>
    /// Slows everything down, on the ground more and more, and stops the physics when all of it is still.
    /// </summary>
    private void Calm(bool touches)
    {
        _grounded += touches ? Step : 0;
        double late = touches ? Math.Max(val1: 0, val2: _grounded - CalmAfter) * 8 : 0;
        double slow = Math.Min(val1: 1, val2: (_rules.Drag + late) * Step);
        foreach (JointSolver joint in _joints)
        {
            joint.Slow(seconds: Seconds, step: Step);
        }

        foreach (RigidBody body in Bodies)
        {
            body.Slow(sideways: slow, down: late * Step, spin: slow);
        }

        Watch(touches: touches);
        if (_still >= StillSeconds || _grounded >= LongestOnGround || Seconds >= LongestFall)
        {
            Stop();
        }
    }

    /// <summary>Counts how long nothing has moved, and starts anew from the place of a body that did.</summary>
    private void Watch(bool touches)
    {
        _still += Step;
        foreach (RigidBody body in Bodies)
        {
            if (!touches || !body.Stays(pixels: StillPixels, turn: _rules.Still))
            {
                _still = 0;
                break;
            }
        }

        if (_still > 0 && Balances())
        {
            _still = 0;
        }

        if (_still == 0)
        {
            foreach (RigidBody body in Bodies)
            {
                body.Mark();
            }
        }
    }

    /// <summary>
    /// Gets whether a single thing stands on one corner. At the tipping point it hardly moves for a moment, but it is
    /// about to fall to one side.
    /// </summary>
    private bool Balances()
    {
        return Bodies.Length == 1 && _contacts.Count(predicate: contact => Depth(contact: contact) > -Near) < 2;
    }

    private void Stop()
    {
        Stopped = true;
        double lower = Gap();
        foreach (RigidBody body in Bodies)
        {
            body.Rest(lower: lower);
        }
    }
}
