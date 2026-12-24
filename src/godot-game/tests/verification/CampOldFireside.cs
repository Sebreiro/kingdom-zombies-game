using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// A stand-in for the limit at the fire that row 09 of quick task 261223-m4l removed from the core (specification
/// 17.9, Places). It only keeps old tests compiling. Every user states an old fact. Its constant
/// <see cref="Full"/> equals no status, because a stale test must not pass by chance. Rows 24 and 26 restate each
/// user, and row 26 deletes this file.
/// </summary>
internal sealed record CampOldFireside
{
    /// <summary>
    /// Stands where the removed status of the full fire stood. It is a value that no status has, so a test that
    /// still compares with it fails. A stale test must not pass by chance.
    /// </summary>
    internal const CampActionStatus Full = (CampActionStatus)(-1);

    internal CampOldFireside(int fireside, int firesideLimit, int population, int populationCap)
    {
        Fireside = fireside;
        FiresideLimit = firesideLimit;
        Population = population;
        PopulationCap = populationCap;
    }

    internal int Fireside { get; }
    internal int FiresideLimit { get; }
    internal int Population { get; }
    internal int PopulationCap { get; }

    /// <summary>
    /// Counts in the old way: the people at the fire are the unleased ordinary survivors with the initial role, and
    /// their limit is the number of the completed main tier. The people and their limit come from the core as they
    /// are now.
    /// </summary>
    internal static CampOldFireside Of(RunPublication root)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        int fireside = root.Population.Ordinary().Count(predicate: survivor => StringComparer.Ordinal.Equals(
                x: survivor.Role, y: root.Definitions.InitialRole)
                && !root.Population.Leased(survivorId: survivor.Id));
        int tier = RunCampPeople.CompletedMainTier(root: root);
        int limit = tier < 1 ? 0 : root.Definitions.Camp.Jobs.Recruitment.Places(completedMainTier: tier);
        CampPeopleLimits counts = RunCampPeople.Counts(root: root);
        return new CampOldFireside(fireside: fireside, firesideLimit: limit, population: counts.Population,
                populationCap: counts.PopulationCap);
    }
}
