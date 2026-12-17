namespace KingdomZombies.Inspection.World;

/// <summary>One transient effect of a world preview: its row id, source, start time, origin and target.</summary>
internal sealed record WorldEffectState
{
    internal WorldEffectState(string id, string source, double started, float originX, float originY,
            float targetX, float targetY, bool contacted)
    {
        Id = id;
        Source = source;
        Started = started;
        OriginX = originX;
        OriginY = originY;
        TargetX = targetX;
        TargetY = targetY;
        Contacted = contacted;
    }

    internal string Id { get; init; }
    internal string Source { get; init; }
    internal double Started { get; init; }
    internal float OriginX { get; init; }
    internal float OriginY { get; init; }
    internal float TargetX { get; init; }
    internal float TargetY { get; init; }
    internal bool Contacted { get; init; }
}
