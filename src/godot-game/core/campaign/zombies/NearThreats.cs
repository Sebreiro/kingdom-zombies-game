using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// The living people outside the buildings and the completed living towers of one moment, ready for one search per
/// zombie. The order of the rows in the run has no effect.
/// </summary>
internal sealed class NearThreats
{
    internal NearThreats(CampBundle candidate, RunDefinitions definitions)
    {
        _world = candidate.World;
        _definitions = definitions;
        _people = [.. candidate.Population.Survivors
                .Where(predicate: row => !row.Hostile && row.Health > 0 && row.InsideId is null)
                .Select(selector: row =>
                {
                    (decimal x, decimal y) = RunCombat.Contact(world: _world, survivor: row);
                    return (row.Id, x, y);
                }).OrderBy(keySelector: row => row.x)];
        _towers = [.. Towers(world: _world, definitions: definitions)];
    }

    /// <summary>
    /// Finds the nearest person or exposed tower at or within the threat range of a zombie whose contact is at the
    /// place, or null. The distance to a person is that of the two contacts, the distance to a tower the one on the
    /// ground to its near side. A person comes before a tower at the same distance, and then the lower ID counts.
    /// </summary>
    internal ZombieGoal? Nearest(decimal x, decimal y)
    {
        decimal range = _definitions.Campaign.Zombies.ThreatRange;
        (decimal square, ZombieGoal? goal) best = NearestPerson(x: x, y: y, range: range);
        bool person = best.goal is not null;
        foreach (ZombieGoal tower in _towers)
        {
            decimal way = tower.FaceFrom(x: x) - x;
            decimal square = way * way;
            if ((square < best.square || (square == best.square && !person
                    && (best.goal is not { } other || StringComparer.Ordinal.Compare(x: tower.Id, y: other.Id) < 0)))
                    && WallBefore(goal: tower, x: x) is null)
            {
                best = (square, tower);
                person = false;
            }
        }

        return best.goal;
    }

    /// <summary>
    /// Finds the person that a defender of the portal at the place goes for: at or within the DT-15 range of the
    /// portal on the ground, or at or within the one of the zombie. The nearest to the zombie comes first, then the
    /// lower ID.
    /// </summary>
    internal ZombieGoal? NearestAttacker(decimal x, decimal y, long portalX)
    {
        PortalSettings portals = _definitions.Campaign.Portals;
        (decimal square, ZombieGoal? goal) best = NearestPerson(x: x, y: y, range: portals.ThreatenedDefenderRange);
        if (best.goal is not null)
        {
            return best.goal;
        }

        best = (decimal.MaxValue, null);
        for (int index = FirstFrom(x: portalX - portals.ThreatenedPortalRange); index < _people.Length
                && _people[index].x <= portalX + portals.ThreatenedPortalRange; index++)
        {
            _ = Closer(index: index, x: x, y: y, best: ref best);
        }

        return best.goal;
    }

    /// <summary>
    /// Finds the completed living wall that stands between the place and the goal: its near face comes before the
    /// near side of the goal. A person exactly on that face is in front of the wall.
    /// </summary>
    internal ZombieGoal? WallBefore(ZombieGoal goal, decimal x)
    {
        int direction = goal.DirectionFrom(x: x);
        return direction != 0 && ZombieMovement.WallAhead(definitions: _definitions, world: _world, contactX: x,
                direction: direction) is { } wall && direction * (goal.FaceFrom(x: x) - wall.face) > 0
                ? new ZombieGoal(id: wall.id, left: wall.face, right: wall.face) : null;
    }

    /// <summary>
    /// Lists the living people whose contact is at or within the reach of the place and not behind terrain, with the
    /// square of the way.
    /// </summary>
    internal IEnumerable<(string id, decimal square)> Within((decimal x, decimal y) place, decimal reach)
    {
        for (int index = FirstFrom(x: place.x - reach); index < _people.Length
                && _people[index].x <= place.x + reach; index++)
        {
            (string id, decimal x, decimal y) = _people[index];
            decimal square = (x - place.x) * (x - place.x) + (y - place.y) * (y - place.y);
            if (square <= reach * reach && !RunCombat.Obstructed(world: _world, from: place, to: (x, y)))
            {
                yield return (id, square);
            }
        }
    }

    /// <summary>
    /// Gets the sides of a structure: its rectangle in the map table, or the box in which arrows hit it when the table
    /// has none, as for the main building.
    /// </summary>
    internal static ZombieGoal Box(RunDefinitions definitions, WorldDefense defense)
    {
        if (RunCampSites.SiteOf(definitions: definitions, id: defense.Id) is not { } site)
        {
            return new ZombieGoal(id: defense.Id, left: defense.Contact.X - ZombieTargets.MainHalfWidth,
                    right: defense.Contact.X + ZombieTargets.MainHalfWidth);
        }

        long left = checked(defense.Contact.X + site.Collision.X);
        return new ZombieGoal(id: defense.Id, left: left, right: checked(left + site.Collision.Width));
    }

    private readonly RunWorld _world;
    private readonly RunDefinitions _definitions;

    /// <summary>The people from left to right.</summary>
    private readonly ImmutableArray<(string id, decimal x, decimal y)> _people;
    private readonly ImmutableArray<ZombieGoal> _towers;

    private static IEnumerable<ZombieGoal> Towers(RunWorld world, RunDefinitions definitions)
    {
        foreach (StructureSite site in definitions.Camp.Sites.Towers)
        {
            if (RunCampSites.DefenseOf(world: world, id: site.Id) is { Completed: true, Living: true } tower)
            {
                yield return Box(definitions: definitions, defense: tower);
            }
        }
    }

    /// <summary>
    /// Finds the nearest person at or within the range and the square of its distance. Without one the square is that
    /// of the range.
    /// </summary>
    private (decimal square, ZombieGoal? goal) NearestPerson(decimal x, decimal y, decimal range)
    {
        (decimal square, ZombieGoal? goal) best = (range * range, null);
        int ahead = FirstFrom(x: x);
        int right = ahead;
        while (right < _people.Length && Closer(index: right, x: x, y: y, best: ref best))
        {
            right++;
        }

        int left = ahead - 1;
        while (left >= 0 && Closer(index: left, x: x, y: y, best: ref best))
        {
            left--;
        }

        return best;
    }

    /// <summary>Finds the first person at or right of the place.</summary>
    private int FirstFrom(decimal x)
    {
        int low = 0;
        int high = _people.Length;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (_people[middle].x < x)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>
    /// Takes the person when it is a better goal. It returns false when this person and everybody behind it are
    /// farther away than the best goal so far.
    /// </summary>
    private bool Closer(int index, decimal x, decimal y, ref (decimal square, ZombieGoal? goal) best)
    {
        (string id, decimal contactX, decimal contactY) = _people[index];
        decimal ground = (contactX - x) * (contactX - x);
        if (ground > best.square)
        {
            return false;
        }

        decimal square = ground + (contactY - y) * (contactY - y);
        if (square < best.square || (square == best.square && (best.goal is not { } other
                || StringComparer.Ordinal.Compare(x: id, y: other.Id) < 0)))
        {
            best = (square, new ZombieGoal(id: id, left: contactX, right: contactX));
        }

        return true;
    }
}
