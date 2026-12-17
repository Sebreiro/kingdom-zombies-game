using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The automatic equipment decisions, weapon preferences and arrow reserves of recruits.</summary>
internal sealed record EquipmentPolicy
{
    internal EquipmentPolicy(decimal decisionIntervalMilliseconds, ImmutableArray<string> meleePreference,
            ImmutableArray<string> bowPreference, int hunterArrowReserve, int archerArrowReserve,
            decimal restockCalmMilliseconds)
    {
        DecisionIntervalMilliseconds = decisionIntervalMilliseconds;
        MeleePreference = meleePreference;
        BowPreference = bowPreference;
        HunterArrowReserve = hunterArrowReserve;
        ArcherArrowReserve = archerArrowReserve;
        RestockCalmMilliseconds = restockCalmMilliseconds;
    }

    internal decimal DecisionIntervalMilliseconds { get; }
    internal ImmutableArray<string> MeleePreference { get; }
    internal ImmutableArray<string> BowPreference { get; }
    internal int HunterArrowReserve { get; }
    internal int ArcherArrowReserve { get; }
    internal decimal RestockCalmMilliseconds { get; }
}
