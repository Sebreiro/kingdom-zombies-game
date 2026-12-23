namespace KingdomZombies.Core.Camp;

internal enum CampActionStatus
{
    Accepted, AccessLost, StaleRequest, InvalidAction, Unavailable, Rejected, OutOfReach, SurvivorGone,
    InsufficientMoney, FiresideFull, PopulationLimit, NotAtMainBuilding, Controlled, StaleQuote, InvalidQuantity,
    TierRequired, TreesBlock, PortalBlocks, OrderInProgress, FullHealth, HighestTier, Destroyed, NotEligible,
    SquadReturning, SquadOut, NoTarget, NotEnoughReady,
}
