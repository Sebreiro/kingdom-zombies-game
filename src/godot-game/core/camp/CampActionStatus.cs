namespace KingdomZombies.Core.Camp;

internal enum CampActionStatus
{
    Accepted, AccessLost, StaleRequest, InvalidAction, Unavailable, Rejected, OutOfReach, SurvivorGone,
    InsufficientMoney, PopulationLimit, Controlled, StaleQuote, InvalidQuantity,
    TierRequired, TreesBlock, PortalBlocks, OrderInProgress, FullHealth, HighestTier, Destroyed, NotEligible,
    JobFull, AlarmActive, QueueFull, JobChanged,
    SquadReturning, SquadOut, NoTarget, NotEnoughReady,
}
