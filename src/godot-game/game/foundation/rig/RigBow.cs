using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The bow of one rigged actor: whether it aims, where, how far the string is drawn and which stage shows. A
/// committed shot releases at the strike and nocks the next arrow over the second half of the attack interval.
/// The elevation is measured from the release point (the feet raised by the release height) to the aim, so the
/// drawn bow points along the line the arrow flies.
/// </summary>
internal sealed class RigBow
{
    internal (bool Active, int Facing, double Seek, double Draw, bool Arrow, string Stage) Advance(
            EquipmentProjectionSubject subject, long elapsed, (double x, double y)? cursor)
    {
        (double x, double y)? target = subject.Aim ?? cursor;
        bool melee = subject.StrikeAt.HasValue && !subject.Aim.HasValue;
        if (target is not { } aim || melee || !FoundationEquipmentProjection.HasBow(subject: subject))
        {
            _aimStart = null;
            return (false, subject.Facing, 0.5, 0, false, RigNames.BowInactive);
        }

        double dx = aim.x - subject.At.x;
        double dy = aim.y - (subject.At.y + RigNames.ReleaseHeightSubunits);
        int facing = dx < 0 ? -1 : dx > 0 ? 1 : subject.Facing;
        double elevation = dx == 0 && dy == 0 ? 0 : Math.Atan2(y: dy, x: Math.Abs(value: dx)) * 180 / Math.PI;
        double seek = (Math.Clamp(value: elevation, min: -RigNames.AimLimitDegrees, max: RigNames.AimLimitDegrees)
                + RigNames.AimLimitDegrees) / (2 * RigNames.AimLimitDegrees);
        _aimStart ??= elapsed;
        if (subject.Aim.HasValue && subject.StrikeAt is { } release)
        {
            double span = Math.Max(val1: 1, val2: (subject.StrikeUntil ?? release) - release);
            double progress = Math.Clamp(value: (elapsed - release) / span, min: 0, max: 1);
            double draw = progress < ReleaseFraction ? 1 - (progress / ReleaseFraction)
                    : progress < NockFraction ? 0 : Ease(value: (progress - NockFraction) / (1 - NockFraction));
            bool nocked = progress >= NockFraction && subject.ArrowReady;
            return (true, facing, seek, nocked ? draw : Math.Min(val1: draw, val2: progress < NockFraction ? 1 : 0),
                    nocked, RigNames.BowRecovery);
        }

        if (!subject.ArrowReady)
        {
            return (true, facing, seek, 0, false, RigNames.BowAim);
        }

        double age = (elapsed - _aimStart.Value) / 1000.0;
        return (true, facing, seek, Ease(value: age / PrepareSeconds), true,
                age < PrepareSeconds ? RigNames.BowPrepare : RigNames.BowAim);
    }

    private const double PrepareSeconds = 0.2;
    private const double ReleaseFraction = 0.1;
    private const double NockFraction = 0.5;

    private long? _aimStart;

    private static double Ease(double value)
    {
        double t = Math.Clamp(value: value, min: 0, max: 1);
        return t * t * (3 - (2 * t));
    }
}
