namespace KingdomZombies.Core.Population;

internal sealed record SuccessionWait
{
    internal SuccessionWait(string bindingId, long epoch, int slot, long at)
    {
        BindingId = bindingId;
        Epoch = epoch;
        Slot = slot;
        At = at;
    }

    internal string BindingId { get; }
    internal long Epoch { get; }
    internal int Slot { get; }
    internal long At { get; }
}
