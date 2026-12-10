namespace KingdomZombies.Core.World;

/// <summary>
/// The single structural health authority: Health and Maximum live here, while kind, tier, last completed tier
/// and the paid order live on the camp structure with the same ID. A frame is Living and not Completed. Rows
/// without a camp structure (Phase 6 fixtures and test defenses) carry no Maximum.
/// </summary>
internal readonly record struct WorldDefense
{
    internal WorldDefense(string id, WorldPoint contact, bool completed, bool living, bool isWall, decimal health = 100,
            decimal? maximum = null)
    {
        Id = id;
        Contact = contact;
        Completed = completed;
        Living = living;
        IsWall = isWall;
        Health = living ? health : 0;
        Maximum = maximum;
    }

    internal string Id { get; }
    internal WorldPoint Contact { get; }
    internal bool Completed { get; }
    internal bool Living { get; init; }
    internal bool IsWall { get; }
    internal decimal Health { get; init; }
    internal decimal? Maximum { get; init; }
}
