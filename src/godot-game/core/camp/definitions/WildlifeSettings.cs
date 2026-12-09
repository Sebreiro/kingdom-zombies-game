using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>DT-08 wildlife: the per-zone dawn batch, prey, danger and hunting ranges and meat item.</summary>
internal sealed record WildlifeSettings
{
    internal WildlifeSettings(ImmutableArray<SpeciesCount> batch, ImmutableDictionary<string, Prey> prey,
            long dangerDistanceSubunits, long hunterBeyondBorderSubunits, string meatItemId)
    {
        Batch = batch;
        Prey = prey;
        DangerDistanceSubunits = dangerDistanceSubunits;
        HunterBeyondBorderSubunits = hunterBeyondBorderSubunits;
        MeatItemId = meatItemId;
    }

    internal ImmutableArray<SpeciesCount> Batch { get; }
    internal ImmutableDictionary<string, Prey> Prey { get; }
    internal long DangerDistanceSubunits { get; }
    internal long HunterBeyondBorderSubunits { get; }
    internal string MeatItemId { get; }
}
