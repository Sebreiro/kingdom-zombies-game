using System;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// One motion with a constant horizontal speed and a constant vertical acceleration, in subunits and run-clock
/// milliseconds. It describes an arrow, a walking or jumping body and, as the difference of the two, an arrow seen
/// from a moving body; the difference is a motion of the same kind. Box contacts are exact for the parabola.
/// </summary>
internal sealed record Trajectory
{
    internal Trajectory(decimal start, (decimal x, decimal y) position, (decimal x, decimal y) velocity,
            decimal acceleration)
    {
        Start = start;
        Position = position;
        Velocity = velocity;
        Acceleration = acceleration;
    }

    /// <summary>Gets the time at which <see cref="Position"/> and <see cref="Velocity"/> hold.</summary>
    internal decimal Start { get; }

    internal (decimal x, decimal y) Position { get; }
    internal (decimal x, decimal y) Velocity { get; }

    /// <summary>Gets the constant vertical acceleration; gravity makes it negative.</summary>
    internal decimal Acceleration { get; }

    internal (decimal x, decimal y) At(decimal now)
    {
        decimal elapsed = now - Start;
        return (Position.x + elapsed * Velocity.x,
                Position.y + elapsed * (Velocity.y + elapsed * Acceleration / 2));
    }

    internal (decimal x, decimal y) VelocityAt(decimal now)
    {
        return (Velocity.x, Velocity.y + (now - Start) * Acceleration);
    }

    /// <summary>Gets this motion as seen from another moving body, starting at the same time as this one.</summary>
    internal Trajectory SeenFrom(Trajectory body)
    {
        (decimal x, decimal y) at = body.At(now: Start);
        (decimal x, decimal y) moving = body.VelocityAt(now: Start);
        return new Trajectory(start: Start, position: (Position.x - at.x, Position.y - at.y),
                velocity: (Velocity.x - moving.x, Velocity.y - moving.y),
                acceleration: Acceleration - body.Acceleration);
    }

    /// <summary>
    /// Finds the first time in a closed interval at which the motion lies in a closed box, or null. The time comes
    /// from the start of the motion and is rounded to six decimals, so splitting an interval does not change it.
    /// </summary>
    internal decimal? Enters((decimal left, decimal bottom, decimal right, decimal top) bounds, decimal from,
            decimal to)
    {
        if (to < from || Across(left: bounds.left, right: bounds.right, from: from, to: to) is not { } span)
        {
            return null;
        }

        decimal height = At(now: span.from).y;
        decimal? contact = height >= bounds.bottom && height <= bounds.top ? span.from
                : Reaches(level: height < bounds.bottom ? bounds.bottom : bounds.top, after: span.from,
                        to: span.to);
        return contact is { } at && at <= span.to
                ? Math.Clamp(value: decimal.Round(d: at, decimals: 6), min: from, max: to) : null;
    }

    /// <summary>Gets the square root of a value that is not negative, exact to the decimal precision.</summary>
    internal static decimal SquareRoot(decimal value)
    {
        if (value == 0)
        {
            return 0;
        }

        decimal root = (decimal)Math.Sqrt(d: (double)value);
        return (root + value / root) / 2;
    }

    /// <summary>Clips a closed interval to the time that the motion spends between two vertical lines.</summary>
    private (decimal from, decimal to)? Across(decimal left, decimal right, decimal from, decimal to)
    {
        if (Velocity.x == 0)
        {
            return Position.x >= left && Position.x <= right ? (from, to) : null;
        }

        decimal first = After(way: (Velocity.x > 0 ? left : right) - Position.x, speed: Velocity.x, from: from,
                to: to);
        decimal last = After(way: (Velocity.x > 0 ? right : left) - Position.x, speed: Velocity.x, from: from, to: to);
        decimal entered = Math.Max(val1: from, val2: first);
        decimal leaves = Math.Min(val1: to, val2: last);
        return entered <= leaves ? (entered, leaves) : null;
    }

    /// <summary>
    /// Finds the first time after a moment at which the motion reaches a height it does not have at that moment. The
    /// two roots come from the numerically stable form, which also covers a motion without acceleration. A moment
    /// after the end of the interval may be any later one.
    /// </summary>
    private decimal? Reaches(decimal level, decimal after, decimal to)
    {
        decimal rise = Position.y - level;
        decimal square = Velocity.y * Velocity.y - 2 * Acceleration * rise;
        if (square < 0)
        {
            return null;
        }

        decimal root = SquareRoot(value: square);
        decimal sum = Velocity.y < 0 ? root - Velocity.y : -root - Velocity.y;
        decimal? one = Acceleration == 0 ? null : After(way: sum, speed: Acceleration, from: after, to: to);
        decimal? other = sum == 0 ? null : After(way: 2 * rise, speed: sum, from: after, to: to);
        return one > after && (other is null || other <= after || one <= other) ? one
                : other > after ? other : null;
    }

    /// <summary>
    /// Gets the moment at which a way ends that is covered at this speed from the start of the motion on. A tiny speed
    /// can give a time that no number holds. Such a moment lies outside the interval, and the result is then another
    /// moment outside it on the same side.
    /// </summary>
    private decimal After(decimal way, decimal speed, decimal from, decimal to)
    {
        if (Math.Abs(value: speed) < 1)
        {
            decimal limit = 1 + Math.Max(val1: Math.Abs(value: from - Start), val2: Math.Abs(value: to - Start));
            if (Math.Abs(value: way) > Math.Abs(value: speed) * limit)
            {
                return way > 0 == speed > 0 ? Start + limit : Start - limit;
            }
        }

        return Start + way / speed;
    }
}
