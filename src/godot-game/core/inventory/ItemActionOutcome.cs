namespace KingdomZombies.Core.Inventory;

internal sealed class ItemActionOutcome
{
    internal ItemActionOutcome(ItemActionStatus status, ItemActionView? view, bool replayed = false,
            StashPageEffect? stashEffect = null)
    {
        Status = status;
        View = view;
        Replayed = replayed;
        StashEffect = stashEffect;
    }

    internal ItemActionStatus Status { get; }
    internal ItemActionView? View { get; }
    internal bool Replayed { get; }
    internal StashPageEffect? StashEffect { get; }
}
