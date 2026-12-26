namespace KingdomZombies.Core.Campaign.Army;

/// <summary>The part of an assault that a squad is in.</summary>
internal enum AssaultPhase
{
    /// <summary>The squad goes to the portal and fights there.</summary>
    Outbound,

    /// <summary>The squad goes back to its side of the camp.</summary>
    Returning,
}
