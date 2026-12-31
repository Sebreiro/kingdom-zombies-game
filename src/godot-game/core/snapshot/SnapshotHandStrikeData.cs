namespace KingdomZombies.Core.Snapshot;

/// <summary>The saved last strike of one hand.</summary>
internal sealed class SnapshotHandStrikeData
{
    public required decimal At { get; init; }
    public required decimal ReadyAt { get; init; }
    public required int Turn { get; init; }
    public required long? Item { get; init; }

    /// <summary>Gets whether the strike was a heavy blow, which the other hand never joins.</summary>
    public required bool Heavy { get; init; }
}
