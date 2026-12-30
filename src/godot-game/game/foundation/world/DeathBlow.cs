using System;
using System.Linq;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Finds out from the drawn state what killed a character and gives the push with which its body falls: away from the
/// arrow or the striker, and on in the direction in which it moved. The host does not tell the reason, so it is the
/// enemy whose blow landed at the death, as for the blood, or else the nearest one that struck a moment ago. The push
/// changes nothing but the picture.
/// </summary>
internal static class DeathBlow
{
    /// <summary>
    /// Gets the push for a body. The way is the last movement of the living character in subunits in a millisecond,
    /// to the right and up. The offset makes the fall the character's own. A runner that is hit from behind is tipped
    /// less, because it already flies far enough.
    /// </summary>
    internal static FallPush Push(EquipmentProjectionSubject body, EquipmentProjectionFrame frame,
            (double x, double y) way, double offset)
    {
        double died = body.DiedAt ?? frame.Elapsed;
        double chance = RigChance.Of(moment: (long)died, offset: offset, kind: 7);
        (double side, double force) = Side(body: body, frame: frame, died: died, chance: chance);
        double forward = Math.Clamp(value: way.x * body.Facing * PixelsPerSecond, min: -Fastest, max: Fastest);
        double tip = side * body.Facing * force * (0.8 + (0.4 * chance));
        tip *= forward * tip > 0 ? 1 - (0.5 * Math.Abs(value: forward) / Fastest) : 1;
        return new FallPush
        {
            Forward = forward,
            Down = Math.Clamp(value: -way.y * PixelsPerSecond, min: -Fastest, max: Fastest),
            Tip = tip,
        };
    }

    /// <summary>One subunit in a millisecond in pixels of the rig in a second.</summary>
    private const double PixelsPerSecond = RigNames.RigPixelsPerUnit;

    private const double Fastest = 340;

    /// <summary>How hard each cause tips a body over, in radians in a second.</summary>
    private const double Strike = 2.2;
    private const double Shot = 1.7;
    private const double Weakness = 1.3;

    /// <summary>How long before the death an arrow or a strike can have caused it.</summary>
    private const double ShotMilliseconds = 150;
    private const double StrikeMilliseconds = 1200;
    private const double ReachSubunits = 4000;

    private static (double side, double force) Side(EquipmentProjectionSubject body, EquipmentProjectionFrame frame,
            double died, double chance)
    {
        EquipmentProjectionImpact? shot = frame.Impacts.LastOrDefault(predicate: impact => body.Survivor is not null
                && StringComparer.Ordinal.Equals(x: impact.Target, y: body.Survivor)
                && Math.Abs(value: impact.Time - died) <= ShotMilliseconds);
        if (shot is not null && shot.Velocity.x != 0)
        {
            return (Math.Sign(value: shot.Velocity.x), Shot);
        }

        EquipmentProjectionSubject? striker = FightStriker.Find(frame: frame, victim: body, at: died, hit: null)
                .FirstOrDefault()?.Actor;
        striker ??= frame.Actors.Where(predicate: actor => actor.Hostile != body.Hostile
                && actor.StrikeAt is { } strike && strike <= died && died - strike <= StrikeMilliseconds
                && Math.Abs(value: actor.At.x - body.At.x) <= ReachSubunits)
                .MinBy(keySelector: actor => Math.Abs(value: actor.At.x - body.At.x));
        return striker is not null && striker.At.x != body.At.x
                ? (Math.Sign(value: body.At.x - striker.At.x), Strike)
                : (chance < 0.4 ? body.Facing : -body.Facing, Weakness);
    }
}
