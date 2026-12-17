namespace KingdomZombies.Core.Inventory;

internal enum ItemActionStatus
{
    Ready,
    NoTargets,
    Applied,
    AccessLost,
    StaleRequest,
    StaleItem,
    Incompatible,
    Capacity,
    InvalidPage,
}
