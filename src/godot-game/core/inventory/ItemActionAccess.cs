using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Inventory;

internal sealed class ItemActionAccess
{
    internal ItemActionAccess(FoundationSession.RunPublication current, FoundationParticipantState participant,
            RunPopulation.Lease lease, ItemActionProgress progress)
    {
        Root = current;
        Participant = participant;
        Lease = lease;
        Progress = progress;
    }

    internal FoundationSession.RunPublication Root { get; }
    internal FoundationParticipantState Participant { get; }
    internal RunPopulation.Lease Lease { get; }
    internal ItemActionProgress Progress { get; }
}
