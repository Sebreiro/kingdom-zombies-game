using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Decides survivor danger, refuge and escape geometry (R13). Positions are contact x in world subunits; danger reuses
/// the delivered inclusive 12 u rule of <see cref="RunWorld.Safety"/> and the live camp borders.
/// </summary>
internal static class RunCampSafety
{
    /// <summary>Is true unless the role's DT-07 work list contains <c>defend</c> (warriors are derived).</summary>
    internal static bool IsCivilian(RunDefinitions definitions, string role)
    {
        return !(definitions.Camp.Jobs.TryGetRole(id: role, role: out RunCampDefinitions.Role? found)
                && found.Work.Contains(item: "defend", equalityComparer: StringComparer.Ordinal));
    }

    /// <summary>Is true when a hostile lies at or within the danger range of the survivor's contact.</summary>
    internal static bool Threatened(RunWorld world, RunPopulation.Survivor survivor)
    {
        return !world.Safety(actor: world.ActorContact(survivor: survivor)).safeDistance;
    }

    /// <summary>Gets the survivor's exact contact x in world subunits.</summary>
    internal static decimal ContactX(RunWorld world, RunPopulation.Survivor survivor)
    {
        return world.Origin.X + survivor.PositionSubunitsExact;
    }

    /// <summary>Is true when no hostile lies at or within the danger range of the ground point at x.</summary>
    internal static bool Clear(RunWorld world, decimal x)
    {
        return RouteClear(world: world, from: x, to: x);
    }

    /// <summary>Is true when x lies within the live camp borders, inclusive.</summary>
    internal static bool Interior(RunWorld world, decimal x)
    {
        (long left, long right) = world.CampBorders;
        return x >= left && x <= right;
    }

    /// <summary>
    /// Is true when no hostile lies at or within the danger range of the ground segment between from and to. With
    /// ahead ±1 only hostiles strictly ahead of from in that direction count.
    /// </summary>
    internal static bool RouteClear(RunWorld world, decimal from, decimal to, int ahead = 0)
    {
        decimal low = Math.Min(val1: from, val2: to);
        decimal high = Math.Max(val1: from, val2: to);
        long ground = world.Origin.Y + world.GroundContactSubunits;
        decimal range = Range(world: world);
        return !world.Hostiles.Any(predicate: hostile =>
        {
            if (ahead != 0 && ahead * (hostile.Contact.X - from) <= 0)
            {
                return false;
            }

            decimal dx = hostile.Contact.X < low ? low - hostile.Contact.X
                    : hostile.Contact.X > high ? hostile.Contact.X - high : 0;
            decimal dy = ground - hostile.Contact.Y;
            return dx * dx + dy * dy <= range * range;
        });
    }

    /// <summary>
    /// Finds the flight toward the main building: the nearest clear interior whole subunit in that direction, within
    /// the travel limit and reached by a route clear of hostiles ahead; null when none exists.
    /// </summary>
    internal static Flight? Home(RunWorld world, decimal x)
    {
        int direction = x > world.MainBuilding.X ? -1 : 1;
        (long left, long right) = world.CampBorders;
        long low = Math.Max(val1: left, val2: world.Origin.X - RunWorld.TravelLimitSubunits);
        long high = Math.Min(val1: right, val2: world.Origin.X + RunWorld.TravelLimitSubunits);
        return Toward(world: world, x: x, direction: direction, low: low, high: high);
    }

    /// <summary>
    /// Finds the escape: <see cref="Home"/> when it exists, otherwise the nearest clear whole subunit away from the
    /// main building reached by a route clear of hostiles ahead; null means escape is blocked.
    /// </summary>
    internal static Flight? Escape(RunWorld world, decimal x)
    {
        Flight? home = Home(world: world, x: x);
        if (home is not null)
        {
            return home;
        }

        int away = x > world.MainBuilding.X ? 1 : -1;
        return Toward(world: world, x: x, direction: away, low: world.Origin.X - RunWorld.TravelLimitSubunits,
                high: world.Origin.X + RunWorld.TravelLimitSubunits);
    }

