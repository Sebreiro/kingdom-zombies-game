using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The bow of one rigged actor. It comes up for a draw, follows the public draw to the full pull, snaps at the shot,
/// stays up for a moment and sinks again; a draw without a shot eases the string back. An actor without a public draw,
/// such as an archer on a tower, draws as soon as it has a target, so its shot also comes from a full bow.
/// The elevation is measured from the release point (the feet raised by the release height) to the aim, so the drawn
/// bow points along the line the arrow flies.
/// </summary>
internal sealed class RigBow
{
    /// <summary>
    /// Gets the bow for the published state. The cursor is the live pointer of the local actor: it steers a draw, but
    /// alone it does not raise the bow. The target is what an actor without a public draw is about to shoot at.
    /// </summary>
    internal RigAim Advance(EquipmentProjectionSubject subject, long elapsed, double delta,
            (double x, double y)? cursor, (double x, double y)? target)
    {
        bool shot = subject.StrikeAt.HasValue && subject.Aim.HasValue;
        if (!FoundationEquipmentProjection.HasBow(subject: subject) || subject.StrikeAt.HasValue && !shot)
        {
            _usedAt = null;
            _sightAt = null;
            _drawn = 0;
            _raised = false;
            return new RigAim { Facing = subject.Facing };
        }

        (double x, double y)? sight = target ?? (shot || subject.DrawAt.HasValue ? null : subject.Aim);
        RigAim aim;
        if (subject.DrawAt is { } draw)
        {
            aim = Draw(subject: subject, start: draw, elapsed: elapsed, cursor: cursor);
        }
        else if (shot)
        {
            aim = Loose(subject: subject, elapsed: elapsed, again: sight.HasValue || !subject.Crowned
                    && subject.Movement is "idle");
        }
        else
        {
            aim = sight is { } point && subject.ArrowReady
                    ? Watch(subject: subject, point: point, elapsed: elapsed)
                    : Rest(subject: subject, elapsed: elapsed, delta: delta, cursor: cursor);
        }

        _drawn = aim.Draw;
        _usedAt = aim.Busy ? elapsed : _usedAt;
        _sightAt = subject.DrawAt is null && !shot && !sight.HasValue ? null : _sightAt;
        bool exact = shot || cursor.HasValue || !_raised;
        _raised = aim.Raised;
        return aim with { Seek = Steer(wanted: aim.Seek, delta: delta, exact: exact) };
    }

    private const double SnapMilliseconds = 45;
    private const double NockMilliseconds = 200;
    private const double NockFraction = 0.42;
    private const double PullFraction = 0.54;
    private const double WatchMilliseconds = 750;
    private const double LingerMilliseconds = 900;
    private const double LetDownRate = 3.2;
    private const double SteerRate = 22;
    private const double KickDegrees = 3;
    private const double KickMilliseconds = 60;

    private double _drawn;
    private double _loosed;
    private double? _loosedAt;
    private double _seek = 0.5;
    private bool _raised;
    private double? _usedAt;
    private double? _sightAt;

    /// <summary>The published draw. It can start ahead of now, while the arm recovers from the last shot.</summary>
    private RigAim Draw(EquipmentProjectionSubject subject, double start, long elapsed, (double x, double y)? cursor)
    {
        double full = Math.Max(val1: start + 1, val2: subject.DrawUntil ?? start);
        double pull = Math.Clamp(value: (elapsed - start) / (full - start), min: 0, max: 1);
        double snap = Snap(subject: subject, elapsed: elapsed);
        (int facing, double seek) = Point(subject: subject, aim: cursor ?? subject.Aim ?? subject.At);
        return new RigAim
        {
            Raised = true,
            Busy = true,
            Facing = facing,
            Seek = seek,
            Draw = Math.Max(val1: pull, val2: snap),
            Arrow = subject.ArrowReady && snap <= 0 && elapsed >= start - NockMilliseconds,
            Stage = elapsed < start ? RigNames.BowRecovery : pull < 1 ? RigNames.BowPrepare : RigNames.BowAim,
        };
    }

