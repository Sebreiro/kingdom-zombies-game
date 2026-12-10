using System;
using System.Collections.Immutable;

namespace KingdomZombies.Core.Combat;

internal sealed class LootState
{
    internal LootState(ImmutableDictionary<string, LootTarget> targets, ImmutableDictionary<string, LootDeath> deaths,
            long lastTargetId)
    {
        Targets = targets;
        Deaths = deaths;
        LastTargetId = lastTargetId;
    }

    internal static LootState Empty { get; } = new(
            targets: ImmutableDictionary.Create<string, LootTarget>(keyComparer: StringComparer.Ordinal),
            deaths: ImmutableDictionary.Create<string, LootDeath>(keyComparer: StringComparer.Ordinal),
            lastTargetId: 0);
    internal ImmutableDictionary<string, LootTarget> Targets { get; }
    internal ImmutableDictionary<string, LootDeath> Deaths { get; }
    internal long LastTargetId { get; }
}
