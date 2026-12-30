using System;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Moves the drawn world a few pixels against a blow and lets it come back at once. It gives only an offset: the camera
/// itself never knows of it, so nothing that reads the camera changes. It runs on the clock of the machine, because a
/// kick must end also when the game stands still.
/// </summary>
internal sealed class CameraKick
{
    internal CameraKick(KickNumbers numbers)
    {
        _numbers = numbers;
    }

    /// <summary>Gets or sets whether the world moves. Without it every offset is 0 at once.</summary>
    internal bool On { get; set; } = true;

    /// <summary>
    /// Starts a kick. The way is the direction of the blow with a greater Y downwards, the strength goes from 0 to 1,
    /// and the distance is how far the own survivor is in units. While a stronger kick still moves the picture a weaker
    /// one does nothing, and kicks never add up, so a crowd cannot shake the picture away. The world never sinks: the
    /// hills behind it end at the ground line, and the sky would show as a pale line under them.
    /// </summary>
    internal void Kick((double x, double y) way, double strength, double distance, double now)
    {
        double size = Math.Sqrt(d: (way.x * way.x) + (way.y * way.y));
        double near = FightRange.Share(distance: distance, full: _numbers.FullRange, none: _numbers.Range);
        double reach = _numbers.Pixels * Math.Clamp(value: strength, min: 0, max: 1) * near;
        (double x, double y) = Offset(now: now);
        if (!On || size <= 0 || !double.IsFinite(d: size) || !(reach > Math.Sqrt(d: (x * x) + (y * y))))
        {
            return;
        }

        _from = (-way.x / size * reach, Math.Min(val1: 0, val2: -way.y / size * reach));
        _at = now;
    }

    /// <summary>
    /// Gets when a kick starts on the clock of the machine. The clock and the run time are those of the frame before
    /// the hit. When the run time jumps, as on a guest after a stall, the kick still starts within about one frame.
    /// </summary>
    internal static double Start(double now, double at, double? elapsed)
    {
        return now + Math.Min(val1: at - (elapsed ?? at), val2: FrameMilliseconds);
    }

    /// <summary>Gets how far the drawn world is moved now, in pixels of the screen.</summary>
    internal (double x, double y) Offset(double now)
    {
        double left = 1 - ((now - _at) / _numbers.Length);
        return On && left is > 0 and <= 1 ? (_from.x * left * left, _from.y * left * left) : (0, 0);
    }

    internal void Clear()
    {
        _at = double.NegativeInfinity;
    }

    /// <summary>A long frame, and the time between two states of a large world on a guest.</summary>
    private const double FrameMilliseconds = 50;

    private readonly KickNumbers _numbers;
    private (double x, double y) _from;
    private double _at = double.NegativeInfinity;
}
