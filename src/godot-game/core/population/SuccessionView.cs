using System.Collections.Immutable;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Population;

internal sealed record SuccessionView
{
    internal SuccessionView(SuccessionStatus status, string? survivorId, long? generation, long? deathGeneration,
            decimal? opensAt, RunWorld.Point? deathContact, ImmutableArray<SuccessionTeammate> teammates)
    {
        Status = status;
        SurvivorId = survivorId;
        Generation = generation;
        DeathGeneration = deathGeneration;
        OpensAt = opensAt;
        DeathContact = deathContact;
        Teammates = teammates;
    }

    internal SuccessionStatus Status { get; }
    internal string? SurvivorId { get; }
    internal long? Generation { get; }
    internal long? DeathGeneration { get; }
    internal decimal? OpensAt { get; }
    internal RunWorld.Point? DeathContact { get; }
    internal ImmutableArray<SuccessionTeammate> Teammates { get; }
}