    /// <summary>
    /// Permits survivor work at toX reached from fromX in the DT-07 exteriorRequirements order and returns the first
    /// failure: Night for an exterior spot at night, Route for a route that leaves the travel limit or passes an
    /// active barrier face, Danger for a hostile at or within 12 u of any route point or the spot; null permits.
    /// These are the site waiting reasons 07-22 publishes (D-18); permission never grants natural recovery.
    /// </summary>
    internal static RunCampSites.Waiting? Permit(RunCamp camp, RunWorld world, decimal fromX, decimal toX)
    {
        if (camp.Clock.Night && !Interior(world: world, x: toX))
        {
            return RunCampSites.Waiting.Night;
        }

        if (!RunCampTerritory.Passable(world: world, fromX: fromX, toX: toX))
        {
            return RunCampSites.Waiting.Route;
        }

        return RouteClear(world: world, from: fromX, to: toX) ? null : RunCampSites.Waiting.Danger;
    }

    private const long CoordinateLimit = 1_000_000_000;

    private static Flight? Toward(RunWorld world, decimal x, int direction, long low, long high)
    {
        decimal start = direction > 0 ? Math.Max(val1: Math.Ceiling(d: x), val2: low)
                : Math.Min(val1: Math.Floor(d: x), val2: high);
        long? destination = NearestClear(world: world, start: start, direction: direction);
        if (destination is not { } found || found < low || found > high
                || !RunCampTerritory.Passable(world: world, fromX: x, toX: found)
                || !RouteClear(world: world, from: x, to: found, ahead: direction))
        {
            return null;
        }

        return new Flight(direction: direction, destination: found);
    }

    private static long? NearestClear(RunWorld world, decimal start, int direction)
    {
        if (start < -CoordinateLimit || start > CoordinateLimit)
        {
            return null;
        }

        long candidate = decimal.ToInt64(d: start);
        List<(long low, long high)> unsafeSpans = UnsafeSpans(world: world);
        bool moved = true;
        while (moved)
        {
            moved = false;
            foreach ((long low, long high) in unsafeSpans)
            {
                if (candidate >= low && candidate <= high)
                {
                    candidate = direction > 0 ? checked(high + 1) : checked(low - 1);
                    moved = true;
                }
            }
        }

        return candidate;
    }

    private static List<(long low, long high)> UnsafeSpans(RunWorld world)
    {
        long ground = world.Origin.Y + world.GroundContactSubunits;
        long range = world.Settings.DangerUnits * RunWorld.SubunitsPerUnit;
        List<(long low, long high)> spans = [];
        foreach (RunWorld.Hostile hostile in world.Hostiles)
        {
            long dy = checked(ground - hostile.Contact.Y);
            long remaining = checked(range * range - dy * dy);
            if (remaining >= 0)
            {
                long width = SquareRoot(value: remaining);
                spans.Add(item: (checked(hostile.Contact.X - width), checked(hostile.Contact.X + width)));
            }
        }

        return spans;
    }

    private static long SquareRoot(long value)
    {
        long root = (long)Math.Sqrt(d: value);
        while (root > 0 && checked(root * root) > value)
        {
            root--;
        }

        while (checked((root + 1) * (root + 1)) <= value)
        {
            root++;
        }

        return root;
    }

    private static decimal Range(RunWorld world)
    {
        return world.Settings.DangerUnits * RunWorld.SubunitsPerUnit;
    }

    /// <summary>A flight direction (−1 or +1) and its whole-subunit destination.</summary>
    internal sealed record Flight
    {
        /// <summary>Creates a flight.</summary>
        internal Flight(int direction, decimal destination)
        {
            Direction = direction;
            Destination = destination;
        }

        /// <summary>Gets the walking direction.</summary>
        internal int Direction { get; }

        /// <summary>Gets the whole-subunit destination.</summary>
        internal decimal Destination { get; }
    }
}
