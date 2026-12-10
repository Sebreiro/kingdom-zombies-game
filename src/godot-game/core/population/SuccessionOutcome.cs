namespace KingdomZombies.Core.Population;

internal sealed record SuccessionOutcome
{
    internal SuccessionOutcome(SuccessionStatus status, SuccessionView? view, bool replayed = false)
    {
        Status = status;
        View = view;
        Replayed = replayed;
    }

    internal SuccessionStatus Status { get; }
    internal SuccessionView? View { get; }
    internal bool Replayed { get; }
}
