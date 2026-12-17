using System.Collections.Generic;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the camp scope's counts, carried money, recruit row and job rows of one view.</summary>
internal sealed class CampRosterScope
{
    internal CampRosterScope(long fireside, long firesideLimit, long population, long populationCap, long money,
            (int price, string status) recruit,
            Dictionary<(string survivor, string role), (int price, string status)> roles)
    {
        Fireside = fireside;
        FiresideLimit = firesideLimit;
        Population = population;
        PopulationCap = populationCap;
        Money = money;
        Recruit = recruit;
        Roles = roles;
    }

    internal long Fireside { get; }
    internal long FiresideLimit { get; }
    internal long Population { get; }
    internal long PopulationCap { get; }
    internal long Money { get; }
    internal (int price, string status) Recruit { get; }
    internal Dictionary<(string survivor, string role), (int price, string status)> Roles { get; }
}
