namespace KingdomZombies.Core.Population;

internal sealed record SuccessionTeammate
{
    internal SuccessionTeammate(string bindingId, int slot, string survivorId)
    {
        BindingId = bindingId;
        Slot = slot;
        SurvivorId = survivorId;
    }

    internal string BindingId { get; }
    internal int Slot { get; }
    internal string SurvivorId { get; }
}
