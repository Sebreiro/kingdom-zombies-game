namespace KingdomZombies.Core.Population;

internal sealed record SuccessionAttempt
{
    internal SuccessionAttempt(SuccessionStatus status, bool stamp = false, bool replayed = false)
    {
        Status = status;
        Stamp = stamp;
        Replayed = replayed;
    }

    internal SuccessionStatus Status { get; }
    internal bool Stamp { get; }
    internal bool Replayed { get; }
}
