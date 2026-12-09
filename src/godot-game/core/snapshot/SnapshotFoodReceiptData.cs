using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotFoodReceiptData
{
    public required string BindingId { get; init; }
    public required long Generation { get; init; }
    public required long Sequence { get; init; }
    public required FoodStatus Status { get; init; }
}
