using System.Collections.Generic;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the camp scope of one view: people and places, carried money, the recruit row, the job rows and the stash
/// stock of each job's tool. <see cref="Tools"/> has no entry for a job while its stock is not known.
/// </summary>
internal sealed class CampRosterScope
{
    internal CampRosterScope(long population, long populationCap, long money, (int price, string status) recruit,
            Dictionary<(string survivor, string role), (int price, string status)> roles,
            IReadOnlyDictionary<string, long> tools)
    {
        Population = population;
        PopulationCap = populationCap;
        Money = money;
        Recruit = recruit;
        Roles = roles;
        Tools = tools;
    }

    internal long Population { get; }
    internal long PopulationCap { get; }
    internal long Money { get; }
    internal (int price, string status) Recruit { get; }
    internal Dictionary<(string survivor, string role), (int price, string status)> Roles { get; }
    internal IReadOnlyDictionary<string, long> Tools { get; }
}
