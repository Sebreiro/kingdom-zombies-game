namespace KingdomZombies.Core.Campaign.Army;

/// <summary>What the squad of a rally does now.</summary>
internal enum RallyState
{
    /// <summary>No squad of this side is out.</summary>
    None,

    /// <summary>The squad goes to its portal or fights there.</summary>
    Out,

    /// <summary>The squad walks home, and the side cannot send another one.</summary>
    Returning,
}
