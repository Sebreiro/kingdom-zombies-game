using System.Collections.Immutable;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>The six portals by ID with the times of their waves in milliseconds and their ranges in subunits.</summary>
internal sealed record PortalSettings
{
    internal PortalSettings(ImmutableDictionary<string, PortalProfile> profiles, decimal defenseDelay,
            decimal defenseRelease, decimal defenseCooldown, decimal retaliationRelease, long threatenedPortalRange,
            long threatenedDefenderRange, long revealRange)
    {
        Profiles = profiles;
        DefenseDelay = defenseDelay;
        DefenseRelease = defenseRelease;
        DefenseCooldown = defenseCooldown;
        RetaliationRelease = retaliationRelease;
        ThreatenedPortalRange = threatenedPortalRange;
        ThreatenedDefenderRange = threatenedDefenderRange;
        RevealRange = revealRange;
    }

    internal ImmutableDictionary<string, PortalProfile> Profiles { get; }
    internal decimal DefenseDelay { get; }
    internal decimal DefenseRelease { get; }
    internal decimal DefenseCooldown { get; }
    internal decimal RetaliationRelease { get; }
    internal long ThreatenedPortalRange { get; }
    internal long ThreatenedDefenderRange { get; }
    internal long RevealRange { get; }
}
