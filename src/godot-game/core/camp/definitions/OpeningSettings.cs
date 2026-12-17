namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The DT-01 opening state and the run-wide population and wildlife caps.</summary>
internal sealed record OpeningSettings
{
    internal OpeningSettings(int initialDay, string initialPhase, int initialMainTier, string initialSiteState,
            int populationCap, int livingWildlifeCap)
    {
        InitialDay = initialDay;
        InitialPhase = initialPhase;
        InitialMainTier = initialMainTier;
        InitialSiteState = initialSiteState;
        PopulationCap = populationCap;
        LivingWildlifeCap = livingWildlifeCap;
    }

    internal int InitialDay { get; }
    internal string InitialPhase { get; }
    internal int InitialMainTier { get; }
    internal string InitialSiteState { get; }
    internal int PopulationCap { get; }
    internal int LivingWildlifeCap { get; }
}
