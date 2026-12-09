using System.Collections.Immutable;

namespace KingdomZombies.Core.Inventory;

internal sealed class ItemActionView
{
    internal ItemActionView(long revision, string survivorId, ImmutableArray<ExternalAccessTarget> nearby,
            ExternalAccessSelection? selection, ImmutableArray<RunInventory.Item> personal,
            ImmutableArray<RunInventory.Item> external, ImmutableArray<(int slot, long itemId)> quickReferences,
            ItemActionStatus availability, int? stashPageCount, long sequence, StashPageEffect? stashEffect)
    {
        Revision = revision;
        SurvivorId = survivorId;
        Nearby = nearby;
        Selection = selection;
        Personal = personal;
        External = external;
        QuickReferences = quickReferences;
        Availability = availability;
        StashPageCount = stashPageCount;
        Sequence = sequence;
        StashEffect = stashEffect;
    }

    internal long Revision { get; }
    internal string SurvivorId { get; }
    internal ImmutableArray<ExternalAccessTarget> Nearby { get; }
    internal ExternalAccessSelection? Selection { get; }
    internal ImmutableArray<RunInventory.Item> Personal { get; }
    internal ImmutableArray<RunInventory.Item> External { get; }
    internal ImmutableArray<(int slot, long itemId)> QuickReferences { get; }
    internal ItemActionStatus Availability { get; }
    internal int? StashPageCount { get; }
    internal int? StashPageNumber => StashPageCount.HasValue ? Selection?.PageIndex + 1 : null;
    internal long Sequence { get; }
    internal StashPageEffect? StashEffect { get; }
}
