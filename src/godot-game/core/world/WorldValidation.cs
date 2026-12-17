using System;
using System.Linq;

namespace KingdomZombies.Core.World;

/// <summary>
/// Checks the geometry of a <see cref="RunWorld"/> for <see cref="RunWorld.Validate"/>: the origin, ground contact,
/// main building and every fixture point stay within the coordinate limit, every range is positive and inside it,
/// every box is ordered and every defense has a consistent health.
/// </summary>
internal static class WorldValidation
{
    internal static bool CoordinatesValid(RunWorld world)
    {
        const long OriginLimit = CoordinateLimit - RunWorld.TravelLimitSubunits;
        return world.Origin.X is >= -OriginLimit and <= OriginLimit && ValidPoint(point: world.Origin)
                && world.GroundContactSubunits is >= -CoordinateLimit and <= CoordinateLimit
                && world.Origin.Y + world.GroundContactSubunits is >= -CoordinateLimit and <= CoordinateLimit
                && ValidPoint(point: world.MainBuilding);
    }

    internal static bool RangesValid(RunWorld world)
    {
        return ValidRange(units: world.Settings.RefugeUnits) && ValidRange(units: world.Settings.DangerUnits)
                && ValidRange(units: world.Settings.LocalUnits) && ValidRange(units: world.Settings.StashUnits);
    }

    internal static bool FixturesValid(RunWorld world)
    {
        return world.Defenses.All(predicate: ValidDefense)
                && world.Hostiles.All(predicate: hostile => ValidPoint(point: hostile.Contact))
                && world.Anchors.All(predicate: anchor => ValidPoint(point: anchor.Contact)
                        && Enum.IsDefined(value: anchor.Kind))
                && world.Blockers.All(predicate: blocker => ValidBox(minimum: blocker.Minimum,
                        maximum: blocker.Maximum))
                && world.SurvivorBarriers.All(predicate: barrier => ValidBox(minimum: barrier.Minimum,
                        maximum: barrier.Maximum));
    }

    private const long CoordinateLimit = 1_000_000_000;

    private static bool ValidBox(WorldPoint minimum, WorldPoint maximum)
    {
        return ValidPoint(point: minimum) && ValidPoint(point: maximum) && minimum.X <= maximum.X
                && minimum.Y <= maximum.Y;
    }

    private static bool ValidDefense(WorldDefense defense)
    {
        return ValidPoint(point: defense.Contact) && defense.Health >= 0 && (!defense.Living || defense.Health > 0)
                && (defense.Maximum is not { } maximum || maximum > 0 && defense.Health <= maximum);
    }

    private static bool ValidRange(int units)
    {
        return units > 0 && units * RunWorld.SubunitsPerUnit <= CoordinateLimit;
    }

    private static bool ValidPoint(WorldPoint point)
    {
        return point.X is >= -CoordinateLimit and <= CoordinateLimit
                && point.Y is >= -CoordinateLimit and <= CoordinateLimit;
    }
}
