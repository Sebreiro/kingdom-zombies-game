namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>One wave with unspawned work at its source portal. Times are milliseconds of the run.</summary>
internal sealed record CampaignWave
{
    public required string Id { get; init; }
    public required WaveKind Kind { get; init; }
    public required string SourceId { get; init; }

    /// <summary>The number that gives waves of one kind their order.</summary>
    public required long Trigger { get; init; }

    public required long TriggeredAt { get; init; }

    /// <summary>The earliest instant at which the release may start.</summary>
    public required long ReadyAt { get; init; }

    public required WaveInputs Inputs { get; init; }
    public required long? StartedAt { get; init; }
    public required int Released { get; init; }
}
