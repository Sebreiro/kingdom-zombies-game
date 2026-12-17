using System.Collections.Immutable;

namespace KingdomZombies.Core.Population;

internal sealed record SuccessionState
{
    internal SuccessionState(ImmutableArray<SuccessionWait> waiting, int seed, long drawPosition)
    {
        Waiting = waiting;
        Seed = seed;
        DrawPosition = drawPosition;
    }

    internal ImmutableArray<SuccessionWait> Waiting { get; }
    internal int Seed { get; }
    internal long DrawPosition { get; }

    internal SuccessionState WithWaiting(ImmutableArray<SuccessionWait> waiting)
    {
        return new SuccessionState(waiting: waiting, seed: Seed, drawPosition: DrawPosition);
    }
}
