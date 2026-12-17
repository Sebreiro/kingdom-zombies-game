namespace KingdomZombies.Core.Population;

internal sealed record ControlLease
{
    internal ControlLease(string sessionId, string playerId, string bindingId, int slot, string survivorId,
            long generation, bool reassigned = false)
    {
        SessionId = sessionId;
        PlayerId = playerId;
        BindingId = bindingId;
        Slot = slot;
        SurvivorId = survivorId;
        Generation = generation;
        Reassigned = reassigned;
    }

    internal string SessionId { get; }
    internal string PlayerId { get; }
    internal string BindingId { get; }
    internal int Slot { get; }
    internal string SurvivorId { get; }
    internal long Generation { get; }
    internal bool Reassigned { get; }
}
