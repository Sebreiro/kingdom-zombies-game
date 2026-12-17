namespace KingdomZombies.Foundation.Camp;

internal sealed record CampRosterEvent
{
    internal CampRosterEvent(long id, string kind, string subject)
    {
        Id = id;
        Kind = kind;
        Subject = subject;
    }

    internal long Id { get; init; }
    internal string Kind { get; init; }
    internal string Subject { get; init; }
}
