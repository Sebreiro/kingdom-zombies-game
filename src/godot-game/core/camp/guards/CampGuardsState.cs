using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Guards;

internal sealed record CampGuardsState
{
    internal CampGuardsState(ImmutableArray<GuardSlot> slots, ImmutableArray<GuardAttacker> attackers = default)
    {
        Slots = slots;
        Attackers = attackers.IsDefault ? [] : attackers;
    }

    internal ImmutableArray<GuardSlot> Slots { get; }

    /// <summary>Gets the remembered attackers in ordinal structure and survivor ID order.</summary>
    internal ImmutableArray<GuardAttacker> Attackers { get; }
}
