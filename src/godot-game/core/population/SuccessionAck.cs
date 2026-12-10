namespace KingdomZombies.Core.Population;

internal sealed record SuccessionAck
{
    internal SuccessionAck(long sequence, SuccessionStatus status)
    {
        Sequence = sequence;
        Status = status;
    }

    internal long Sequence { get; }
    internal SuccessionStatus Status { get; }
}
