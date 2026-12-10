using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed record LootDeath
{
    internal LootDeath(string survivorId, string corpseId, RunWorld.Point contact, decimal at,
            ControlLease? lease)
    {
        SurvivorId = survivorId;
        CorpseId = corpseId;
        Contact = contact;
        At = at;
        Lease = lease;
    }

    internal string SurvivorId { get; }
    internal string CorpseId { get; }
    internal RunWorld.Point Contact { get; }
    internal decimal At { get; }
    internal ControlLease? Lease { get; }
}
