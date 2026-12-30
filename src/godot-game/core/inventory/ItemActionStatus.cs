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

    /// <summary>
    /// The survivor is down and cannot reach another place. A save writes it as <see cref="Incompatible"/>, so it
    /// brings no new word into a save.
    /// </summary>
    Rejected,
}
