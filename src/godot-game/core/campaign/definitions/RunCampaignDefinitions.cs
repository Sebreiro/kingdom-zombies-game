namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Holds the validated campaign configuration of one run. Times are milliseconds, distances are subunits, and no value
/// depends on the number of players.
/// </summary>
internal sealed record RunCampaignDefinitions
{
    internal RunCampaignDefinitions(ProgressionSettings progression, ZombieSettings zombies, PortalSettings portals,
            AssaultSettings assault)
    {
        Progression = progression;
        Zombies = zombies;
        Portals = portals;
        Assault = assault;
    }

    internal ProgressionSettings Progression { get; }
    internal ZombieSettings Zombies { get; }
    internal PortalSettings Portals { get; }
    internal AssaultSettings Assault { get; }
}
