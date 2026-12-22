using System;

namespace KingdomZombies.Core.Combat;

/// <summary>The rules for drawing a bow: how long it takes, and how the draw decides the launch speed.</summary>
internal sealed record BowDrawDefinition
{
    internal BowDrawDefinition(decimal duration, decimal minimumSpeed, decimal recovery)
    {
        Duration = duration;
        MinimumSpeed = minimumSpeed;
        Recovery = recovery;
    }

    /// <summary>Gets the time from the start of a draw to the full draw in milliseconds.</summary>
    internal decimal Duration { get; }

    /// <summary>Gets the share of the full launch speed that a shot without a draw has.</summary>
    internal decimal MinimumSpeed { get; }

    /// <summary>Gets the share of the running attack interval that must pass before a new draw starts.</summary>
    internal decimal Recovery { get; }

    /// <summary>
    /// Gets the share of the full launch speed after a time since the start of the draw: it grows evenly from the
    /// minimum to 1 at the full draw. A draw that has not started yet gives the minimum.
    /// </summary>
    internal decimal SpeedShare(decimal elapsed)
    {
        return MinimumSpeed + (1 - MinimumSpeed) * Math.Clamp(value: elapsed / Duration, min: 0, max: 1);
    }
}
