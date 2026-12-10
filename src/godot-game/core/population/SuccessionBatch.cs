using System.Collections.Immutable;

namespace KingdomZombies.Core.Population;

internal sealed record SuccessionBatch
{
    internal SuccessionBatch(SuccessionState state, ImmutableArray<SuccessionAttempt> attempts,
            ImmutableDictionary<(string binding, long epoch), SuccessionAck> acknowledgments)
    {
        State = state;
        Attempts = attempts;
        Acknowledgments = acknowledgments;
    }

    internal SuccessionState State { get; }
    internal ImmutableArray<SuccessionAttempt> Attempts { get; }
    internal ImmutableDictionary<(string binding, long epoch), SuccessionAck> Acknowledgments { get; }
}
