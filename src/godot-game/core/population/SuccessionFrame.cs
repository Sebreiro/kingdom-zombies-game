using System.Collections.Immutable;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Population;

internal sealed record SuccessionFrame
{
    internal SuccessionFrame(RunPopulation population, ImmutableArray<FoundationParticipantState> participants,
            SuccessionState state)
    {
        Population = population;
        Participants = participants;
        State = state;
    }

    internal RunPopulation Population { get; }
    internal ImmutableArray<FoundationParticipantState> Participants { get; }
    internal SuccessionState State { get; }
}
