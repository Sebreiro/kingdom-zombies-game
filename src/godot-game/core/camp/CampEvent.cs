namespace KingdomZombies.Core.Camp;

internal sealed record CampEvent
{
    internal CampEvent(long sequence, CampEventKind kind, long at, string subject)
    {
        Sequence = sequence;
        Kind = kind;
        At = at;
        Subject = subject;
    }

    internal long Sequence { get; }
    internal CampEventKind Kind { get; }
    internal long At { get; }
    internal string Subject { get; }
}
