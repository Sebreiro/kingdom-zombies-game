using System;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// One stiff part that moves and turns in the plane of the picture. Lengths are pixels of a character rig, x is to the
/// right and y is down, angles are radians and grow clockwise, and times are seconds. The place is that of the centre
/// of mass.
/// </summary>
internal sealed class RigidBody
{
    internal RigidBody(double mass, double inertia, double x, double y, double angle)
    {
        Lightness = 1 / mass;
        Ease = 1 / inertia;
        (X, Y, Angle) = (x, y, angle);
        (_sin, _cos) = Math.SinCos(x: angle);
        (_lastX, _lastY, _lastAngle, _lastSin, _lastCos) = (x, y, angle, _sin, _cos);
    }

    internal double X { get; private set; }
    internal double Y { get; private set; }
    internal double Angle { get; private set; }
    internal double SpeedX { get; private set; }
    internal double SpeedY { get; private set; }
    internal double Spin { get; private set; }

    /// <summary>Gets how easily a push moves the body: one divided by its mass.</summary>
    internal double Lightness { get; }

    /// <summary>Gets how easily a push turns the body: one divided by its moment of inertia.</summary>
    internal double Ease { get; }

    internal void Launch(double speedX, double speedY, double spin)
    {
        (SpeedX, SpeedY, Spin) = (speedX, speedY, spin);
    }

    /// <summary>Gets a point of the body, given from its centre in the body's own directions.</summary>
    internal (double x, double y) At(double x, double y)
    {
        return (X + (x * _cos) - (y * _sin), Y + (x * _sin) + (y * _cos));
    }

    /// <summary>Gets how far sideways a point of the body has moved in this step.</summary>
    internal double Slid(double x, double y)
    {
        return At(x: x, y: y).x - (_lastX + (x * _lastCos) - (y * _lastSin));
    }

    /// <summary>Starts a step: the body falls and flies on for that time.</summary>
    internal void Fly(double seconds, double gravity)
    {
        (_sin, _cos) = Math.SinCos(x: Angle);
        (_lastX, _lastY, _lastAngle, _lastSin, _lastCos) = (X, Y, Angle, _sin, _cos);
        SpeedY += gravity * seconds;
        X += SpeedX * seconds;
        Y += SpeedY * seconds;
        Turn(angle: Spin * seconds);
    }

    /// <summary>
    /// Shifts the body as a push at a point would, with the point given from the centre in the world.
    /// </summary>
    internal void Push(double x, double y, double armX, double armY)
    {
        X += x * Lightness;
        Y += y * Lightness;
        Turn(angle: ((armX * y) - (armY * x)) * Ease);
    }

    /// <summary>
    /// Turns the body by a small angle. Its directions follow without a sine and a cosine of the new angle, which
    /// every step works out anew.
    /// </summary>
    internal void Turn(double angle)
    {
        Angle += angle;
        double half = angle / 2;
        double less = 2 / (1 + (half * half));
        (double cos, double sin) = (less - 1, half * less);
        (_cos, _sin) = ((_cos * cos) - (_sin * sin), (_sin * cos) + (_cos * sin));
    }

    /// <summary>
    /// Ends a step: the speeds are what the body really did in it, and never more than a fall can give.
    /// </summary>
    internal void Measure(double seconds)
    {
        SpeedX = Math.Clamp(value: (X - _lastX) / seconds, min: -Fastest, max: Fastest);
        SpeedY = Math.Clamp(value: (Y - _lastY) / seconds, min: -Fastest, max: Fastest);
        Spin = Math.Clamp(value: (Angle - _lastAngle) / seconds, min: -FastestSpin, max: FastestSpin);
    }

    /// <summary>Takes a share of the speeds away.</summary>
    internal void Slow(double sideways, double down, double spin)
    {
        SpeedX *= 1 - sideways;
        SpeedY *= 1 - down;
        Spin *= 1 - spin;
    }

    /// <summary>Changes the speeds by a blow from below at a point, given from the centre in the world.</summary>
    internal void Kick(double up, double armX)
    {
        SpeedY -= up * Lightness;
        Spin -= armX * up * Ease;
    }

    /// <summary>Remembers the place in which the body may have come to rest.</summary>
    internal void Mark()
    {
        (_markX, _markY, _markAngle) = (X, Y, Angle);
    }

    /// <summary>Gets whether the body is still near the remembered place.</summary>
    internal bool Stays(double pixels, double turn)
    {
        return Math.Abs(value: X - _markX) < pixels && Math.Abs(value: Y - _markY) < pixels
                && Math.Abs(value: Angle - _markAngle) < turn;
    }

    internal void Twist(double spin)
    {
        Spin += spin;
    }

    /// <summary>Puts the body down where it is and takes all its speed.</summary>
    internal void Rest(double lower)
    {
        Y += lower;
        (_sin, _cos) = Math.SinCos(x: Angle);
        (SpeedX, SpeedY, Spin) = (0, 0, 0);
    }

    private const double Fastest = 3000;
    private const double FastestSpin = 40;

    private double _lastX;
    private double _lastY;
    private double _lastAngle;
    private double _lastSin;
    private double _lastCos;
    private double _sin;
    private double _cos;
    private double _markX;
    private double _markY;
    private double _markAngle;
}
