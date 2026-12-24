using System;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The search of the foragers in the works slot (specification 17.9, Foraging) and the check of the saved forage
/// state.
/// </summary>
internal static class ForageSearch
{
    /// <summary>
    /// Refuses a restored forage state that the game never writes. Problem FORAGE_RANDOM: a counter below 0. Problem
    /// FORAGE_TRIP: trips that do not ascend strictly by the ordinal survivor id, so also two trips of one survivor,
    /// a survivor that is unknown or hostile, a place outside the world, and a time outside 0 to below the longest
    /// search that a configuration may give.
    /// </summary>
    internal static void Validate(RunPublication root, CampWorksState state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        RunCamp.Require(valid: state.ForageDraws >= 0, problem: "FORAGE_RANDOM");
        string? previous = null;
        foreach (ForageTrip trip in state.Trips)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: trip.SurvivorId)
                    && (previous is null || string.CompareOrdinal(strA: previous, strB: trip.SurvivorId) < 0)
                    && root.Population.Survivors.Any(predicate: survivor => !survivor.Hostile
                            && StringComparer.Ordinal.Equals(x: survivor.Id, y: trip.SurvivorId))
                    && RunCamp.ValidX(x: trip.X)
                    && trip.WorkMilliseconds >= 0 && trip.WorkMilliseconds < MaximumSearchMilliseconds,
                    problem: "FORAGE_TRIP");
            previous = trip.SurvivorId;
        }
    }

    /// <summary>
    /// Gets how near a forager must be to its spot to search there, in subunits. It is the reach of hauling and of
    /// hunting: one unit inside the local reach of the world.
    /// </summary>
    internal static long Reach(RunWorld world)
    {
        return (world.Settings.LocalUnits - 1) * RunWorld.SubunitsPerUnit;
    }

    /// <summary>
    /// The longest search that a configuration may give, in milliseconds. It does not depend on the configuration of
    /// this run, so a state that was saved under a longer search still restores.
    /// </summary>
    private const decimal MaximumSearchMilliseconds = RunDefinitions.MaximumDurationSeconds * 1000m;
}
