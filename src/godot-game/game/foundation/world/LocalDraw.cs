using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The running bow draw of the local survivor, for the preview of the arrow's path:
/// <see cref="ArrowPath.Sample"/> takes the release point, the aim and the fraction.
/// </summary>
internal sealed record LocalDraw
{
    /// <summary>Gets the run time when the draw starts; it can lie ahead while the arm recovers.</summary>
    internal required double StartedAt { get; init; }

    /// <summary>Gets the drawn share from 0 (minimum power) to 1 (full power).</summary>
    internal required double Fraction { get; init; }

    internal required (double x, double y) Release { get; init; }
    internal required (double x, double y) Aim { get; init; }

    /// <summary>
    /// Reads the draw that the host published; null without one. The live pointer replaces the published aim, which
    /// follows it with a short delay.
    /// </summary>
    internal static LocalDraw? Read(EquipmentProjectionSubject? actor, long elapsed, (double x, double y)? pointer)
    {
        if (actor is not { DrawAt: { } start, DrawUntil: { } full, Aim: { } aim })
        {
            return null;
        }

        return new LocalDraw
        {
            StartedAt = start,
            Fraction = Math.Clamp(value: (elapsed - start) / (full - start), min: 0, max: 1),
            Release = ArrowPath.Release(feet: actor.At),
            Aim = pointer ?? aim,
        };
    }
}
