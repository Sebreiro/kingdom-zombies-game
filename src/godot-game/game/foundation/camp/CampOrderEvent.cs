namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one public CampEvents row.</summary>
internal sealed record CampOrderEvent
{
    internal CampOrderEvent(long id, string kind, string? subject)
    {
        Id = id;
        Kind = kind;
        Subject = subject;
    }

    internal long Id { get; init; }
    internal string Kind { get; init; }
    internal string? Subject { get; init; }
}
