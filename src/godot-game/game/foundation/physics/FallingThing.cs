using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// One stiff thing that falls: a weapon that leaves a dead hand or an item that somebody drops. Its shape is the
/// outline of its picture, so what lies on the ground is what the player sees of it.
/// </summary>
internal sealed class FallingThing
{
    /// <summary>
    /// The outline is given in the pixels of the picture. The place and the angle say where the point (0, 0) of the
    /// picture is and how it is turned.
    /// </summary>
    internal FallingThing(IReadOnlyList<(double x, double y)> outline, double x, double y, double angle,
            (double x, double y) speed, double spin, double ground)
    {
        _middle = (outline.Average(selector: point => point.x), outline.Average(selector: point => point.y));
        double spread = outline.Average(selector: point => Square(value: point.x - _middle.x)
                + Square(value: point.y - _middle.y));
        (double sin, double cos) = Math.SinCos(x: angle);
        _body = new RigidBody(mass: 1, inertia: Math.Max(val1: Smallest, val2: spread / 2),
                x: x + (_middle.x * cos) - (_middle.y * sin), y: y + (_middle.x * sin) + (_middle.y * cos),
                angle: angle);
        _body.Launch(speedX: speed.x, speedY: speed.y, spin: spin);
        ImmutableArray<GroundContact> spots = [.. outline.Select(selector: point => new GroundContact(body: 0,
                x: point.x - _middle.x, y: point.y - _middle.y, radius: 0))];
        _fall = new FallingBodies(bodies: [_body], joints: [], contacts: spots, rules: FallRules.Thing,
                ground: ground);
    }

    /// <summary>Gets whether the thing lies still for good.</summary>
    internal bool Stopped => _fall.Stopped;

    /// <summary>Gets how the picture is turned.</summary>
    internal double Angle => _body.Angle;

    /// <summary>Gets where the point (0, 0) of the picture is.</summary>
    internal (double x, double y) Place => _body.At(x: -_middle.x, y: -_middle.y);

    internal void Advance(double seconds)
    {
        _fall.Advance(seconds: seconds);
    }

    internal void Settle()
    {
        _fall.Settle();
    }

    private const double Smallest = 12;

    private readonly (double x, double y) _middle;
    private readonly RigidBody _body;
    private readonly FallingBodies _fall;

    private static double Square(double value)
    {
        return value * value;
    }
}
