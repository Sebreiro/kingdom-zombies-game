namespace KingdomZombies.Core.Inventory;

internal sealed class ItemActionProgress
{
    internal ItemActionProgress(long generation)
    {
        Generation = generation;
    }

    internal long Generation { get; }
    internal long Sequence { get; set; }
    internal ItemActionStatus Status { get; set; }
    internal ExternalAccessSelection? Selection { get; set; }
    internal bool SelectionLost { get; set; }
    internal StashPageEffect? StashEffect { get; set; }
}
