using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Inventory;

internal sealed class ItemActionAccess
{
    internal ItemActionAccess(RunPublication current, FoundationParticipantState participant,
            ControlLease lease, ItemActionProgress progress)
    {
        Root = current;
        Participant = participant;
        Lease = lease;
        Progress = progress;
    }

    internal RunPublication Root { get; }
    internal FoundationParticipantState Participant { get; }
    internal ControlLease Lease { get; }
    internal ItemActionProgress Progress { get; }
}
