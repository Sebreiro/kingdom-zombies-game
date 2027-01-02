namespace KingdomZombies.Core.Population;

/// <summary>One player in the queue for the next free survivor.</summary>
internal sealed record SuccessionWait
{
    /// <summary>The epoch of a player who never had a survivor. A real control starts at 1.</summary>
    internal const long NeverControlled = 0;

    internal SuccessionWait(string bindingId, long epoch, int slot, long at)
    {
        BindingId = bindingId;
        Epoch = epoch;
        Slot = slot;
        At = at;
    }

    internal string BindingId { get; }

    /// <summary>Gets the control that ended with a death, or <see cref="NeverControlled"/>.</summary>
    internal long Epoch { get; }
    internal int Slot { get; }
    internal long At { get; }
}