    /// <summary>
    /// A shot: the string snaps, the bow kicks and stays on its line. An actor that goes on shooting nocks the next
    /// arrow and draws again over the second half of the interval.
    /// </summary>
    private RigAim Loose(EquipmentProjectionSubject subject, long elapsed, bool again)
    {
        double release = subject.StrikeAt ?? elapsed;
        double span = Math.Max(val1: 1, val2: (subject.StrikeUntil ?? release) - release);
        double progress = Math.Clamp(value: (elapsed - release) / span, min: 0, max: 1);
        bool nocked = again && subject.ArrowReady && progress >= NockFraction;
        double snap = Snap(subject: subject, elapsed: elapsed);
        double age = Math.Max(val1: 0, val2: elapsed - release) / KickMilliseconds;
        (int facing, double seek) = Point(subject: subject, aim: subject.Aim ?? subject.At);
        _sightAt = release;
        return new RigAim
        {
            Raised = true,
            Busy = again || elapsed - release < NockMilliseconds,
            Facing = facing,
            Seek = Math.Clamp(value: seek - (KickDegrees / (2 * RigNames.AimLimitDegrees) * age
                    * Math.Exp(d: 1 - age)), min: 0, max: 1),
            Draw = nocked ? Ease(value: (progress - PullFraction) / (1 - PullFraction)) : snap,
            Arrow = nocked,
            Stage = RigNames.BowRecovery,
        };
    }

    /// <summary>An actor without a public draw sees its target: it draws at once and holds.</summary>
    private RigAim Watch(EquipmentProjectionSubject subject, (double x, double y) point, long elapsed)
    {
        _sightAt ??= elapsed;
        double pull = Math.Max(val1: _drawn, val2: Ease(value: (elapsed - _sightAt.Value) / WatchMilliseconds));
        (int facing, double seek) = Point(subject: subject, aim: point);
        return new RigAim
        {
            Raised = true,
            Busy = true,
            Facing = facing,
            Seek = seek,
            Draw = pull,
            Arrow = true,
            Stage = pull < 1 ? RigNames.BowPrepare : RigNames.BowAim,
        };
    }

    /// <summary>
    /// No draw and no shot: the string goes back and the bow stays up a moment longer. The stage still says that the
    /// local actor aims while its pointer is in the world.
    /// </summary>
    private RigAim Rest(EquipmentProjectionSubject subject, long elapsed, double delta, (double x, double y)? cursor)
    {
        double drawn = Math.Max(val1: 0, val2: _drawn - (delta * LetDownRate));
        bool raised = _usedAt is { } used && elapsed >= used && elapsed - used < LingerMilliseconds;
        return new RigAim
        {
            Raised = raised,
            Facing = subject.Facing,
            Seek = raised && cursor is { } point && Point(subject: subject, aim: point) is var (side, seek)
                    && side == subject.Facing ? seek : _seek,
            Draw = drawn,
            Arrow = raised && subject.ArrowReady && drawn > 0,
            Stage = cursor.HasValue ? RigNames.BowAim : RigNames.BowInactive,
        };
    }

    /// <summary>Gets what is left of the pull right after a shot: the string is back within a few frames.</summary>
    private double Snap(EquipmentProjectionSubject subject, long elapsed)
    {
        if (subject.StrikeAt is not { } release || elapsed < release)
        {
            return 0;
        }

        if (_loosedAt != release)
        {
            _loosedAt = release;
            _loosed = _drawn > 0 ? _drawn : 0.5;
        }

        return _loosed * Math.Max(val1: 0, val2: 1 - ((elapsed - release) / SnapMilliseconds));
    }

    /// <summary>
    /// Smooths the public aim, which comes in steps while a draw lasts. A bow that comes up, a shot and the live
    /// pointer are exact.
    /// </summary>
    private double Steer(double wanted, double delta, bool exact)
    {
        _seek = exact ? wanted : _seek + ((wanted - _seek) * Math.Min(val1: 1, val2: delta * SteerRate));
        return _seek;
    }

    private static (int Facing, double Seek) Point(EquipmentProjectionSubject subject, (double x, double y) aim)
    {
        (double angle, int facing) = FoundationEquipmentProjection.BowAngle(dx: aim.x - subject.At.x,
                dy: aim.y - (subject.At.y + RigNames.ReleaseHeightSubunits), facing: subject.Facing);
        double elevation = angle * 180 / Math.PI;
        return (facing, (Math.Clamp(value: elevation, min: -RigNames.AimLimitDegrees, max: RigNames.AimLimitDegrees)
                + RigNames.AimLimitDegrees) / (2 * RigNames.AimLimitDegrees));
    }

    private static double Ease(double value)
    {
        double share = Math.Clamp(value: value, min: 0, max: 1);
        return share * share * (3 - (2 * share));
    }
}
